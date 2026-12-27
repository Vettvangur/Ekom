using Ekom.Events;
using Ekom.Exceptions;
using Ekom.Models;
using Ekom.Models.Orders;
using Ekom.Models.Payments;
using Ekom.Repositories;
using Ekom.Services;
using LinqToDB;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Diagnostics;
using Xunit;

namespace Ekom.Tests.Tests;

[Collection("Reservations")]
public sealed class OrderPaymentsTests
{
    private static readonly Guid PaymentA = Guid.NewGuid();
    private static readonly Guid PaymentB = Guid.NewGuid();

    public static TheoryData<string, PaymentStatus?> CalculatorCases => new()
    {
        { "", null },
        { "A:Requested", PaymentStatus.Pending },
        { "A:Requested,A:Failed", PaymentStatus.Failed },
        { "A:Requested,A:Cancelled", PaymentStatus.Pending },
        { "A:Requested,A:Failed,B:Requested", PaymentStatus.Pending },
        { "A:Requested,A:Authorized", PaymentStatus.Authorized },
        { "A:Requested,A:Authorized,A:Voided", PaymentStatus.Voided },
        { "A:Requested,A:Authorized,B:Requested,B:Failed", PaymentStatus.Authorized },
        { "A:Requested,A:Captured", PaymentStatus.Paid },
        { "A:Requested,A:Captured=40", PaymentStatus.PartiallyPaid },
        { "A:Requested,A:Captured=40,B:Requested,B:Captured=60", PaymentStatus.Paid },
        { "A:Requested,A:Captured,A:Refunded=30", PaymentStatus.PartiallyRefunded },
        { "A:Requested,A:Captured,A:Refunded", PaymentStatus.Refunded },
        // A late failure of an abandoned attempt never downgrades a paid order.
        { "A:Requested,B:Requested,B:Captured,A:Failed", PaymentStatus.Paid },
        // A manual choice overrides what came before it, and survives later failures.
        { "A:Requested,A:Failed,Manual=Paid", PaymentStatus.Paid },
        { "A:Requested,Manual=Paid,A:Failed", PaymentStatus.Paid },
        { "A:Requested,A:Captured,Manual=Pending", PaymentStatus.Pending },
        // A note never changes the status.
        { "A:Requested,A:Note", PaymentStatus.Pending },
        { "A:Requested,A:Captured,A:Note", PaymentStatus.Paid },
        { "A:Requested,A:Failed,A:Note", PaymentStatus.Failed },
        // Real money movement after a manual choice counts again.
        { "A:Requested,Manual=Pending,A:Captured", PaymentStatus.Paid },
        { "A:Requested,A:Captured,Manual=Paid,A:Refunded", PaymentStatus.Refunded },
    };

    [Theory]
    [MemberData(nameof(CalculatorCases))]
    public void CalculatorDerivesStatusFromTransactions(string history, PaymentStatus? expected)
        => Assert.Equal(expected, PaymentStatusCalculator.Calculate(Rows(history), 100m));

    [Theory]
    [InlineData("ISK", 42268.50, 42269, PaymentStatus.Paid)]
    [InlineData("ISK", 42268.49, 42269, PaymentStatus.PartiallyPaid)]
    [InlineData("ISK", 42268, 42268.40, PaymentStatus.Paid)]
    [InlineData("USD", 99.99, 100, PaymentStatus.PartiallyPaid)]
    [InlineData(null, 99.80, 100, PaymentStatus.PartiallyPaid)]
    [InlineData("ZZZ", 99.80, 100, PaymentStatus.PartiallyPaid)]
    public void CalculatorComparesTotalsAtCurrencyPrecision(string? currency, decimal amount, decimal total, PaymentStatus expected)
    {
        var capture = new OrderPaymentTransaction { Type = PaymentTransactionType.Captured, Amount = amount, Currency = currency };

        Assert.Equal(expected, PaymentStatusCalculator.Calculate([capture], total));
    }

    [Fact]
    public void CalculatorRoundsTheSumOfCapturesOnlyWhenTheyShareACurrency()
    {
        var captures = Rows("A:Captured=49.40,B:Captured=50.40");
        foreach (var capture in captures) capture.Currency = "ISK";

        Assert.Equal(PaymentStatus.Paid, PaymentStatusCalculator.Calculate(captures, 100m));

        captures[1].Currency = "USD";
        Assert.Equal(PaymentStatus.PartiallyPaid, PaymentStatusCalculator.Calculate(captures, 100m));
    }

