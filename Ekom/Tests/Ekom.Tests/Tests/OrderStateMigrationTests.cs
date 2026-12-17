using Ekom.Events;
using Ekom.Exceptions;
using Ekom.Models;
using Ekom.Models.Orders;
using Ekom.Models.Payments;
using Ekom.Repositories;
using Ekom.Services;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Ekom.Tests.Tests;

[Collection("Reservations")]
public sealed class OrderStateMigrationTests
{
    [Fact]
    public async Task StartupRepairsAllStoresAndPagesOnlyAfterApplicationStarted()
    {
        using var fixture = new Fixture(managerAccess: false);
        using var db = fixture.Factory.GetDatabase();
        for (var i = 0; i < 103; i++) fixture.Add("Incomplete", i % 2 == 0 ? "main" : "other-store");
        db.OrderData.Set(x => x.StatusMappingVersion, 1).Set(x => x.StatusRevision, 1)
            .Set(x => x.OriginalOrderStatusCol, "Incomplete").Set(x => x.OrderStateCol, "Draft")
            .Set(x => x.PaymentStateCol, "Pending").Set(x => x.FulfillmentStateCol, "Unfulfilled").Update();
        var unrelated = fixture.Add("Dispatched");
        var unmigrated = fixture.Add("Incomplete");
        using var started = new CancellationTokenSource();
        var lifetime = new Mock<IHostApplicationLifetime>();
        lifetime.SetupGet(x => x.ApplicationStarted).Returns(started.Token);
        var services = new ServiceCollection();
        services.AddSingleton(fixture.Service);
        services.AddSingleton(new DatabaseService(fixture.Factory, NullLogger<DatabaseService>.Instance, new StockReservationReadiness()));
        services.AddSingleton(new LegacyPaymentMigrationService(fixture.Factory, NullLogger<LegacyPaymentMigrationService>.Instance));
        await using var provider = services.BuildServiceProvider();
        using var worker = new LegacyPaymentMigrationHostedService(provider, lifetime.Object, NullLogger<LegacyPaymentMigrationHostedService>.Instance);
        await worker.StartAsync(CancellationToken.None);
        Assert.Equal(103, db.OrderData.Count(x => x.PaymentStateCol == "Pending"));
        started.Cancel();
        await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(103, db.OrderData.Count(x => x.PaymentStateCol == "NotStarted" && x.StatusRevision == 2));
        Assert.Equal(0, db.OrderData.Single(x => x.UniqueId == unrelated).StatusMappingVersion);
        Assert.Equal(0, db.OrderData.Single(x => x.UniqueId == unmigrated).StatusMappingVersion);
        Assert.Equal(0, await fixture.Service.RepairIncompletePaymentsAsync());
        Assert.Empty(db.OrderActivityLog);
        fixture.Handler.VerifyNoOtherCalls();
        fixture.Stock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CompletedStartupRepairOnlyReadsTheDurableMarker()
    {
        using var fixture = new Fixture(managerAccess: false);
        using var db = fixture.Factory.GetDatabase();
        // Even an empty pass completes permanently, rather than scanning every startup.
        Assert.Equal(0, await fixture.Service.RepairIncompletePaymentsAsync());
        Assert.Equal(OrderPaymentMigrationState.IncompletePaymentStatus,
            db.GetTable<OrderPaymentMigrationState>().Single().Name);
        db.DropTable<OrderData>();
        Assert.Equal(0, await fixture.Service.RepairIncompletePaymentsAsync());
    }

    [Fact]
    public async Task InterruptedStartupRepairRetriesCommittedPagesWithoutRepeatingThem()
    {
        using var cancellation = new CancellationTokenSource();
        var cache = new Mock<IMemoryCache>();
        // Cache invalidation runs only after a whole page commits.
        cache.Setup(x => x.Remove(It.IsAny<object>())).Callback(() => cancellation.Cancel());
        using var fixture = new Fixture(managerAccess: false, migrationCache: cache.Object);
        using var db = fixture.Factory.GetDatabase();
        for (var i = 0; i < 103; i++) fixture.AddMappedIncomplete();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => fixture.Service.RepairIncompletePaymentsAsync(cancellation.Token));
        Assert.Empty(db.GetTable<OrderPaymentMigrationState>());
        Assert.Equal(100, db.OrderData.Count(x => x.PaymentStateCol == "NotStarted"));
        Assert.Equal(3, await fixture.Service.RepairIncompletePaymentsAsync());
        Assert.Equal(103, db.OrderData.Count(x => x.PaymentStateCol == "NotStarted" && x.StatusRevision == 2));
        Assert.Single(db.GetTable<OrderPaymentMigrationState>());
    }

    [Fact]
    public async Task FailedStartupPageLeavesNoMarkerAndRetriesRemainingOrders()
    {
        using var fixture = new Fixture(managerAccess: false);
        using var db = fixture.Factory.GetDatabase();
        for (var i = 0; i < 103; i++) fixture.AddMappedIncomplete();
        db.Execute("CREATE TRIGGER FailRepair BEFORE UPDATE ON EkomOrders WHEN OLD.ReferenceId = 101 BEGIN SELECT RAISE(ABORT, 'repair test failure'); END");
        await Assert.ThrowsAsync<SqliteException>(() => fixture.Service.RepairIncompletePaymentsAsync());
        Assert.Empty(db.GetTable<OrderPaymentMigrationState>());
        Assert.Equal(100, db.OrderData.Count(x => x.PaymentStateCol == "NotStarted"));
        db.Execute("DROP TRIGGER FailRepair");
        Assert.Equal(3, await fixture.Service.RepairIncompletePaymentsAsync());
        Assert.Equal(103, db.OrderData.Count(x => x.PaymentStateCol == "NotStarted" && x.StatusRevision == 2));
        Assert.Single(db.GetTable<OrderPaymentMigrationState>());
    }

