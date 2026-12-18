using Ekom.Repositories;
using LinqToDB.Data;

namespace Ekom.Services;

internal partial class DatabaseService
{
    internal virtual void EnsureOrderTotalPrecision()
    {
        // SQLite already stores fractions regardless of the declared decimal scale.
        if (!_databaseFactory.IsSqlServer) return;

        // Older sites may reach this step before the normal post-upgrade table checks.
        EnsureOrderStateColumns();
        EnsureOrderPaymentTables();

        using var db = _databaseFactory.GetDatabase();
        db.CommandTimeout = 600;
        using var transaction = db.BeginTransaction();
        UpgradeOrderTotals(db);
        transaction.Commit();
    }

    internal static void UpgradeOrderTotals(DbContext db)
    {
        var scale = db.Execute<int>("""
            SELECT scale FROM sys.columns
            WHERE object_id = OBJECT_ID('EkomOrders') AND name = 'TotalAmount'
            """);
        if (scale >= 2) return;

        // SQL Server blocks ALTER COLUMN even when TotalAmount is only an included column.
        // Restore both identity indexes if the site has used both identity settings.
        var indexes = new Dictionary<string, string>
        {
            [CustomerListIndex] = $"(StoreAlias) INCLUDE ({CustomerRepository.HistoryColumns})",
            [OrderDateIndex] = $"(StoreAlias, CreateDate) INCLUDE ({OrderDateColumns})",
            [CustomerRepository.IdentityIndex("CustomerEmail")] = $"(StoreAlias, CustomerEmail) INCLUDE ({CustomerRepository.AnalyticsColumns})",
            [CustomerRepository.IdentityIndex("CustomerUsername")] = $"(StoreAlias, CustomerUsername) INCLUDE ({CustomerRepository.AnalyticsColumns})",
        };
        var affected = db.Query<string>("""
            SELECT i.name FROM sys.indexes i
            JOIN sys.index_columns k ON i.object_id = k.object_id AND i.index_id = k.index_id
            JOIN sys.columns c ON k.object_id = c.object_id AND k.column_id = c.column_id
            WHERE i.object_id = OBJECT_ID('EkomOrders') AND c.name = 'TotalAmount'
              AND k.is_included_column = 1 AND i.type = 2 AND i.is_unique = 0 AND i.has_filter = 0
            """).Where(indexes.ContainsKey).ToArray();

        foreach (var name in affected)
            db.Execute($"DROP INDEX [{name}] ON EkomOrders");

        // Keep the full integer range of the old decimal(18,0) column.
        db.Execute("ALTER TABLE EkomOrders ALTER COLUMN TotalAmount decimal(22,4) NOT NULL");
        db.Execute(RestoreOrderTotalsSql, new DataParameter("oldScale", scale));

        foreach (var name in affected)
            db.Execute($"CREATE NONCLUSTERED INDEX [{name}] ON EkomOrders {indexes[name]}");
    }

    // Only recover an amount that explains the stored value at its original precision.
    // A capture alone is never evidence of the order total: real underpayments must remain partial.
    private const string RestoreOrderTotalsSql = """
        DECLARE @restored TABLE (ReferenceId int PRIMARY KEY);

        UPDATE o SET TotalAmount = snapshot.Payable
        OUTPUT inserted.ReferenceId INTO @restored
        FROM EkomOrders o
        CROSS APPLY (SELECT TRY_CONVERT(decimal(22,4),
            JSON_VALUE(CASE WHEN ISJSON(o.OrderInfo) = 1 THEN o.OrderInfo END, '$.ChargedAmount.Value'))) snapshot(Payable)
        -- A submitted checkout still has to match its frozen order data.
        WHERE (o.OrderStateCol IN ('Open', 'Closed', 'Cancelled') OR (o.StatusMappingVersion = 0 AND o.PaidDate IS NOT NULL))
          AND snapshot.Payable > 0 AND snapshot.Payable <> o.TotalAmount
          AND ROUND(snapshot.Payable, @oldScale) = o.TotalAmount;

        UPDATE o SET PaymentStateCol = 'Paid', StatusRevision = StatusRevision + 1, UpdateDate = GETDATE()
        FROM EkomOrders o
        JOIN @restored r ON r.ReferenceId = o.ReferenceId
        WHERE o.StatusMappingVersion = 1 AND o.PaymentStateCol = 'PartiallyPaid'
          AND o.OrderStateCol IN ('Open', 'Closed') AND o.Currency <> ''
          AND NOT EXISTS (
              SELECT 1 FROM EkomOrderPaymentTransactions t
              WHERE t.OrderUniqueId = o.UniqueId AND (t.TypeCol IN ('Manual', 'Refunded', 'Voided')
                  OR (t.TypeCol = 'Captured' AND (t.Currency IS NULL OR t.Currency <> o.Currency))))
          AND o.TotalAmount = (
              SELECT SUM(t.Amount) FROM EkomOrderPaymentTransactions t
              WHERE t.OrderUniqueId = o.UniqueId AND t.TypeCol = 'Captured');
        """;
}