    [Theory]
    [InlineData(100.90, PaymentStatus.Paid)]
    [InlineData(100.89, PaymentStatus.PartiallyPaid)]
    public async Task EuroPaymentUsesThePersistedFractionalTotal(decimal captured, PaymentStatus expected)
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(totalAmount: 100.90m);
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { Amount = captured, Currency = "EUR" });

        var result = await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = payment.PaymentId,
            Type = PaymentTransactionType.Captured,
            TransactionId = "EUR-1",
        });

        using var db = fixture.Factory.GetDatabase();
        var order = await db.OrderData.SingleAsync();
        Assert.Equal(100.90m, order.TotalAmount);
        Assert.Equal(expected, result.PaymentStatus);
        Assert.Equal(expected, order.Status.PaymentStatus);
    }

    [Fact]
    public async Task FractionalIskCaptureMarksWholeKronaOrderPaidAndPreservesRecordedAmount()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(totalAmount: 42269m);
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { Amount = 42268.80m });

        var result = await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = payment.PaymentId,
            Type = PaymentTransactionType.Captured,
            TransactionId = "TX-1",
        });

        Assert.Equal(PaymentStatus.Paid, result.PaymentStatus);
        using var db = fixture.Factory.GetDatabase();
        Assert.Equal(PaymentStatus.Paid, (await db.OrderData.SingleAsync()).Status.PaymentStatus);
        var capture = await db.OrderPaymentTransactions.SingleAsync(x => x.TypeCol == nameof(PaymentTransactionType.Captured));
        Assert.Equal(42268.80m, capture.Amount);
    }

    [Fact]
    public async Task CaptureMarksOrderPaidLogsWithOrderNumberAndIsStoredOnce()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder();
        var recorded = new List<PaymentRecordedEventArgs>();
        Func<object, PaymentRecordedEventArgs, CancellationToken, Task> handler = (_, args, _) => { recorded.Add(args); return Task.CompletedTask; };
        OrderEvents.PaymentRecordedAsync += handler;
        try
        {
            var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));
            var capture = new PaymentTransaction
            {
                PaymentId = payment.PaymentId,
                Type = PaymentTransactionType.Captured,
                TransactionId = "TX-1",
                AuthorizationCode = "123456",
                MaskedCardNumber = "5587-40**-****-0014",
                CardBrand = "Mastercard",
                Details = [new PaymentDetail("rrn", "RRN", "000000020512", true)],
                RawData = "{\"status\":\"OK\"}",
            };

            var first = await fixture.Payments.RecordAsync(capture);
            var second = await fixture.Payments.RecordAsync(capture);

            Assert.True(first.Recorded);
            Assert.Equal(PaymentStatus.Paid, first.PaymentStatus);
            Assert.False(second.Recorded);
            Assert.Equal(PaymentStatus.Paid, second.PaymentStatus);

            using var db = fixture.Factory.GetDatabase();
            Assert.Equal(2, await db.OrderPaymentTransactions.CountAsync(x => x.OrderUniqueId == orderId));
            var order = await db.OrderData.SingleAsync(x => x.UniqueId == orderId);
            Assert.Equal(PaymentStatus.Paid, order.Status.PaymentStatus);
            Assert.Equal(2, order.StatusRevision);
            Assert.Equal("ReadyForDispatch", order.OrderStatusCol);
            Assert.Equal("TX-1", (await db.OrderPayments.SingleAsync()).TransactionId);

            var log = await db.OrderActivityLog.SingleAsync(x => x.Key == orderId);
            Assert.Equal(OrderActivityLogType.Success, log.LogType);
            Assert.StartsWith("Payment successful. Order number: IS-1042;", log.Log, StringComparison.Ordinal);
            Assert.Contains("Transaction ID: TX-1", log.Log, StringComparison.Ordinal);
            Assert.Contains($"PaymentId: {payment.PaymentId}", log.Log, StringComparison.Ordinal);

            var args = Assert.Single(recorded, x => x.Payment.PaymentId == payment.PaymentId);
            Assert.Equal(PaymentStatus.Pending, args.PreviousPaymentStatus);
            Assert.Equal(PaymentStatus.Paid, args.PaymentStatus);

            var view = await fixture.Payments.GetForOrderAsync(orderId);
            Assert.Equal("Paid", view.Current!.Status);
            Assert.Equal("123456", view.Current.AuthorizationCode);
            Assert.Equal("Mastercard", view.Current.CardBrand);
            Assert.NotNull(view.Current.CapturedUtc);
            Assert.Equal("RRN", Assert.Single(view.Current.Details).Label);
            Assert.Equal(orderId, await fixture.Payments.FindOrderAsync("TX-1"));
            Assert.Equal(orderId, await fixture.Payments.FindOrderAsync(payment.PaymentId.ToString()));
        }
        finally
        {
            OrderEvents.PaymentRecordedAsync -= handler;
        }
    }

    [Fact]
    public async Task DeclinedAttemptThenRetryShowsBothAttemptsAndLateFailureKeepsOrderPaid()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder();
        var declined = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));
        var failed = await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = declined.PaymentId, Type = PaymentTransactionType.Failed, Message = "Declined: insufficient funds",
        });
        Assert.Equal(PaymentStatus.Failed, failed.PaymentStatus);

        var retry = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));
        await fixture.Payments.RecordAsync(new PaymentTransaction { PaymentId = retry.PaymentId, Type = PaymentTransactionType.Captured, TransactionId = "TX-2" });
        var late = await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = declined.PaymentId, Type = PaymentTransactionType.Failed, TransactionId = "late", Message = "Timed out",
        });

        Assert.True(late.Recorded);
        Assert.Equal(PaymentStatus.Paid, late.PaymentStatus);
        var view = await fixture.Payments.GetForOrderAsync(orderId);
        Assert.Equal(2, view.Attempts.Count);
        Assert.Equal(retry.PaymentId, view.Current!.PaymentId);
        Assert.Equal(retry.PaymentId, view.Attempts[0].PaymentId);
        Assert.Equal("Failed", view.Attempts[1].Status);
        Assert.Equal("Timed out", view.Attempts[1].Message);
        using var db = fixture.Factory.GetDatabase();
        Assert.Equal(OrderActivityLogType.Alert, (await db.OrderActivityLog.Where(x => x.Key == orderId).ToListAsync())[0].LogType);
    }

    [Fact]
    public async Task EveryPaymentStatusChangeRaisesItsOwnEvent()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder();
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));
        var raised = new List<string>();
        Func<object, PaymentStatusChangedEventArgs, CancellationToken, Task> onPayment = (_, e, _) =>
        {
            if (e.OrderUniqueId == orderId) raised.Add($"{e.PreviousStatus}->{e.Status}");
            return Task.CompletedTask;
        };
        OrderEvents.PaymentStatusChangedAsync += onPayment;
        try
        {
            // A gateway callback, the same callback delivered again, then a manual change in the manager.
            var capture = new PaymentTransaction { PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured, TransactionId = "tx-1" };
            await fixture.Payments.RecordAsync(capture);
            await fixture.Payments.RecordAsync(capture);
            using var db = fixture.Factory.GetDatabase();
            var revision = db.OrderData.Single(x => x.UniqueId == orderId).StatusRevision;
            await fixture.States.ChangeAsync(orderId, new OrderStateChangeRequest(revision, "PaymentVoided", Notify: true));
        }
        finally
        {
            OrderEvents.PaymentStatusChangedAsync -= onPayment;
        }

        Assert.Equal(new[] { "Pending->Paid", "Paid->Voided" }, raised);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ManagerCanCorrectAReleasedDraftInEitherOrderWithoutCapturing(bool paymentFirst)
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(migrated: false, legacyStatus: "Incomplete");
        var attemptId = Guid.NewGuid();
        using var db = fixture.Factory.GetDatabase();
        db.Insert(new CheckoutPaymentOperationData { OrderId = orderId, ActiveAttemptId = attemptId });
        db.Insert(new CheckoutPaymentAttemptData { OrderId = orderId, AttemptId = attemptId, State = CheckoutPaymentAttemptState.Released });

        var first = await fixture.States.ChangeAsync(orderId, new(0, paymentFirst ? "PaymentPaid" : "Open"));
        Assert.Equal(paymentFirst ? OrderStatus.Draft : OrderStatus.Open, first.OrderStatus);
        Assert.Equal(paymentFirst ? PaymentStatus.Paid : PaymentStatus.NotStarted, first.PaymentStatus);
        var result = await fixture.States.ChangeAsync(orderId, new(first.Revision, paymentFirst ? "Open" : "PaymentPaid"));

        Assert.Equal(OrderStatus.Open, result.OrderStatus);
        Assert.Equal(PaymentStatus.Paid, result.PaymentStatus);
        Assert.Equal(FulfillmentStatus.Unfulfilled, result.FulfillmentStatus);
        Assert.Equal("ReadyForDispatch", result.LegacyStatus);
        var saved = await db.OrderData.SingleAsync();
        Assert.Null(saved.PaidDate);
        Assert.Equal(100m, saved.TotalAmount);
        Assert.Equal("{}", saved.OrderInfo);
        Assert.Equal(CheckoutPaymentAttemptState.Released, (await db.GetTable<CheckoutPaymentAttemptData>().SingleAsync()).State);
        Assert.Equal(PaymentTransactionType.Manual, (await db.OrderPaymentTransactions.SingleAsync()).Type);
        Assert.Equal(2, await db.OrderActivityLog.CountAsync(x => x.Key == orderId && x.UserName == "anna"));
    }

    [Fact]
    public async Task ManagerCanCorrectEachStatusWithoutReopening()
    {
        using var fixture = new Fixture();
        var id = fixture.AddOpenOrder();
        var closed = await fixture.States.ChangeAsync(id, new(1, "Close"));
        Assert.Equal(OrderStatus.Closed, closed.OrderStatus);
        Assert.Equal(PaymentStatus.Pending, closed.PaymentStatus);
        Assert.Equal(FulfillmentStatus.Unfulfilled, closed.FulfillmentStatus);
        var packed = await fixture.States.ChangeAsync(id, new(closed.Revision, "Packed"));
        Assert.Equal(OrderStatus.Closed, packed.OrderStatus);
        var cancelled = await fixture.States.ChangeAsync(id, new(packed.Revision, "Cancel"));
        var revision = cancelled.Revision;
        foreach (var value in Enum.GetValues<PaymentStatus>())
        {
            var changed = await fixture.States.ChangeAsync(id, new(revision, $"Payment{value}"));
            Assert.Equal(OrderStatus.Cancelled, changed.OrderStatus);
            Assert.Equal(value, changed.PaymentStatus);
            Assert.Equal(FulfillmentStatus.Packed, changed.FulfillmentStatus);
            revision = changed.Revision;
        }
        var draft = await fixture.States.ChangeAsync(id, new(revision, "Draft"));
        Assert.Equal(OrderStatus.Draft, draft.OrderStatus);
        Assert.Equal("WaitingForPayment", draft.LegacyStatus);
        Assert.Equal(PaymentStatus.NotStarted, draft.PaymentStatus);
        Assert.Equal(FulfillmentStatus.Packed, draft.FulfillmentStatus);
        var picked = await fixture.States.ChangeAsync(id, new(draft.Revision, "Picked"));
        Assert.Equal(OrderStatus.Draft, picked.OrderStatus);
        var view = await fixture.Payments.GetForOrderAsync(id);
        Assert.Empty(view.Attempts);
        Assert.Equal(Enum.GetValues<PaymentStatus>().Length, view.ManualChanges.Count);
        await Assert.ThrowsAsync<EkomHttpException>(() => fixture.States.ChangeAsync(id, new(picked.Revision, "Payment999")));
        await Assert.ThrowsAsync<EkomHttpException>(() => fixture.States.ChangeAsSystemAsync(id, new("PaymentPaid", "Job")));
    }

    [Theory]
    [InlineData("PaymentPaid")]
    [InlineData("Packed")]
    [InlineData("Close")]
    public async Task ManualChangesRefuseActiveCheckoutPreparation(string action)
    {
        using var fixture = new Fixture();
        var id = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        using var db = fixture.Factory.GetDatabase();
        db.Insert(new CheckoutPreparationData { OrderId = id, Owner = "busy" });
        var error = await Assert.ThrowsAnyAsync<EkomHttpException>(() => fixture.States.ChangeAsync(id, new(1, action)));
        Assert.Equal(System.Net.HttpStatusCode.Conflict, error.StatusCode);
        Assert.Equal(1, (await db.OrderData.SingleAsync()).StatusRevision);
        Assert.Empty(await db.OrderPaymentTransactions.ToListAsync());
    }

    [Fact]
    public async Task ManagerPaymentChangeIsStoredAsManualRowAndSurvivesLateFailure()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder();
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));

        var changed = await fixture.States.ChangeAsync(orderId, new OrderStateChangeRequest(1, "PaymentPaid"));
        var late = await fixture.Payments.RecordAsync(new PaymentTransaction { PaymentId = payment.PaymentId, Type = PaymentTransactionType.Failed });

        Assert.Equal(PaymentStatus.Paid, changed.PaymentStatus);
        Assert.Equal(PaymentStatus.Paid, late.PaymentStatus);
        var view = await fixture.Payments.GetForOrderAsync(orderId);
        var manual = Assert.Single(view.ManualChanges);
        Assert.Equal("Paid", manual.ManualStatus);
        Assert.Equal("anna", manual.Actor);
    }

    [Fact]
    public async Task ManagerPaymentChangeIsSignedWithTheBackofficeUserWhenTheRequestIdentityHasNoName()
    {
        using var fixture = new Fixture(securityUserName: "gardar");
        var orderId = fixture.AddOpenOrder();

        await fixture.States.ChangeAsync(orderId, new OrderStateChangeRequest(1, "PaymentPaid"));

        var view = await fixture.Payments.GetForOrderAsync(orderId);
        Assert.Equal("gardar", Assert.Single(view.ManualChanges).Actor);
        using var db = fixture.Factory.GetDatabase();
        Assert.Equal("gardar", (await db.OrderActivityLog.SingleAsync(x => x.Key == orderId)).UserName);
    }

    [Fact]
    public async Task OrderNotYetOnIndependentStatusesKeepsItsStoredStatus()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(migrated: false);
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));

        var result = await fixture.Payments.RecordAsync(new PaymentTransaction { PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured });

        Assert.True(result.Recorded);
        using var db = fixture.Factory.GetDatabase();
        var order = await db.OrderData.SingleAsync(x => x.UniqueId == orderId);
        Assert.Equal(0, order.StatusMappingVersion);
        Assert.Equal("Pending", order.OrderStatusCol);
        Assert.Null(order.PaymentStateCol);
    }

    [Fact]
    public async Task CaptureCompletesCheckoutOfAnOrderWaitingForPaymentOnce()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        var attemptId = Guid.NewGuid();
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { AttemptId = attemptId });
        var capture = new PaymentTransaction { PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured, TransactionId = "TX-9" };

        var first = await fixture.Payments.RecordAsync(capture);
        var repeated = await fixture.Payments.RecordAsync(capture);

        Assert.True(first.CheckoutCompleted);
        Assert.False(repeated.CheckoutCompleted);
        Assert.Equal((orderId, (Guid?)attemptId), Assert.Single(fixture.Completion.Calls));
    }

    [Fact]
    public async Task AuthorizationCompletesCheckoutButTheOrderIsOnlyPaidOnceCaptured()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));

        var authorized = await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = payment.PaymentId, Type = PaymentTransactionType.Authorized, TransactionId = "AUTH-1",
        });

        Assert.True(authorized.CheckoutCompleted);
        // Completion moves the order on as if it were paid; the payment itself is only authorized.
        Assert.Equal(PaymentStatus.Authorized, authorized.PaymentStatus);
        using (var db = fixture.Factory.GetDatabase())
        {
            var order = await db.OrderData.SingleAsync(x => x.UniqueId == orderId);
            Assert.Equal(PaymentStatus.Authorized, order.Status.PaymentStatus);
            Assert.Equal(OrderStatus.Open, order.Status.OrderStatus);
            Assert.Equal("ReadyForDispatch", order.OrderStatusCol);
        }

        var captured = await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured, TransactionId = "CAP-1",
        });

        Assert.False(captured.CheckoutCompleted);
        Assert.Equal(PaymentStatus.Paid, captured.PaymentStatus);
        Assert.Single(fixture.Completion.Calls);
        var view = await fixture.Payments.GetForOrderAsync(orderId);
        Assert.NotNull(view.Current!.AuthorizedUtc);
        Assert.NotNull(view.Current.CapturedUtc);
    }

    [Theory]
    [InlineData(PaymentTransactionType.Captured, false)]
    [InlineData(PaymentTransactionType.Authorized, false)]
    [InlineData(PaymentTransactionType.Captured, true)]
    public async Task DisconnectAfterRecordingDoesNotInterruptCheckout(PaymentTransactionType type, bool retry)
    {
        using var fixture = new Fixture();
        using var request = new CancellationTokenSource();
        using var trace = new Activity("Payment callback");
        trace.Start();
        var orderId = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        var attemptId = Guid.NewGuid();
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { AttemptId = attemptId });
        var transaction = new PaymentTransaction { PaymentId = payment.PaymentId, Type = type };
        await fixture.PrepareAttemptAsync(orderId, attemptId);
        if (retry)
        {
            await fixture.Payments.RecordAsync(transaction with { SkipCheckoutCompletion = true });
            fixture.Completion.OnCompleting = request.Cancel;
        }

        Task Disconnect(object sender, PaymentRecordedEventArgs args, CancellationToken ct)
        {
            if (args.Payment.PaymentId == payment.PaymentId)
            {
                request.Cancel();
                ct.ThrowIfCancellationRequested();
            }
            return Task.CompletedTask;
        }

        OrderEvents.PaymentRecordedAsync += Disconnect;
        PaymentRecordResult result;
        try
        {
            result = await fixture.Payments.RecordAsync(transaction, request.Token);
        }
        finally
        {
            OrderEvents.PaymentRecordedAsync -= Disconnect;
        }

        Assert.True(request.IsCancellationRequested);
        Assert.Equal(!retry, result.Recorded);
        Assert.True(result.CheckoutCompleted);
        Assert.Equal(type == PaymentTransactionType.Captured ? PaymentStatus.Paid : PaymentStatus.Authorized, result.PaymentStatus);
        Assert.False((await fixture.Payments.RecordAsync(transaction)).CheckoutCompleted);
        Assert.Single(fixture.Completion.Calls);
        await AssertCompletedAfterDisconnectAsync(fixture, type, payment.PaymentId, attemptId, trace.TraceId);
    }

    private static async Task AssertCompletedAfterDisconnectAsync(Fixture fixture, PaymentTransactionType type,
        Guid paymentId, Guid attemptId, ActivityTraceId traceId)
    {
        using var db = fixture.Factory.GetDatabase();
        Assert.Equal(OrderStatus.Open, (await db.OrderData.SingleAsync()).Status.OrderStatus);
        Assert.Equal(CheckoutPaymentAttemptState.Completed, (await db.GetTable<CheckoutPaymentAttemptData>().SingleAsync()).State);
        Assert.Null((await db.GetTable<CheckoutPaymentOperationData>().SingleAsync()).Owner);
        Assert.Equal(1, await db.OrderPaymentTransactions.CountAsync(x => x.TypeCol == type.ToString()));
        var logs = await db.OrderActivityLog.ToListAsync();
        Assert.Equal(2, logs.Count);
        Assert.Single(logs, x => x.Log.Contains("request was cancelled", StringComparison.Ordinal));
        Assert.All(logs, entry =>
        {
            Assert.Equal(OrderActivityLogType.Success, entry.LogType);
            Assert.Contains(paymentId.ToString(), entry.Log, StringComparison.Ordinal);
            Assert.Contains(attemptId.ToString(), entry.Log, StringComparison.Ordinal);
            Assert.Contains(traceId.ToString(), entry.Log, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task CancellationBeforeRecordingDoesNotStoreACapture()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));
        var capture = new PaymentTransaction { PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Payments.RecordAsync(capture, new CancellationToken(true)));

        using var db = fixture.Factory.GetDatabase();
        Assert.Empty(fixture.Completion.Calls);
        Assert.False(await db.OrderPaymentTransactions.AnyAsync(x => x.TypeCol == "Captured"));
        Assert.Empty(await db.OrderActivityLog.ToListAsync());
    }

    [Fact]
    public async Task BlockedRetryRecordsReviewReasonWithoutLeakingExceptionDetails()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { AttemptId = Guid.NewGuid() });
        var capture = new PaymentTransaction { PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured };
        await fixture.Payments.RecordAsync(capture with { SkipCheckoutCompletion = true });
        var conflict = new CheckoutConflictException(CheckoutConflictReason.PaymentReview, "sensitive provider data");
        fixture.Completion.OnCompleting = () => throw conflict;

        Assert.Same(conflict, await Assert.ThrowsAsync<CheckoutConflictException>(() => fixture.Payments.RecordAsync(capture)));

        using var db = fixture.Factory.GetDatabase();
        var alert = Assert.Single(await db.OrderActivityLog.ToListAsync(), x => x.LogType == OrderActivityLogType.Alert);
        Assert.Contains("retry", alert.Log, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("review", alert.Log, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(payment.PaymentId.ToString(), alert.Log, StringComparison.Ordinal);
        Assert.DoesNotContain("sensitive", alert.Log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RepeatedCaptureCompletesCheckoutWhenTheFirstDeliveryDidNot()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));
        var capture = new PaymentTransaction { PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured };
        fixture.Completion.Fail = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Payments.RecordAsync(capture));
        fixture.Completion.Fail = false;
        var repeated = await fixture.Payments.RecordAsync(capture);

        Assert.False(repeated.Recorded);
        Assert.True(repeated.CheckoutCompleted);
        using var db = fixture.Factory.GetDatabase();
        Assert.Equal(1, await db.OrderPaymentTransactions.CountAsync(x => x.TypeCol == "Captured"));
        var logs = await db.OrderActivityLog.ToListAsync();
        Assert.Contains(logs, x => x.LogType == OrderActivityLogType.Alert && x.Log.Contains("InvalidOperationException", StringComparison.Ordinal));
        Assert.Contains(logs, x => x.LogType == OrderActivityLogType.Success && x.Log.Contains("completed on retry", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OpeningPaidDraftPreservesCaptureAndAllowsFulfillmentWithoutReplayingCheckout(bool pending)
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        var attemptId = Guid.NewGuid();
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { AttemptId = attemptId });
        var capture = new PaymentTransaction { PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured };
        using var db = fixture.Factory.GetDatabase();
        await fixture.Payments.RecordAsync(capture with { SkipCheckoutCompletion = true });
        if (pending) await fixture.FailCompletionAsync(orderId, attemptId);
        var draft = await db.OrderData.SingleAsync();
        var transactions = await db.OrderPaymentTransactions.CountAsync();
        Assert.Equal(OrderStatus.Draft, draft.Status.OrderStatus);
        Assert.Equal(PaymentStatus.Paid, draft.Status.PaymentStatus);

        await Assert.ThrowsAsync<EkomHttpException>(() => fixture.States.ChangeAsync(orderId, new(0, "Open")));
        var opened = await fixture.States.ChangeAsync(orderId, new(draft.StatusRevision, "Open"));
        Assert.Equal(OrderStatus.Open, opened.OrderStatus);
        Assert.Equal(PaymentStatus.Paid, opened.PaymentStatus);
        Assert.Equal(FulfillmentStatus.Unfulfilled, opened.FulfillmentStatus);
        Assert.Equal("ReadyForDispatch", opened.LegacyStatus);
        Assert.Equal(draft.StatusRevision + 1, opened.Revision);
        var saved = await db.OrderData.SingleAsync();
        Assert.Equal(draft.PaidDate, saved.PaidDate);
        Assert.Equal(draft.TotalAmount, saved.TotalAmount);
        Assert.Equal(draft.OrderInfo, saved.OrderInfo);
        await AssertManualAcceptanceAsync(db, pending ? attemptId : null);

        var repeated = await fixture.Payments.RecordAsync(capture);
        Assert.False(repeated.Recorded);
        Assert.False(repeated.CheckoutCompleted);
        Assert.Equal(transactions, await db.OrderPaymentTransactions.CountAsync());
        await Assert.ThrowsAsync<EkomHttpException>(() => fixture.States.ChangeAsync(orderId, new(opened.Revision, "Open")));
        var picking = await fixture.States.ChangeAsync(orderId, new(opened.Revision, "Picking"));
        Assert.Equal(FulfillmentStatus.Picking, picking.FulfillmentStatus);
    }

    private static async Task AssertManualAcceptanceAsync(DbContext db, Guid? attemptId)
    {
        var log = Assert.Single(await db.OrderActivityLog.ToListAsync(), x => x.Log.StartsWith("Open: ", StringComparison.Ordinal));
        Assert.Equal("anna", log.UserName);
        var attempt = await db.GetTable<CheckoutPaymentAttemptData>().SingleOrDefaultAsync();
        if (!attemptId.HasValue)
        {
            Assert.Null(attempt);
            return;
        }

        Assert.NotNull(attempt);
        Assert.Equal(attemptId.Value, attempt.AttemptId);
        Assert.Equal(CheckoutPaymentAttemptState.Completed, attempt.State);
        Assert.NotNull(attempt.ClosedUtc);
        Assert.Contains(attempt.AttemptId.ToString(), log.Log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ManagerExplainsWhyALockedPaidDraftCannotBeOpenedOrResetForPayment()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        var attemptId = Guid.NewGuid();
        await fixture.PrepareAttemptAsync(orderId, attemptId);
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { AttemptId = attemptId });
        await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured, SkipCheckoutCompletion = true,
        });
        using var db = fixture.Factory.GetDatabase();
        await db.GetTable<CheckoutPaymentOperationData>().Where(x => x.OrderId == orderId).Set(x => x.Owner, "busy").UpdateAsync();
        Assert.Null((await db.OrderData.SingleAsync()).PaidDate);

        var locked = await CheckoutPaymentAttemptService.ReadManagerLockStatusAsync(db, orderId, CancellationToken.None);
        Assert.True(locked.PaymentOperationLocked);
        Assert.False(locked.CanRelease);
        Assert.Null(locked.ReleaseToken);
        Assert.Contains("Open order", locked.ReleaseUnavailableReason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Owner")]
    [InlineData("Preparation")]
    [InlineData("Reconciliation")]
    [InlineData("GiftcardRecovery")]
    [InlineData("OtherCapture")]
    [InlineData("Submitted")]
    [InlineData("ReconciliationRequired")]
    public async Task OpeningPaidDraftRefusesActiveOrUnverifiedAttempts(string blocker)
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        var attemptId = Guid.NewGuid();
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with
        {
            AttemptId = blocker == "OtherCapture" ? Guid.NewGuid() : attemptId,
        });
        await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = payment.PaymentId,
            Type = PaymentTransactionType.Captured,
            SkipCheckoutCompletion = true,
        });
        using var db = fixture.Factory.GetDatabase();
        db.Insert(new CheckoutPaymentOperationData
        {
            OrderId = orderId,
            ActiveAttemptId = attemptId,
            Owner = blocker == "Owner" ? "busy" : null,
            ReconciliationRequired = blocker == "Reconciliation",
        });
        if (blocker == "Preparation")
            db.Insert(new CheckoutPreparationData { OrderId = orderId, Owner = "busy" });
        if (blocker == "GiftcardRecovery")
            db.Insert(new GiftcardReservationRecoveryData
            {
                AttemptId = attemptId,
                OrderId = orderId,
                State = GiftcardReservationRecoveryState.Unresolved,
            });
        var state = Enum.TryParse<CheckoutPaymentAttemptState>(blocker, out var parsed)
            ? parsed : CheckoutPaymentAttemptState.CompletionPending;
        db.Insert(new CheckoutPaymentAttemptData { OrderId = orderId, AttemptId = attemptId, State = state });
        var revision = (await db.OrderData.SingleAsync()).StatusRevision;

        var error = await Assert.ThrowsAnyAsync<EkomHttpException>(() => fixture.States.ChangeAsync(orderId, new(revision, "Open")));
        Assert.Equal(System.Net.HttpStatusCode.Conflict, error.StatusCode);
        Assert.Equal(OrderStatus.Draft, (await db.OrderData.SingleAsync()).Status.OrderStatus);
        Assert.Equal(state, (await db.GetTable<CheckoutPaymentAttemptData>().SingleAsync()).State);
    }

    [Fact]
    public async Task FailedPaymentAndOfflineCaptureDoNotCompleteCheckout()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));

        await fixture.Payments.RecordAsync(new PaymentTransaction { PaymentId = payment.PaymentId, Type = PaymentTransactionType.Failed });
        await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured, SkipCheckoutCompletion = true,
        });

        Assert.Empty(fixture.Completion.Calls);
    }

    [Fact]
    public async Task PaymentIsFoundByTheProvidersOwnReferenceForThatProviderOnly()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder();
        var older = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { ProviderType = "siminnPay", ProviderReference = "key-1" });
        var newer = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { ProviderType = "siminnPay", ProviderReference = "key-1" });
        var unstamped = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { ProviderReference = "key-2" });

        Assert.Equal(newer.PaymentId, (await fixture.Payments.GetByProviderReferenceAsync("siminnPay", "key-1"))!.PaymentId);
        Assert.Null(await fixture.Payments.GetByProviderReferenceAsync("borgun", "key-1"));
        Assert.Equal(unstamped.PaymentId, (await fixture.Payments.GetByProviderReferenceAsync("siminnPay", "key-2"))!.PaymentId);
        Assert.Null(await fixture.Payments.GetByProviderReferenceAsync("siminnPay", ""));
        Assert.NotEqual(older.PaymentId, newer.PaymentId);
    }

    [Fact]
    public async Task OpenPaymentsAreThoseOfTheProviderWithNothingRecordedSinceTheRequest()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder();
        var teya = fixture.NewPayment(orderId) with { ProviderType = "teyaConsumerloans" };
        var open = await fixture.Payments.CreateAsync(teya);
        var noted = await fixture.Payments.CreateAsync(teya);
        var failed = await fixture.Payments.CreateAsync(teya);
        var otherProvider = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { ProviderType = "borgun" });
        await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = noted.PaymentId, Type = PaymentTransactionType.Note, Message = "Monitoring ended; check with the provider",
        });
        await fixture.Payments.RecordAsync(new PaymentTransaction { PaymentId = failed.PaymentId, Type = PaymentTransactionType.Failed });

        var result = await fixture.Payments.GetOpenPaymentsAsync("teyaConsumerloans", DateTime.UtcNow.AddHours(-1));

        Assert.Equal(open.PaymentId, Assert.Single(result).PaymentId);
        Assert.Empty(await fixture.Payments.GetOpenPaymentsAsync("teyaConsumerloans", DateTime.UtcNow.AddHours(1)));
        Assert.NotEqual(otherProvider.PaymentId, open.PaymentId);
        // The note is part of the payment's history and of the order's activity log, but not an outcome.
        var view = await fixture.Payments.GetForOrderAsync(orderId);
        Assert.Equal("Pending", view.Attempts.Single(x => x.PaymentId == noted.PaymentId).Status);
        Assert.Contains(view.Attempts.Single(x => x.PaymentId == noted.PaymentId).Events, x => x.Type == "Note");
    }

    [Fact]
    public async Task ThePaymentAnOrderWasPaidWithIsAvailableToCompletionHandlersWithItsProviderData()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder();
        var declined = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { ProviderType = "borgun" });
        await fixture.Payments.RecordAsync(new PaymentTransaction { PaymentId = declined.PaymentId, Type = PaymentTransactionType.Failed });
        var paid = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId) with { ProviderType = "valitor", ProviderName = "Card payment" });
        await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = paid.PaymentId,
            Type = PaymentTransactionType.Captured,
            TransactionId = "778899",
            AuthorizationCode = "654321",
            CardBrand = "VISA",
            MaskedCardNumber = "************1111",
            PaymentMethod = "Card",
            Details = [new PaymentDetail("contractNumber", "Contract number", "12345", true)],
            RawData = "{\"ContractType\":\"Debit\",\"TransactionNumber\":778899}",
        });

        var payment = await CheckoutService.LoadPaymentAsync(fixture.Payments, orderId, NullLogger.Instance);

        Assert.NotNull(payment);
        Assert.Equal(paid.PaymentId, payment.PaymentId);
        Assert.Equal("Card payment", payment.Provider);
        Assert.Equal("valitor", payment.ProviderType);
        Assert.Equal("Paid", payment.Status);
        Assert.Equal("778899", payment.TransactionId);
        Assert.Equal("654321", payment.AuthorizationCode);
        Assert.Equal("VISA", payment.CardBrand);
        Assert.Equal("************1111", payment.MaskedCardNumber);
        Assert.Equal("Card", payment.PaymentMethod);
        Assert.Equal(100m, payment.Amount);
        Assert.Equal("ISK", payment.Currency);
        Assert.NotNull(payment.CapturedUtc);
        Assert.Equal("12345", payment.GetDetail("contractnumber"));
        Assert.Null(payment.GetDetail("missing"));
        Assert.Equal("Debit", payment.GetData<ValitorFields>()!.ContractType);
        // The provider's response is for code, not for the manager's order drawer.
        Assert.DoesNotContain("ContractType", System.Text.Json.JsonSerializer.Serialize(payment), StringComparison.Ordinal);
        Assert.DoesNotContain("ContractType", Newtonsoft.Json.JsonConvert.SerializeObject(payment), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnOrderWithoutARecordedPaymentOrAnUnreadablePaymentDoesNotStopCompletion()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder();
        var failing = new Mock<IOrderPayments>();
        failing.Setup(x => x.GetForOrderAsync(orderId, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Database unavailable"));

        Assert.Null(await CheckoutService.LoadPaymentAsync(fixture.Payments, orderId, NullLogger.Instance));
        Assert.Null(await CheckoutService.LoadPaymentAsync(failing.Object, orderId, NullLogger.Instance));
        Assert.Null(await CheckoutService.LoadPaymentAsync(null, orderId, NullLogger.Instance));
    }

    private sealed class ValitorFields
    {
        public string? ContractType { get; set; }
    }

    [Fact]
    public async Task OrderExportCarriesThePaymentOfEachOrderAfterTheExistingColumns()
    {
        using var fixture = new Fixture();
        var paidOrder = fixture.AddOpenOrder();
        var unpaidOrder = fixture.AddOpenOrder();
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(paidOrder) with { ProviderType = "valitor", ProviderName = "Card, payment" });
        await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured, TransactionId = "778899",
            AuthorizationCode = "654321", CardBrand = "VISA", MaskedCardNumber = "************1111", PaymentMethod = "Card",
        });
        List<OrderData> orders;
        using (var db = fixture.Factory.GetDatabase())
        {
            orders = await db.OrderData.OrderBy(x => x.ReferenceId).ToListAsync();
        }
        // These test orders have no stored order lines.
        orders.ForEach(x => x.OrderInfo = string.Empty);

        var payments = await fixture.Payments.GetCurrentPaymentsAsync(orders.Select(x => x.UniqueId).ToList());
        var lines = Ekom.Controllers.EkomManagerController.CreateOrderCsv(orders, includeOrderLines: false, payments)
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var withLines = Ekom.Controllers.EkomManagerController.CreateOrderCsv(orders, includeOrderLines: true, payments)
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Single(payments);
        // The streamed export is byte for byte the same file, with its byte order mark.
        foreach (bool includeLines in new[] { false, true })
        {
            using var stream = new MemoryStream();
            int batches = 0;
            await Ekom.Controllers.EkomManagerController.WriteOrderCsvAsync(stream, orders, includeLines, batch => { batches++; return Task.FromResult(payments); });
            Assert.Equal(1, batches);
            Assert.Equal(
                System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(Ekom.Controllers.EkomManagerController.CreateOrderCsv(orders, includeLines, payments))),
                stream.ToArray());
        }
        using (var empty = new MemoryStream())
        {
            await Ekom.Controllers.EkomManagerController.WriteOrderCsvAsync(empty, Array.Empty<OrderData>(), false, batch => Task.FromResult(payments));
            Assert.Equal(
                System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(Ekom.Controllers.EkomManagerController.CreateOrderCsv(Array.Empty<OrderData>(), false))),
                empty.ToArray());
        }
        // Existing columns keep their positions; the payment columns follow them.
        Assert.StartsWith("uniqueId,referenceId,orderInfo,orderNumber,", lines[0], StringComparison.Ordinal);
        Assert.EndsWith(",paidDate,paymentStatus,paymentProvider,paymentProviderType,paymentTransactionId,paymentAuthorizationCode,paymentCardType,paymentCardNumber,paymentMethod,paymentCapturedDate", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("rowType,uniqueId,", withLines[0], StringComparison.Ordinal);
        Assert.Contains(",lineTotal,paymentStatus,", withLines[0], StringComparison.Ordinal);

        var paid = lines.Single(x => x.StartsWith(paidOrder.ToString(), StringComparison.Ordinal));
        Assert.Contains(",Paid,\"Card, payment\",valitor,778899,654321,VISA,************1111,Card,20", paid, StringComparison.Ordinal);
        var unpaid = lines.Single(x => x.StartsWith(unpaidOrder.ToString(), StringComparison.Ordinal));
        Assert.EndsWith(",Pending,,,,,,,,", unpaid, StringComparison.Ordinal);
        // Without payments the export is unchanged apart from the empty columns.
        Assert.EndsWith(",,,,,,,,", Ekom.Controllers.EkomManagerController.CreateOrderCsv(orders, false)
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task ManagerSearchFindsAnOrderByPaymentIdOrTransactionId()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder();
        var otherOrder = fixture.AddOpenOrder();
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));
        await fixture.Payments.RecordAsync(new PaymentTransaction
        {
            PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured, TransactionId = "TX-7741-0926",
        });
        var stores = new Mock<IStoreService>();
        stores.Setup(x => x.GetStoreByAlias("main")).Returns(Mock.Of<IStore>(x => x.Currency == new CurrencyModel { CurrencyValue = "en-US" }));
        var repository = new ManagerRepository(NullLogger<ManagerRepository>.Instance, fixture.Configuration, fixture.Factory, stores.Object);

        async Task<Guid[]> SearchAsync(string query)
            => (await repository.SearchOrdersAsync(DateTime.Today, DateTime.Today, query, "main", "AllOrders",
                "", "", "", "", "", "", "", "", "1", "20")).Orders.Select(x => x.UniqueId).ToArray();

        Assert.Equal(new[] { orderId }, await SearchAsync(payment.PaymentId.ToString()));
        Assert.Equal(new[] { orderId }, await SearchAsync("TX-7741-0926"));
        Assert.Equal(new[] { orderId }, await SearchAsync(" TX-7741-0926 "));
        // The order's own id still works, and a transaction ID is matched whole, not as a fragment.
        Assert.Equal(new[] { otherOrder }, await SearchAsync(otherOrder.ToString()));
        Assert.Empty(await SearchAsync("TX-7741"));
        Assert.Empty(await SearchAsync(Guid.NewGuid().ToString()));
        Assert.Equal(2, (await SearchAsync("")).Length);
    }

    [Theory]
    [InlineData(80, true)]
    [InlineData(120, true)]
    [InlineData(100, false)]
    // Gateways round to whole currency units.
    [InlineData(100.4, false)]
    public async Task CaptureThatDoesNotMatchTheOrderTotalRaisesOneOrderReview(decimal captured, bool expectReview)
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder();
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));
        var capture = new PaymentTransaction { PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured, Amount = captured, TransactionId = "TX-1" };

        await fixture.Payments.RecordAsync(capture);
        await fixture.Payments.RecordAsync(capture);

        using var db = fixture.Factory.GetDatabase();
        var reviews = await db.OrderReviews.Where(x => x.OrderId == orderId).ToListAsync();
        if (!expectReview)
        {
            Assert.Empty(reviews);
            return;
        }
        var review = Assert.Single(reviews);
        Assert.Equal("payment", review.Source);
        Assert.Equal("amount-mismatch", review.Code);
        Assert.Null(review.ResolvedUtc);
        Assert.Contains("order total is 100", review.Message, StringComparison.Ordinal);
        Assert.Contains(payment.PaymentId.ToString(), review.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PaymentForAChangedCheckoutIsFlaggedAndListedUnderNeedsReviewAlthoughTheOrderIsStillADraft()
    {
        using var fixture = new Fixture();
        var orderId = fixture.AddOpenOrder(legacyStatus: "WaitingForPayment");
        fixture.AddOpenOrder();
        var payment = await fixture.Payments.CreateAsync(fixture.NewPayment(orderId));
        // The checkout attempt was released before the payment arrived.
        fixture.Completion.NeedsReconciliation = true;

        var result = await fixture.Payments.RecordAsync(new PaymentTransaction { PaymentId = payment.PaymentId, Type = PaymentTransactionType.Captured });

        Assert.False(result.CheckoutCompleted);
        using var db = fixture.Factory.GetDatabase();
        var review = await db.OrderReviews.SingleAsync(x => x.OrderId == orderId);
        Assert.Equal("paid-checkout-changed", review.Code);
        // The draft shows what was paid, and still waits for its checkout so a later payment can complete it.
        var order = await db.OrderData.SingleAsync(x => x.UniqueId == orderId);
        Assert.Equal(nameof(PaymentStatus.Paid), order.PaymentStateCol);
        Assert.Equal(nameof(OrderStatus.Draft), order.OrderStateCol);
        Assert.Equal("WaitingForPayment", order.OrderStatusCol);
        Assert.Contains("was not completed", review.Message, StringComparison.Ordinal);

        var stores = new Mock<IStoreService>();
        stores.Setup(x => x.GetStoreByAlias("main")).Returns(Mock.Of<IStore>(x => x.Currency == new CurrencyModel { CurrencyValue = "en-US" }));
        var repository = new ManagerRepository(NullLogger<ManagerRepository>.Instance, fixture.Configuration, fixture.Factory, stores.Object);
        var needsReview = await repository.SearchOrdersAsync(DateTime.Today, DateTime.Today, "", "main", "NeedsReview",
            "", "", "", "", "", "", "", "", "1", "20");
        var all = await repository.SearchOrdersAsync(DateTime.Today, DateTime.Today, "", "main", "AllOrders",
            "", "", "", "", "", "", "", "", "1", "20");
        // The draft is hidden from the normal list but must be seen where staff look for problems.
        Assert.Equal(orderId, Assert.Single(needsReview.Orders).UniqueId);
        Assert.DoesNotContain(all.Orders, x => x.UniqueId == orderId);
    }

    [Fact]
    public async Task RecordingForUnknownPaymentFails()
    {
        using var fixture = new Fixture();
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Payments.RecordAsync(
            new PaymentTransaction { PaymentId = Guid.NewGuid(), Type = PaymentTransactionType.Captured }));
    }

    private static List<OrderPaymentTransaction> Rows(string history)
    {
        var rows = new List<OrderPaymentTransaction>();
        var start = new DateTime(2026, 11, 12, 14, 0, 0, DateTimeKind.Utc);
        foreach (var part in history.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var row = new OrderPaymentTransaction { Id = rows.Count + 1, OccurredUtc = start.AddMinutes(rows.Count), Amount = 100m };
            if (part.StartsWith("Manual=", StringComparison.Ordinal))
            {
                row.Type = PaymentTransactionType.Manual;
                row.ManualStatusCol = part[7..];
                row.Amount = 0;
            }
            else
            {
                var pieces = part.Split(':', '=');
                row.PaymentId = pieces[0] == "A" ? PaymentA : PaymentB;
                row.Type = Enum.Parse<PaymentTransactionType>(pieces[1]);
                if (pieces.Length > 2) row.Amount = decimal.Parse(pieces[2], System.Globalization.CultureInfo.InvariantCulture);
            }
            rows.Add(row);
        }
        return rows;
    }

    private sealed class Fixture : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly MemoryCache _cache = new(new MemoryCacheOptions());
        public DatabaseFactory Factory { get; }
        public IOrderPayments Payments { get; }
        public OrderStateService States { get; }
        private readonly CheckoutPaymentAttemptService _attempts;
        public Configuration Configuration { get; }
        public FakeCompletion Completion { get; } = new();

        public Fixture(string? securityUserName = null)
        {
            var connectionString = $"Data Source=order-payments-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Pooling=False";
            _connection = new SqliteConnection(connectionString);
            _connection.Open();
            var root = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:umbracoDbDSN"] = connectionString,
                ["ConnectionStrings:umbracoDbDSN_ProviderName"] = "Microsoft.Data.Sqlite",
            }).Build();
            Factory = new DatabaseFactory(root, Mock.Of<IHostEnvironment>(x => x.ContentRootPath == AppContext.BaseDirectory));
            var schema = new DatabaseService(Factory, NullLogger<DatabaseService>.Instance, new StockReservationReadiness());
            schema.CreateTables();
            // Creating the payment tables is repeatable.
            schema.EnsureOrderPaymentTables();
            var configuration = new Configuration(root);
            Configuration = configuration;
            var handlers = Array.Empty<IOrderStatusPersistenceHandler>();
            Completion.Factory = Factory;
            var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection()
                .AddSingleton<ICheckoutCompletion>(Completion)
                .AddSingleton<IOrderReviewService>(new OrderReviewService(Factory)).BuildServiceProvider();
            Payments = new OrderPaymentService(Factory, configuration, _cache, handlers, NullLogger<OrderPaymentService>.Instance, services);

            var access = new Mock<IManagerAccessService>();
            access.Setup(x => x.CanAccessManager()).Returns(true);
            access.Setup(x => x.CanAccessStore(It.IsAny<string>())).Returns(true);
            _attempts = new CheckoutPaymentAttemptService(Factory, Mock.Of<IStockReservationService>(),
                new ActivityLogRepository(NullLogger<ActivityLogRepository>.Instance, Factory), NullLogger<CheckoutPaymentAttemptService>.Instance, _cache);
            // Token-authenticated backoffices (Umbraco 17+) give the request identity no name.
            var http = new HttpContextAccessor
            {
                HttpContext = new DefaultHttpContext
                {
                    User = securityUserName != null
                        ? new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity())
                        : new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
                            [new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "anna")], "test")),
                },
            };
            var security = securityUserName == null ? null : Mock.Of<ISecurityService>(x => x.GetAuthenticatedUserName() == securityUserName);
            States = new OrderStateService(Factory, configuration, access.Object, _cache, _attempts, http, handlers, security);
        }

        public async Task PrepareAttemptAsync(Guid orderId, Guid attemptId)
        {
            using var db = Factory.GetDatabase();
            var order = await db.OrderData.SingleAsync(x => x.UniqueId == orderId);
            db.Insert(new CheckoutPaymentOperationData { OrderId = orderId, ActiveAttemptId = attemptId });
            db.Insert(new CheckoutPaymentAttemptData
            {
                AttemptId = attemptId,
                OrderId = orderId,
                State = CheckoutPaymentAttemptState.Submitted,
                SubmittedOrderInfo = order.OrderInfo,
                SubmittedOrderData = System.Text.Json.JsonSerializer.Serialize(order),
            });
            Completion.Attempts = _attempts;
        }

        public async Task FailCompletionAsync(Guid orderId, Guid attemptId)
        {
            await PrepareAttemptAsync(orderId, attemptId);
            using var db = Factory.GetDatabase();
            await Assert.ThrowsAsync<InvalidOperationException>(() => _attempts.CompleteAsync(orderId, attemptId,
                () => throw new InvalidOperationException("Paid completion failed")));
            Assert.Equal(CheckoutPaymentAttemptState.CompletionPending, (await db.GetTable<CheckoutPaymentAttemptData>().SingleAsync()).State);
            Assert.Null((await db.GetTable<CheckoutPaymentOperationData>().SingleAsync()).Owner);
        }

        public Guid AddOpenOrder(bool migrated = true, string legacyStatus = "Pending", decimal totalAmount = 100m)
        {
            var id = Guid.NewGuid();
            using var db = Factory.GetDatabase();
            db.Insert(new OrderData
            {
                UniqueId = id,
                StoreAlias = "main",
                OrderNumber = "IS-1042",
                OrderStatusCol = legacyStatus,
                CreateDate = DateTime.Now,
                OrderInfo = "{}",
                TotalAmount = totalAmount,
                Currency = "is-IS",
                // An order still waiting for its payment is a draft; it opens when checkout completes.
                OrderStateCol = !migrated ? null : legacyStatus == "WaitingForPayment" ? nameof(OrderStatus.Draft) : nameof(OrderStatus.Open),
                PaymentStateCol = migrated ? nameof(PaymentStatus.Pending) : null,
                FulfillmentStateCol = migrated ? nameof(FulfillmentStatus.Unfulfilled) : null,
                StatusMappingVersion = migrated ? 1 : 0,
                StatusRevision = migrated ? 1 : 0,
            });
            return id;
        }

        public NewOrderPayment NewPayment(Guid orderId) => new()
        {
            OrderUniqueId = orderId,
            OrderNumber = "IS-1042",
            StoreAlias = "main",
            ProviderName = "Borgun",
            Amount = 100m,
            Currency = "ISK",
        };

        public void Dispose()
        {
            _cache.Dispose();
            _connection.Dispose();
        }
    }

    /// <summary>Stands in for the real checkout completion, which moves the order on from WaitingForPayment.</summary>
    private sealed class FakeCompletion : ICheckoutCompletion
    {
        public DatabaseFactory Factory { get; set; } = null!;
        public List<(Guid OrderId, Guid? AttemptId)> Calls { get; } = [];
        public bool Fail { get; set; }
        public Action? OnCompleting { get; set; }
        public CheckoutPaymentAttemptService? Attempts { get; set; }

        /// <summary>The payment's checkout attempt was released before the payment arrived.</summary>
        public bool NeedsReconciliation { get; set; }

        public async Task<bool> CompleteAsync(Guid orderId, Guid? attemptId, CancellationToken ct = default)
        {
            if (Fail) throw new InvalidOperationException("Checkout completion failed.");
            if (NeedsReconciliation) return false;
            if (Attempts != null)
                return await Attempts.CompleteAsync(orderId, attemptId, () => OpenAsync(orderId, attemptId, ct), ct);
            await OpenAsync(orderId, attemptId, ct);
            return true;
        }

        private async Task OpenAsync(Guid orderId, Guid? attemptId, CancellationToken ct)
        {
            OnCompleting?.Invoke();
            ct.ThrowIfCancellationRequested();
            Calls.Add((orderId, attemptId));
            await using var db = Factory.GetDatabase();
            // Like the real completion: the order opens and the legacy status marks it paid.
            await db.OrderData.Where(x => x.UniqueId == orderId)
                .Set(x => x.OrderStatusCol, "ReadyForDispatch")
                .Set(x => x.OrderStateCol, nameof(OrderStatus.Open))
                .Set(x => x.PaymentStateCol, nameof(PaymentStatus.Paid))
                .UpdateAsync(ct);
        }
    }
}
