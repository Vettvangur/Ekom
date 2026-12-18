using Ekom.Models;
using Ekom.Models.Orders;
using Ekom.Models.Payments;
using Ekom.Repositories;
using Ekom.Services;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Ekom.Tests.Tests;

public sealed class OrderTotalMigrationTests
{
    // Requires a dedicated empty test database. Tests in this class run sequentially.
    private sealed class SqlServerFactAttribute : FactAttribute
    {
        public SqlServerFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EKOM_TEST_SQLSERVER")))
                Skip = "Set EKOM_TEST_SQLSERVER to an empty SQL Server test database.";
        }
    }

    [SqlServerFact]
    public async Task SqlServerUpgradeOnlyQueuesWorkAndBatchesCommitProgressWithRepairs()
    {
        using var db = new DbContext(ProviderName.SqlServer, Environment.GetEnvironmentVariable("EKOM_TEST_SQLSERVER")!);
        using var transaction = db.BeginTransaction();
        db.CreateTable<OrderData>();
        db.CreateTable<OrderPaymentTransaction>();
        const string scale = "SELECT scale FROM sys.columns WHERE object_id = OBJECT_ID('EkomOrders') AND name = 'TotalAmount'";
        Assert.Equal(4, db.Execute<int>(scale));
        DatabaseService.UpgradeOrderTotals(db);
        Assert.Equal(0, db.Execute<int>("SELECT COUNT(*) FROM sys.tables WHERE name = 'EkomOrderTotalRepair'"));
        db.Execute("ALTER TABLE EkomOrders ALTER COLUMN TotalAmount decimal(18,0) NOT NULL");
        db.Execute("CREATE INDEX IX_EkomOrders_StoreAlias_CreateDate ON EkomOrders (StoreAlias, CreateDate) INCLUDE (TotalAmount)");

        const string snapshot = """{"ChargedAmount":{"Value":100.90}}""";
        var paid = AddOrder(snapshot, 100.90m, PaymentTransactionType.Failed);
        var shortPayment = AddOrder(snapshot, 100.89m);
        var manual = AddOrder(snapshot, 100.90m, PaymentTransactionType.Manual);
        var refunded = AddOrder(snapshot, 100.90m, PaymentTransactionType.Refunded);
        var invalid = AddOrder("invalid JSON", 100.90m);
        var inconsistent = AddOrder("""{"ChargedAmount":{"Value":99.90}}""", 100.90m);

        DatabaseService.UpgradeOrderTotals(db);
        DatabaseService.UpgradeOrderTotals(db);

        Assert.Equal(4, db.Execute<int>(scale));
        Assert.Equal(1, db.Execute<int>("SELECT COUNT(*) FROM sys.indexes WHERE object_id = OBJECT_ID('EkomOrders') AND name = 'IX_EkomOrders_StoreAlias_CreateDate'"));
        Assert.All(db.OrderData, x => Assert.Equal(101m, x.TotalAmount));
        var newOrder = AddOrder(snapshot, 100.90m);
        const string checkpoint = "SELECT LastReferenceId FROM EkomOrderTotalRepair";
        Assert.Equal(0, db.Execute<int>(checkpoint));

        // Simulate shutdown before committing the first batch. Neither change should survive.
        db.Execute("SAVE TRANSACTION BeforeBatch");
        var first = await OrderTotalRepairWorker.RepairBatchAsync(db, 2, CancellationToken.None);
        Assert.NotNull(first);
        Assert.Equal(2, first.Changed.Count);
        Assert.Equal(2, db.Execute<int>(checkpoint));
        Assert.Equal(101m, db.OrderData.Single(x => x.UniqueId == manual).TotalAmount);
        db.Execute("ROLLBACK TRANSACTION BeforeBatch");
        Assert.Equal(0, db.Execute<int>(checkpoint));
        Assert.All(db.OrderData, x => Assert.Equal(101m, x.TotalAmount));

        await OrderTotalRepairWorker.RepairBatchAsync(db, 2, CancellationToken.None);
        await OrderTotalRepairWorker.RepairBatchAsync(db, 2, CancellationToken.None);
        var skipped = await OrderTotalRepairWorker.RepairBatchAsync(db, 2, CancellationToken.None);
        Assert.NotNull(skipped);
        Assert.Empty(skipped.Changed);
        Assert.Equal(6, db.Execute<int>(checkpoint));
        Assert.Null(await OrderTotalRepairWorker.RepairBatchAsync(db, 2, CancellationToken.None));
        Assert.Equal(101m, db.OrderData.Single(x => x.UniqueId == newOrder).TotalAmount);
        var orders = db.OrderData.ToDictionary(x => x.UniqueId);
        Assert.Equal(100.90m, orders[paid].TotalAmount);
        Assert.Equal(PaymentStatus.Paid, orders[paid].Status.PaymentStatus);
        Assert.Equal(2, orders[paid].StatusRevision);
        Assert.Equal(100.90m, orders[shortPayment].TotalAmount);
        Assert.Equal(101m, orders[invalid].TotalAmount);
        Assert.Equal(101m, orders[inconsistent].TotalAmount);
        foreach (var id in new[] { shortPayment, manual, refunded, invalid, inconsistent })
            Assert.Equal(PaymentStatus.PartiallyPaid, orders[id].Status.PaymentStatus);

        Guid AddOrder(string json, decimal captured, PaymentTransactionType? other = null)
        {
            var id = Guid.NewGuid();
            db.Insert(new OrderData
            {
                UniqueId = id,
                OrderInfo = json,
                TotalAmount = 101m,
                Currency = "EUR",
                OrderStatusCol = "ReadyForDispatch",
                OrderStateCol = "Open",
                PaymentStateCol = "PartiallyPaid",
                FulfillmentStateCol = "Unfulfilled",
                StatusRevision = 1,
                StatusMappingVersion = 1,
            });
            if (other.HasValue) AddTransaction(other.Value, 1m);
            AddTransaction(PaymentTransactionType.Captured, captured);
            return id;

            void AddTransaction(PaymentTransactionType type, decimal amount) => db.Insert(new OrderPaymentTransaction
            {
                OrderUniqueId = id,
                Type = type,
                Amount = amount,
                Currency = "EUR",
                IdempotencyKey = Guid.NewGuid().ToString(),
                OccurredUtc = DateTime.UtcNow,
                ReceivedUtc = DateTime.UtcNow,
            });
        }
    }

    [Fact]
    public async Task StoppingBeforeApplicationStartedDoesNotOpenTheDatabase()
    {
        using var started = new CancellationTokenSource();
        var lifetime = new Mock<IHostApplicationLifetime>();
        lifetime.SetupGet(x => x.ApplicationStarted).Returns(started.Token);
        var logger = new Mock<ILogger<OrderTotalRepairWorker>>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        using var worker = new OrderTotalRepairWorker(Factory("invalid connection string"), lifetime.Object, cache, logger.Object);
        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);
        logger.VerifyNoOtherCalls();
    }

    [SqlServerFact]
    public async Task TwoHostsResumeFromTheSameCheckpointWithoutReprocessingOrders()
    {
        var factory = Factory(Environment.GetEnvironmentVariable("EKOM_TEST_SQLSERVER")!);
        using var db = factory.GetDatabase();
        using (var setup = db.BeginTransaction())
        {
            // CREATE fails if any of these tables already exist. Only clean up after our setup commits.
            db.CreateTable<OrderData>();
            db.CreateTable<OrderPaymentTransaction>();
            db.Execute("ALTER TABLE EkomOrders ALTER COLUMN TotalAmount decimal(18,1) NOT NULL");
            db.Execute("""
                INSERT INTO EkomOrders (UniqueId, OrderStatusCol, OrderInfo, TotalAmount, OrderStateCol,
                    CustomerId, CreateDate, UpdateDate, StatusMappingVersion, StatusRevision, AutoCloseSuppressed)
                SELECT TOP (103) NEWID(), 'ReadyForDispatch', '{"ChargedAmount":{"Value":100.91}}', 100.9, 'Open',
                    0, GETDATE(), GETDATE(), 1, 1, 0 FROM sys.all_objects;
                """);
            DatabaseService.UpgradeOrderTotals(db);
            setup.Commit();
        }
        try
        {
            using var started = new CancellationTokenSource();
            var lifetime = new Mock<IHostApplicationLifetime>();
            lifetime.SetupGet(x => x.ApplicationStarted).Returns(started.Token);
            using var cache = new MemoryCache(new MemoryCacheOptions());
            using var first = new OrderTotalRepairWorker(factory, lifetime.Object, cache, NullLogger<OrderTotalRepairWorker>.Instance);
            using var second = new OrderTotalRepairWorker(factory, lifetime.Object, cache, NullLogger<OrderTotalRepairWorker>.Instance);
            await first.StartAsync(CancellationToken.None);
            await second.StartAsync(CancellationToken.None);
            Assert.Equal(0, db.Execute<int>("SELECT LastReferenceId FROM EkomOrderTotalRepair"));
            started.Cancel();
            await Task.WhenAll(first.ExecuteTask!, second.ExecuteTask!).WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Equal(103, db.Execute<int>("SELECT LastReferenceId FROM EkomOrderTotalRepair"));
            Assert.Equal(103, db.OrderData.Count(x => x.TotalAmount == 100.91m));
        }
        finally
        {
            db.Execute("DROP TABLE EkomOrderTotalRepair, EkomOrderPaymentTransactions, EkomOrders");
        }
    }

    private static DatabaseFactory Factory(string connectionString)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:umbracoDbDSN"] = connectionString,
            ["ConnectionStrings:umbracoDbDSN_ProviderName"] = "Microsoft.Data.SqlClient",
        }).Build();
        return new DatabaseFactory(config, Mock.Of<IHostEnvironment>());
    }
}