    [Fact]
    public async Task FailedCompletionMarkerWriteCanRetryAfterAllOrdersWereRepaired()
    {
        using var fixture = new Fixture(managerAccess: false);
        using var db = fixture.Factory.GetDatabase();
        fixture.AddMappedIncomplete();
        db.Execute("CREATE TRIGGER FailMarker BEFORE INSERT ON EkomOrderPaymentMigration BEGIN SELECT RAISE(ABORT, 'marker test failure'); END");
        await Assert.ThrowsAsync<SqliteException>(() => fixture.Service.RepairIncompletePaymentsAsync());
        Assert.Empty(db.GetTable<OrderPaymentMigrationState>());
        Assert.Equal("NotStarted", db.OrderData.Single().PaymentStateCol);
        db.Execute("DROP TRIGGER FailMarker");
        Assert.Equal(0, await fixture.Service.RepairIncompletePaymentsAsync());
        Assert.Equal(2, db.OrderData.Single().StatusRevision);
        Assert.Single(db.GetTable<OrderPaymentMigrationState>());
    }

    [Fact]
    public async Task SafelySkippedOrdersCompleteStartupPassButRemainAvailableToManualRepair()
    {
        using var fixture = new Fixture();
        using var db = fixture.Factory.GetDatabase();
        var id = fixture.AddMappedIncomplete();
        db.Insert(new CheckoutPaymentOperationData { OrderId = id, Owner = "checkout" });
        Assert.Equal(0, await fixture.Service.RepairIncompletePaymentsAsync());
        Assert.Single(db.GetTable<OrderPaymentMigrationState>());
        db.GetTable<CheckoutPaymentOperationData>().Delete();
        Assert.Equal(0, await fixture.Service.RepairIncompletePaymentsAsync());
        Assert.Equal("Pending", db.OrderData.Single().PaymentStateCol);
        Assert.Equal(1, (await fixture.Service.MigrateAsync()).Migrated);
        Assert.Equal("NotStarted", db.OrderData.Single().PaymentStateCol);
    }

