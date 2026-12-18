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

        foreach (var name in affected)
            db.Execute($"CREATE NONCLUSTERED INDEX [{name}] ON EkomOrders {indexes[name]}");

        // Capture the old precision and a fixed upper bound while the schema lock still
        // excludes concurrent inserts. No order JSON is read during startup.
        db.Execute("""
            CREATE TABLE EkomOrderTotalRepair (
                Id int NOT NULL PRIMARY KEY,
                OriginalScale int NOT NULL,
                LastReferenceId int NOT NULL,
                ThroughReferenceId int NOT NULL
            );
            INSERT INTO EkomOrderTotalRepair (Id, OriginalScale, LastReferenceId, ThroughReferenceId)
            SELECT 1, @oldScale, 0, COALESCE(MAX(ReferenceId), 0) FROM EkomOrders;
            """, new DataParameter("oldScale", scale));
    }
}
