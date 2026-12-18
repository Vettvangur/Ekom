using Ekom.Models;
using Ekom.Models.Orders;
using Ekom.Models.Payments;
using Ekom.Repositories;
using Ekom.Services;
using LinqToDB;
using LinqToDB.Data;
using Xunit;

namespace Ekom.Tests.Tests;

public sealed class OrderTotalMigrationTests
{
    // Use an empty test database. The entire fixture, including DDL, rolls back on disposal.
    private sealed class SqlServerFactAttribute : FactAttribute
    {
        public SqlServerFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EKOM_TEST_SQLSERVER")))
                Skip = "Set EKOM_TEST_SQLSERVER to an empty SQL Server test database.";
        }
    }

    [SqlServerFact]
    public void SqlServerUpgradeRestoresOnlySupportedTotalsAndPaymentsAndCanRunTwice()
    {
        using var db = new DbContext(ProviderName.SqlServer, Environment.GetEnvironmentVariable("EKOM_TEST_SQLSERVER")!);
        using var transaction = db.BeginTransaction();
        db.CreateTable<OrderData>();
        db.CreateTable<OrderPaymentTransaction>();
        const string scale = "SELECT scale FROM sys.columns WHERE object_id = OBJECT_ID('EkomOrders') AND name = 'TotalAmount'";
        Assert.Equal(4, db.Execute<int>(scale));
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
}