    [Fact]
    public async Task StartupShutdownBeforeApplicationStartedLeavesOrdersUntouched()
    {
        using var fixture = new Fixture(managerAccess: false);
        fixture.Add("Incomplete");
        using var started = new CancellationTokenSource();
        var lifetime = new Mock<IHostApplicationLifetime>();
        lifetime.SetupGet(x => x.ApplicationStarted).Returns(started.Token);
        await using var provider = new ServiceCollection().BuildServiceProvider();
        using var worker = new LegacyPaymentMigrationHostedService(provider, lifetime.Object, NullLogger<LegacyPaymentMigrationHostedService>.Instance);
        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);
        using var db = fixture.Factory.GetDatabase();
        Assert.Equal(0, db.OrderData.Single().StatusMappingVersion);
    }

    [Theory]
    [InlineData("Incomplete")]
    [InlineData("3")]
    public async Task RepairsPreviouslyMappedIncompleteWithoutChangingOrderData(string legacy)
    {
        using var fixture = new Fixture();
        var id = fixture.Add(legacy);
        using var db = fixture.Factory.GetDatabase();
        db.OrderData.Where(x => x.UniqueId == id)
            .Set(x => x.StatusMappingVersion, 1).Set(x => x.StatusRevision, 7)
            .Set(x => x.OriginalOrderStatusCol, legacy).Set(x => x.OrderStateCol, "Draft")
            .Set(x => x.PaymentStateCol, "Pending").Set(x => x.FulfillmentStateCol, "Unfulfilled").Update();
        var before = db.OrderData.Single();
        var preview = await fixture.Service.PreviewAsync();
        Assert.True(preview.Orders.Single().Eligible);
        Assert.Equal(PaymentStatus.NotStarted, preview.Orders.Single().Status.PaymentStatus);
        Assert.Equal("Pending", db.OrderData.Single().PaymentStateCol);
        Assert.Equal(1, (await fixture.Service.MigrateAsync()).Migrated);
        var saved = db.OrderData.Single();
        Assert.Equal(PaymentStatus.NotStarted, saved.Status.PaymentStatus);
        Assert.Equal(8, saved.StatusRevision);
        Assert.Equal(ProtectedFields(before), ProtectedFields(saved));
        Assert.Equal(0, (await fixture.Service.MigrateAsync()).Migrated);
        Assert.Empty(db.OrderActivityLog);
        fixture.Handler.VerifyNoOtherCalls();
        fixture.Stock.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("Preparing")]
    [InlineData("Submitted")]
    [InlineData("Released")]
    [InlineData("Completed")]
    [InlineData("Payment")]
    [InlineData("Transaction")]
    [InlineData("Lock")]
    [InlineData("PaidDate")]
    [InlineData("WaitingForPayment")]
    [InlineData("OriginalWaitingForPayment")]
    [InlineData("LegacyPayment")]
    [InlineData("UnknownLegacyPayment")]
    public async Task RepairNeverResetsOrdersWithPaymentEvidence(string evidence)
    {
        using var fixture = new Fixture();
        var id = fixture.Add("Incomplete");
        using var db = fixture.Factory.GetDatabase();
        db.OrderData.Where(x => x.UniqueId == id)
            .Set(x => x.StatusMappingVersion, 1).Set(x => x.StatusRevision, 1)
            .Set(x => x.OriginalOrderStatusCol, "Incomplete").Set(x => x.OrderStateCol, "Draft")
            .Set(x => x.PaymentStateCol, "Pending").Set(x => x.FulfillmentStateCol, "Unfulfilled").Update();
        if (Enum.TryParse<CheckoutPaymentAttemptState>(evidence, out var attemptState))
            db.Insert(new CheckoutPaymentAttemptData { OrderId = id, AttemptId = Guid.NewGuid(), State = attemptState });
        else if (evidence == "Payment")
            db.Insert(new OrderPayment { OrderUniqueId = id, PaymentId = Guid.NewGuid() });
        else if (evidence == "Transaction")
            db.Insert(new OrderPaymentTransaction { OrderUniqueId = id, Type = PaymentTransactionType.Manual, ManualStatusCol = "Pending" });
        else if (evidence == "Lock")
            db.Insert(new CheckoutPaymentOperationData { OrderId = id, Owner = "checkout" });
        else if (evidence == "PaidDate")
            db.OrderData.Where(x => x.UniqueId == id).Set(x => x.PaidDate, DateTime.UtcNow).Update();
        else if (evidence == "WaitingForPayment")
            db.OrderData.Where(x => x.UniqueId == id).Set(x => x.OrderStatusCol, evidence).Update();
        else if (evidence == "OriginalWaitingForPayment")
            db.OrderData.Where(x => x.UniqueId == id).Set(x => x.OriginalOrderStatusCol, "WaitingForPayment").Update();
        else
        {
            db.CreateTable<LegacyPaymentOrderRow>();
            db.Insert(new LegacyPaymentOrderRow
            {
                UniqueId = Guid.NewGuid(), ReferenceId = 1,
                EkomPaymentSettingsData = evidence == "LegacyPayment"
                    ? System.Text.Json.JsonSerializer.Serialize(new { OrderUniqueId = id }) : "{}",
            });
        }
        Assert.DoesNotContain((await fixture.Service.PreviewAsync()).Orders, x => x.Eligible);
        Assert.Equal(0, (await fixture.Service.MigrateAsync()).Migrated);
        Assert.Equal("Pending", db.OrderData.Single().PaymentStateCol);
        Assert.Equal(0, await fixture.Service.RepairIncompletePaymentsAsync());
        Assert.Equal("Pending", db.OrderData.Single().PaymentStateCol);
        Assert.Equal(1, db.OrderData.Single().StatusRevision);
    }

    [Fact]
    public async Task RepairRechecksPaymentStartedAfterPreview()
    {
        using var fixture = new Fixture();
        var id = fixture.Add("Incomplete");
        using var db = fixture.Factory.GetDatabase();
        db.OrderData.Where(x => x.UniqueId == id)
            .Set(x => x.StatusMappingVersion, 1).Set(x => x.OriginalOrderStatusCol, "Incomplete")
            .Set(x => x.OrderStateCol, "Draft").Set(x => x.PaymentStateCol, "Pending")
            .Set(x => x.FulfillmentStateCol, "Unfulfilled").Update();
        Assert.True((await fixture.Service.PreviewAsync()).Orders.Single().Eligible);
        db.Insert(new OrderPayment { OrderUniqueId = id, PaymentId = Guid.NewGuid() });
        Assert.Equal(0, (await fixture.Service.MigrateAsync()).Migrated);
        Assert.Equal("Pending", db.OrderData.Single().PaymentStateCol);
    }

    [Fact]
    public async Task UnmigratedIncompleteWithHistoricalAttemptStaysPending()
    {
        using var fixture = new Fixture();
        var id = fixture.Add("Incomplete");
        using var db = fixture.Factory.GetDatabase();
        db.Insert(new CheckoutPaymentAttemptData { OrderId = id, AttemptId = Guid.NewGuid(), State = CheckoutPaymentAttemptState.Released });
        Assert.Equal(PaymentStatus.Pending, (await fixture.Service.PreviewAsync()).Orders.Single().Status.PaymentStatus);
        Assert.Equal(1, (await fixture.Service.MigrateAsync()).Migrated);
        Assert.Equal("Pending", db.OrderData.Single().PaymentStateCol);
        Assert.Equal(0, (await fixture.Service.MigrateAsync()).Migrated);
    }

    [Theory]
    [InlineData(true, OrderStatus.Closed)]
    [InlineData(false, OrderStatus.Open)]
    public async Task PreviewMatchesPersistedMappingAndMigrationIsIdempotent(bool autoClose, OrderStatus dispatchedState)
    {
        using var fixture = new Fixture(autoClose);
        var expected = new[]
        {
            ("Incomplete", OrderStatus.Draft, PaymentStatus.NotStarted, FulfillmentStatus.Unfulfilled),
            ("WaitingForPayment", OrderStatus.Draft, PaymentStatus.Pending, FulfillmentStatus.Unfulfilled),
            ("Wishlist", OrderStatus.Draft, PaymentStatus.Pending, FulfillmentStatus.Unfulfilled),
            ("Pending", OrderStatus.Open, PaymentStatus.Pending, FulfillmentStatus.Unfulfilled),
            ("OfflinePayment", OrderStatus.Open, PaymentStatus.Paid, FulfillmentStatus.Unfulfilled),
            ("PaymentFailed", OrderStatus.Draft, PaymentStatus.Failed, FulfillmentStatus.Unfulfilled),
            ("ReadyForDispatch", OrderStatus.Open, PaymentStatus.Paid, FulfillmentStatus.Unfulfilled),
            ("ReadyForDispatchWhenStockArrives", OrderStatus.Open, PaymentStatus.Paid, FulfillmentStatus.Unfulfilled),
            ("ReadyForPickup", OrderStatus.Open, PaymentStatus.Paid, FulfillmentStatus.Packed),
            ("Dispatched", dispatchedState, PaymentStatus.Paid, FulfillmentStatus.Fulfilled),
            ("Closed", OrderStatus.Closed, PaymentStatus.Paid, FulfillmentStatus.Fulfilled),
            ("Cancelled", OrderStatus.Cancelled, PaymentStatus.Pending, FulfillmentStatus.Unfulfilled),
        };
        foreach (var item in expected) fixture.Add(item.Item1);
        foreach (var legacy in new[] { "Returned", "Unknown" }) fixture.Add(legacy);
        var locked = fixture.Add("WaitingForPayment");
        using var db = fixture.Factory.GetDatabase();
        db.Insert(new CheckoutPaymentOperationData { OrderId = locked, Owner = "checkout-in-progress" });
        var before = db.OrderData.OrderBy(x => x.ReferenceId).ToArray();
        var preview = await fixture.Service.PreviewAsync();
        Assert.Equal(0, db.OrderData.Count(x => x.StatusMappingVersion != 0));
        Assert.Equal(expected.Length, preview.Orders.Count(x => x.Eligible));
        var applied = await fixture.Service.MigrateAsync();
        Assert.Equal(expected.Length, applied.Migrated);
        Assert.Equal(preview.Orders.Select(x => (x.OrderId, x.Status.OrderStatus, x.Status.Revision)),
            applied.Orders.Select(x => (x.OrderId, x.Status.OrderStatus, x.Status.Revision)));
        var after = db.OrderData.OrderBy(x => x.ReferenceId).ToArray();
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].Item2, after[i].Status.OrderStatus);
            Assert.Equal(expected[i].Item3, after[i].Status.PaymentStatus);
            Assert.Equal(expected[i].Item4, after[i].Status.FulfillmentStatus);
            Assert.Equal(expected[i].Item1, after[i].OriginalOrderStatusCol);
            Assert.Equal(1, after[i].StatusRevision);
        }
        Assert.Equal(before.Select(ProtectedFields), after.Select(ProtectedFields));
        Assert.All(after.Skip(expected.Length), row => Assert.Equal(0, row.StatusMappingVersion));
        Assert.Equal(0, (await fixture.Service.MigrateAsync()).Migrated);
        Assert.Empty(db.GetTable<OrderActivityLog>());
        fixture.Handler.VerifyNoOtherCalls();
        fixture.Stock.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("Cancelled")]
    [InlineData("Pending")]
    [InlineData("WaitingForPayment")]
    public async Task SubmittedPaymentAttemptIsNotMigratedEvenWithoutAnOperationOwner(string legacyStatus)
    {
        using var fixture = new Fixture();
        var id = fixture.Add(legacyStatus);
        var attemptId = Guid.NewGuid();
        using var db = fixture.Factory.GetDatabase();
        db.Insert(new CheckoutPaymentAttemptData { OrderId = id, AttemptId = attemptId, State = CheckoutPaymentAttemptState.Submitted, CreatedUtc = DateTime.UtcNow });
        db.Insert(new CheckoutPaymentOperationData { OrderId = id, ActiveAttemptId = attemptId });
        Assert.False((await fixture.Service.PreviewAsync()).Orders.Single().Eligible);
        Assert.Equal(0, (await fixture.Service.MigrateAsync()).Migrated);
    }

    [Theory]
    [InlineData("Paid", "Fulfilled", true, false)]
    [InlineData("Authorized", "Packed", false, false)]
    [InlineData("Pending", "Unfulfilled", true, true)]
    [InlineData("Invalid", "Unfulfilled", false, true)]
    [InlineData("Paid", "Invalid", false, true)]
    public async Task CancelledPreservesEvidenceAndSkipsConflicts(string payment, string fulfillment, bool paid, bool review)
    {
        using var fixture = new Fixture();
        var id = fixture.Add("Cancelled");
        using var db = fixture.Factory.GetDatabase();
        db.OrderData.Where(x => x.UniqueId == id)
            .Set(x => x.PaymentStateCol, payment).Set(x => x.FulfillmentStateCol, fulfillment)
            .Set(x => x.PaidDate, paid ? DateTime.UtcNow : (DateTime?)null).Update();
        var preview = (await fixture.Service.PreviewAsync()).Orders.Single();
        Assert.Equal(review, preview.Status.RequiresReview);
        Assert.Equal(!review, preview.Eligible);
        Assert.Equal(review ? 0 : 1, (await fixture.Service.MigrateAsync()).Migrated);
        var saved = db.OrderData.Single();
        Assert.Equal(payment, saved.PaymentStateCol);
        Assert.Equal(fulfillment, saved.FulfillmentStateCol);
        Assert.Equal(review ? 0 : 1, saved.StatusMappingVersion);
    }

    [Fact]
    public async Task CancelledPreservesPaidDateAndPartialFulfillmentQuantities()
    {
        using var fixture = new Fixture();
        var id = fixture.Add("Cancelled");
        using var db = fixture.Factory.GetDatabase();
        var paidDate = DateTime.UtcNow;
        var quantities = System.Text.Json.JsonSerializer.Serialize(new Dictionary<Guid, decimal> { [Guid.NewGuid()] = 1 });
        db.OrderData.Where(x => x.UniqueId == id).Set(x => x.PaidDate, paidDate)
            .Set(x => x.FulfillmentStateCol, "PartiallyFulfilled")
            .Set(x => x.FulfilledQuantitiesJson, quantities).Update();
        Assert.Equal(1, (await fixture.Service.MigrateAsync()).Migrated);
        var saved = db.OrderData.Single();
        Assert.Equal("Cancelled", saved.OrderStateCol);
        Assert.Equal("Paid", saved.PaymentStateCol);
        Assert.Equal("PartiallyFulfilled", saved.FulfillmentStateCol);
        Assert.Equal(quantities, saved.FulfilledQuantitiesJson);
        Assert.Equal(paidDate, saved.PaidDate);
        Assert.Empty(db.GetTable<OrderActivityLog>());
        fixture.Handler.VerifyNoOtherCalls();
        fixture.Stock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CancelledWithActiveCheckoutOwnerIsNotMigrated()
    {
        using var fixture = new Fixture();
        var id = fixture.Add("Cancelled");
        using var db = fixture.Factory.GetDatabase();
        db.Insert(new CheckoutPaymentOperationData { OrderId = id, Owner = "active-checkout" });
        Assert.False((await fixture.Service.PreviewAsync()).Orders.Single().Eligible);
        Assert.Equal(0, (await fixture.Service.MigrateAsync()).Migrated);
    }

    [Fact]
    public async Task CancelledWithUnresolvedFulfilledQuantitiesIsNotMigrated()
    {
        using var fixture = new Fixture();
        var id = fixture.Add("Cancelled");
        using var db = fixture.Factory.GetDatabase();
        var quantities = System.Text.Json.JsonSerializer.Serialize(new Dictionary<Guid, decimal> { [Guid.NewGuid()] = 1 });
        db.OrderData.Where(x => x.UniqueId == id).Set(x => x.FulfilledQuantitiesJson, quantities).Update();
        Assert.True((await fixture.Service.PreviewAsync()).Orders.Single().Status.RequiresReview);
        Assert.Equal(0, (await fixture.Service.MigrateAsync()).Migrated);
        Assert.Equal(quantities, db.OrderData.Single().FulfilledQuantitiesJson);
    }

    [Fact]
    public async Task PagingDoesNotSkipOrdersAndRespectsStoreAccess()
    {
        using var fixture = new Fixture();
        for (var i = 0; i < 103; i++) fixture.Add("Pending");
        fixture.Add("Pending", "other-store");
        var first = await fixture.Service.MigrateAsync();
        Assert.True(first.HasMore);
        Assert.Equal(100, first.Migrated);
        var second = await fixture.Service.MigrateAsync(first.NextReferenceId);
        Assert.False(second.HasMore);
        Assert.Equal(3, second.Migrated);
        using var db = fixture.Factory.GetDatabase();
        Assert.Equal(0, db.OrderData.Single(x => x.StoreAlias == "other-store").StatusMappingVersion);
    }

    [Theory]
    [InlineData(true, OrderStatus.Closed)]
    [InlineData(false, OrderStatus.Open)]
    public async Task SystemFulfillmentClosesOnlyWhenConfigured(bool autoClose, OrderStatus expected)
    {
        using var basket = new CheckoutPaymentWindowFixture(reservations: false);
        using var source = basket.Database.Factory.GetDatabase();
        using var fixture = new Fixture(autoClose);
        var id = fixture.Add("ReadyForDispatch");
        using var db = fixture.Factory.GetDatabase();
        var payload = source.OrderData.Single(x => x.UniqueId == basket.OrderId).OrderInfo;
        db.OrderData.Where(x => x.UniqueId == id).Set(x => x.OrderInfo, payload).Update();
        await fixture.Service.MigrateAsync();
        var notFulfilled = await fixture.Service.ChangeAsync(id, new(1, "Fulfill", new Dictionary<Guid, decimal> { [basket.LineKey] = 0 }));
        Assert.Equal(OrderStatus.Open, notFulfilled.OrderStatus);
        var fulfilled = await fixture.Service.ChangeAsSystemAsync(id, new("Fulfill", "Warehouse", ExpectedRevision: 2, Notify: false));
        Assert.Equal(expected, fulfilled.OrderStatus);
        Assert.Equal(FulfillmentStatus.Fulfilled, fulfilled.FulfillmentStatus);
        Assert.Equal(1, fulfilled.FulfilledQuantities![basket.LineKey]);
        var saved = db.OrderData.Single(x => x.UniqueId == id);
        Assert.Equal(payload, saved.OrderInfo);
        Assert.Equal(123.45m, saved.TotalAmount);
        Assert.Equal(expected, saved.Status.OrderStatus);
        fixture.Stock.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, null, OrderStatus.Closed)]
    [InlineData(true, null, OrderStatus.Closed)]
    [InlineData(false, null, OrderStatus.Open)]
    [InlineData(true, false, OrderStatus.Open)]
    [InlineData(false, true, OrderStatus.Closed)]
    public async Task ManagerFulfillmentRespectsStoreAndGlobalClosingSettings(
        bool? global, bool? store, OrderStatus expected)
    {
        using var fixture = new Fixture();
        fixture.Settings["Ekom:AutoClosePaidAndFulfilledOrders"] = global?.ToString();
        fixture.Settings["Ekom:Stores:main:AutoClosePaidAndFulfilledOrders"] = store?.ToString();
        var id = await fixture.AddPaidOrderWithLineAsync();

        var result = await fixture.Service.ChangeAsync(id, new(1, "Fulfill"));

        Assert.Equal(expected, result.OrderStatus);
        Assert.Equal(FulfillmentStatus.Fulfilled, result.FulfillmentStatus);
        Assert.Equal(2, result.Revision);
        using var db = fixture.Factory.GetDatabase();
        Assert.Equal(expected, db.OrderData.Single(x => x.UniqueId == id).Status.OrderStatus);
        var log = db.OrderActivityLog.Single(x => x.Key == id);
        Assert.Equal(expected == OrderStatus.Closed, log.Log.EndsWith(". Closed automatically.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ManagerAutoCloseRequiresNewFullFulfillmentAndHonorsReopening()
    {
        using var fixture = new Fixture();
        var id = await fixture.AddPaidOrderWithLineAsync();
        await fixture.Service.ChangeAsync(id, new(1, "PaymentPending"));
        var unpaid = await fixture.Service.ChangeAsync(id, new(2, "Fulfill"));
        Assert.Equal(OrderStatus.Open, unpaid.OrderStatus);
        var paid = await fixture.Service.ChangeAsync(id, new(3, "PaymentPaid"));
        Assert.Equal(OrderStatus.Open, paid.OrderStatus);
        var repeated = await fixture.Service.ChangeAsync(id, new(4, "Fulfill"));
        Assert.Equal(OrderStatus.Open, repeated.OrderStatus);

        await fixture.Service.ChangeAsync(id, new(5, "Close"));
        await fixture.Service.ChangeAsync(id, new(6, "Reopen"));
        await fixture.Service.ChangeAsync(id, new(7, "Packed"));
        var reopened = await fixture.Service.ChangeAsync(id, new(8, "Fulfill", Notify: true));
        Assert.True(reopened.AutoCloseSuppressed);
        Assert.Equal(OrderStatus.Open, reopened.OrderStatus);
    }

    [Fact]
    public async Task EveryStatusChangeRaisesItsOwnEvent()
    {
        using var basket = new CheckoutPaymentWindowFixture(reservations: false);
        using var source = basket.Database.Factory.GetDatabase();
        using var fixture = new Fixture(true);
        var id = fixture.Add("ReadyForDispatch");
        using var db = fixture.Factory.GetDatabase();
        var payload = source.OrderData.Single(x => x.UniqueId == basket.OrderId).OrderInfo;
        db.OrderData.Where(x => x.UniqueId == id).Set(x => x.OrderInfo, payload).Update();
        await fixture.Service.MigrateAsync();

        var raised = new List<string>();
        Func<object, OrderStatusChangedEventArgs, CancellationToken, Task> onOrder = (_, e, _) =>
        {
            if (e.OrderUniqueId == id) raised.Add($"Order:{e.PreviousStatus}->{e.Status}:{e.OrderInfo?.UniqueId == id}");
            return Task.CompletedTask;
        };
        Func<object, PaymentStatusChangedEventArgs, CancellationToken, Task> onPayment = (_, e, _) =>
        {
            if (e.OrderUniqueId == id) raised.Add($"Payment:{e.PreviousStatus}->{e.Status}:{e.OrderInfo?.UniqueId == id}");
            return Task.CompletedTask;
        };
        Func<object, FulfillmentStatusChangedEventArgs, CancellationToken, Task> onFulfillment = (_, e, _) =>
        {
            if (e.OrderUniqueId == id) raised.Add($"Fulfillment:{e.PreviousStatus}->{e.Status}:{e.OrderInfo?.UniqueId == id}");
            return Task.CompletedTask;
        };
        OrderEvents.OrderStatusChangedAsync += onOrder;
        OrderEvents.PaymentStatusChangedAsync += onPayment;
        OrderEvents.FulfillmentStatusChangedAsync += onFulfillment;
        try
        {
            await fixture.Service.ChangeAsync(id, new(1, "Picking", Notify: true));
            await fixture.Service.ChangeAsync(id, new(2, "Picking", Notify: true));
            await fixture.Service.ChangeAsync(id, new(3, "Picked"));
            await fixture.Service.ChangeAsync(id, new(4, "Packed", Notify: true));
            await fixture.Service.ChangeAsync(id, new(5, "Fulfill", Notify: true));
            await fixture.Service.ChangeAsync(id, new(6, "Reopen", Notify: true));
        }
        finally
        {
            OrderEvents.OrderStatusChangedAsync -= onOrder;
            OrderEvents.PaymentStatusChangedAsync -= onPayment;
            OrderEvents.FulfillmentStatusChangedAsync -= onFulfillment;
        }

        // Setting the status an order already has raises nothing, and neither does a change made with
        // events switched off (Picked). Fulfillment and automatic closing share one revision.
        Assert.Equal(new[]
        {
            "Fulfillment:Unfulfilled->Picking:True",
            "Fulfillment:Picked->Packed:True",
            "Order:Open->Closed:True",
            "Fulfillment:Packed->Fulfilled:True",
            "Order:Closed->Open:True",
        }, raised);
    }

    [Fact]
    public async Task ACancelledOrderIsReopenedWithItsLegacyStatusAndAnActivityLogEntry()
    {
        using var fixture = new Fixture();
        var id = fixture.Add("ReadyForDispatch");
        await fixture.Service.MigrateAsync();
        var cancelled = await fixture.Service.ChangeAsync(id, new(1, "Cancel"));
        Assert.Equal(OrderStatus.Cancelled, cancelled.OrderStatus);

        var reopened = await fixture.Service.ChangeAsync(id, new(2, "Reopen"));

        Assert.Equal(OrderStatus.Open, reopened.OrderStatus);
        Assert.Equal(PaymentStatus.Paid, reopened.PaymentStatus);
        using var db = fixture.Factory.GetDatabase();
        var saved = db.OrderData.Single(x => x.UniqueId == id);
        Assert.Equal("Open", saved.OrderStateCol);
        Assert.Equal("ReadyForDispatch", saved.OrderStatusCol);
        Assert.Contains(db.GetTable<OrderActivityLog>().Where(x => x.Key == id).Select(x => x.Log).ToList(),
            log => log.StartsWith("Reopen: Cancelled/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ReopenPersistsSuppressionAndExplicitCloseChecksRevision()
    {
        using var fixture = new Fixture();
        var id = fixture.Add("Dispatched");
        await fixture.Service.MigrateAsync();
        var reopened = await fixture.Service.ChangeAsync(id, new(1, "Reopen"));
        Assert.Equal(OrderStatus.Open, reopened.OrderStatus);
        Assert.True(reopened.AutoCloseSuppressed);
        using var db = fixture.Factory.GetDatabase();
        var saved = db.OrderData.Single(x => x.UniqueId == id);
        OrderStateRules.AutoClose(saved, true);
        Assert.Equal(OrderStatus.Open, saved.Status.OrderStatus);
        await Assert.ThrowsAsync<EkomHttpException>(() => fixture.Service.ChangeAsync(id, new(1, "Close")));
        var closed = await fixture.Service.ChangeAsync(id, new(2, "Close"));
        Assert.Equal(OrderStatus.Closed, closed.OrderStatus);
        Assert.Equal(3, closed.Revision);
        Assert.Equal(2, db.GetTable<OrderActivityLog>().Count());
    }

    // Optional local rehearsal: caller supplies a disposable SQLite BACKUP, never a running site database.
    [Fact]
    public async Task RehearseCopiedSampleDatabaseWhenRequested()
    {
        var path = Environment.GetEnvironmentVariable("EKOM_STATUS_REHEARSAL_DB");
        if (string.IsNullOrEmpty(path)) return;
        Assert.StartsWith("/tmp/ekom-status-rehearsal-", path);
        using var fixture = new Fixture(path: path);
        using var db = fixture.Factory.GetDatabase();
        var before = db.OrderData.OrderBy(x => x.ReferenceId).ToArray();
        var report = new List<object>();
        var cursor = 0;
        do
        {
            var preview = await fixture.Service.PreviewAsync(cursor);
            var result = await fixture.Service.MigrateAsync(cursor);
            Assert.Equal(preview.Orders.Select(x => (x.OrderId, x.Status.OrderStatus, x.Status.PaymentStatus, x.Status.FulfillmentStatus, x.Eligible)),
                result.Orders.Select(x => (x.OrderId, x.Status.OrderStatus, x.Status.PaymentStatus, x.Status.FulfillmentStatus, x.Eligible)));
            report.AddRange(result.Orders.Select(x => new { x.ReferenceId, x.Status.LegacyStatus, Order = x.Status.OrderStatus?.ToString(), Payment = x.Status.PaymentStatus?.ToString(), Fulfillment = x.Status.FulfillmentStatus?.ToString(), x.Eligible }));
            cursor = result.NextReferenceId;
            if (!result.HasMore) break;
        } while (true);
        Assert.Equal(before.Select(ProtectedFields), db.OrderData.OrderBy(x => x.ReferenceId).ToArray().Select(ProtectedFields));
        Assert.Equal(0, (await fixture.Service.MigrateAsync()).Migrated);
        fixture.Handler.VerifyNoOtherCalls();
        fixture.Stock.VerifyNoOtherCalls();
        await File.WriteAllTextAsync(path + ".report.json", System.Text.Json.JsonSerializer.Serialize(report, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    }

    [Fact]
    public async Task SystemChangeNeedsNoBackofficeUserAndRecordsItsActor()
    {
        using var fixture = new Fixture(managerAccess: false);
        var id = fixture.Add("ReadyForDispatch");

        // The manager path still refuses a caller without access.
        var denied = await Assert.ThrowsAsync<EkomHttpException>(() => fixture.Service.ChangeAsync(id, new(1, "Packed")));
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, denied.StatusCode);

        var packed = await fixture.Service.ChangeAsSystemAsync(id, new("Packed", "Warehouse sync"));

        Assert.Equal(FulfillmentStatus.Packed, packed.FulfillmentStatus);
        using var db = fixture.Factory.GetDatabase();
        var log = db.OrderActivityLog.Single(x => x.Key == id);
        Assert.Equal("Warehouse sync", log.UserName);
        Assert.StartsWith("Packed:", log.Log);
    }

    [Fact]
    public async Task SystemChangeChecksTheRevisionOnlyWhenOneIsGiven()
    {
        using var fixture = new Fixture(managerAccess: false);
        var id = fixture.Add("ReadyForDispatch");

        var stale = await Assert.ThrowsAsync<EkomHttpException>(
            () => fixture.Service.ChangeAsSystemAsync(id, new("Packed", "Warehouse sync", ExpectedRevision: 7)));
        Assert.Equal(System.Net.HttpStatusCode.Conflict, stale.StatusCode);

        var first = await fixture.Service.ChangeAsSystemAsync(id, new("Picking", "Warehouse sync"));
        var second = await fixture.Service.ChangeAsSystemAsync(id, new("Packed", "Warehouse sync", ExpectedRevision: first.Revision));

        Assert.Equal(FulfillmentStatus.Packed, second.FulfillmentStatus);
    }

    [Fact]
    public async Task SystemChangeStillRequiresPaymentAndFulfillmentToClose()
    {
        using var fixture = new Fixture(managerAccess: false);
        var id = fixture.Add("Pending");

        // The manager override does not apply to integrations.
        var invalid = await Assert.ThrowsAsync<EkomHttpException>(
            () => fixture.Service.ChangeAsSystemAsync(id, new("Close", "Nightly job")));
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, invalid.StatusCode);

        var missing = await Assert.ThrowsAsync<EkomHttpException>(
            () => fixture.Service.ChangeAsSystemAsync(Guid.NewGuid(), new("Packed", "Nightly job")));
        Assert.Equal(System.Net.HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SystemChangeRequiresAnActor(string actor)
    {
        using var fixture = new Fixture(managerAccess: false);
        var id = fixture.Add("ReadyForDispatch");

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Service.ChangeAsSystemAsync(id, new("Packed", actor)));
    }

    private static object ProtectedFields(OrderData row) => new { row.UniqueId, row.OrderStatusCol, row.OrderInfo, row.TotalAmount, row.Currency, row.PaidDate, row.CreateDate, row.UpdateDate };

    private sealed class Fixture : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly MemoryCache _cache = new(new MemoryCacheOptions());
        public IConfiguration Settings { get; }
        public DatabaseFactory Factory { get; }
        public OrderStateService Service { get; }
        public Mock<IOrderStatusPersistenceHandler> Handler { get; } = new(MockBehavior.Strict);
        public Mock<IStockReservationService> Stock { get; } = new(MockBehavior.Strict);

        public Fixture(bool autoClose = true, string? path = null, bool managerAccess = true, IMemoryCache? migrationCache = null)
        {
            var connectionString = path == null ? $"Data Source=status-migration-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Pooling=False" : $"Data Source={path};Pooling=False";
            _connection = new SqliteConnection(connectionString);
            _connection.Open();
            var root = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:umbracoDbDSN"] = connectionString,
                ["ConnectionStrings:umbracoDbDSN_ProviderName"] = "Microsoft.Data.Sqlite",
                ["Ekom:AutoClosePaidAndFulfilledOrders"] = autoClose.ToString(),
            }).Build();
            Settings = root;
            Factory = new DatabaseFactory(root, Mock.Of<IHostEnvironment>(x => x.ContentRootPath == AppContext.BaseDirectory));
            if (path == null) new DatabaseService(Factory, NullLogger<DatabaseService>.Instance, new StockReservationReadiness()).CreateTables();
            var access = new Mock<IManagerAccessService>();
            access.Setup(x => x.CanAccessManager()).Returns(managerAccess);
            access.Setup(x => x.CanAccessStore(It.IsAny<string>())).Returns<string>(x => x is "main" or "Store");
            access.Setup(x => x.GetAllowedStoreAliases()).Returns(new[] { "main", "Store" });
            var attempts = new CheckoutPaymentAttemptService(Factory, Stock.Object, new ActivityLogRepository(NullLogger<ActivityLogRepository>.Instance, Factory), NullLogger<CheckoutPaymentAttemptService>.Instance, _cache);
            Handler.Setup(x => x.PersistAsync(It.IsAny<DbContext>(), It.IsAny<OrderData>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            Service = new(Factory, new Configuration(root), access.Object, migrationCache ?? _cache, attempts, new HttpContextAccessor(), new[] { Handler.Object });
        }

        public Guid Add(string status, string store = "main")
        {
            var id = Guid.NewGuid();
            using var db = Factory.GetDatabase();
            db.Insert(new OrderData { UniqueId = id, StoreAlias = store, OrderStatusCol = status, OrderInfo = "{}", TotalAmount = 123.45m, Currency = "ISK" });
            return id;
        }

        public async Task<Guid> AddPaidOrderWithLineAsync()
        {
            using var basket = new CheckoutPaymentWindowFixture(reservations: false);
            using var source = basket.Database.Factory.GetDatabase();
            var payload = source.OrderData.Single(x => x.UniqueId == basket.OrderId).OrderInfo;
            var id = Add("ReadyForDispatch");
            using var db = Factory.GetDatabase();
            db.OrderData.Where(x => x.UniqueId == id).Set(x => x.OrderInfo, payload).Update();
            await Service.MigrateAsync();
            return id;
        }

        public Guid AddMappedIncomplete()
        {
            var id = Add("Incomplete");
            using var db = Factory.GetDatabase();
            db.OrderData.Where(x => x.UniqueId == id)
                .Set(x => x.StatusMappingVersion, 1).Set(x => x.StatusRevision, 1)
                .Set(x => x.OriginalOrderStatusCol, "Incomplete").Set(x => x.OrderStateCol, "Draft")
                .Set(x => x.PaymentStateCol, "Pending").Set(x => x.FulfillmentStateCol, "Unfulfilled").Update();
            return id;
        }

        public void Dispose() { _cache.Dispose(); _connection.Dispose(); }
    }
}
