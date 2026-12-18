using Ekom.Repositories;
using LinqToDB.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ekom.Services;

/// <summary>Recovers historical order totals after the site is ready to serve requests.</summary>
internal sealed class OrderTotalRepairWorker(
    DatabaseFactory factory,
    IHostApplicationLifetime lifetime,
    IMemoryCache cache,
    ILogger<OrderTotalRepairWorker> logger) : BackgroundService
{
    private const int BatchSize = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!factory.IsSqlServer) return;

        try
        {
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registration = lifetime.ApplicationStarted.Register(() => started.TrySetResult());
            await started.Task.WaitAsync(stoppingToken).ConfigureAwait(false);

            // Fresh installs and sites that completed the original synchronous migration have no job.
            await using (var db = factory.GetDatabase())
            {
                if (await db.ExecuteAsync<int>("SELECT COUNT(*) FROM sys.tables WHERE object_id = OBJECT_ID('EkomOrderTotalRepair')", stoppingToken)
                    .ConfigureAwait(false) == 0) return;
            }

            var failures = 0;
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (!await RunBatchAsync(stoppingToken).ConfigureAwait(false)) return;
                    failures = 0;
                }
                catch (SqlException ex) when ((ex.Number is 1205 or 1222 or -2) && failures < 3)
                {
                    failures++;
                    logger.LogWarning(ex, "Order total repair was blocked. Retrying batch after {Seconds} seconds.", failures * 10);
                    await Task.Delay(TimeSpan.FromSeconds(failures * 10), stoppingToken).ConfigureAwait(false);
                    continue;
                }

                // Release the connection and all locks between pages. Give checkout priority.
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
#pragma warning disable CA1031 // A failed historical repair must not take the storefront down.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogError(ex, "Order total repair failed. It will resume from the last committed batch at the next startup.");
        }
    }

    private async Task<bool> RunBatchAsync(CancellationToken ct)
    {
        await using var db = factory.GetDatabase();
        await using var transaction = await db.BeginTransactionAsync(ct).ConfigureAwait(false);
        var page = await RepairBatchAsync(db, BatchSize, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        if (page == null) return false;

        foreach (var id in page.Changed)
        {
            cache.Remove(id);
            cache.Remove(id.ToString());
        }
        if (page.LastReferenceId == page.ThroughReferenceId)
            logger.LogInformation("Finished order total repair through order reference {ReferenceId}.", page.LastReferenceId);
        return page.LastReferenceId < page.ThroughReferenceId;
    }

    internal sealed record Batch(int LastReferenceId, int ThroughReferenceId, List<Guid> Changed);

    // The caller owns the transaction. The update lock serializes hosts, and the checkpoint
    // commits with the repairs even for pages consisting entirely of skipped orders.
    internal static async Task<Batch?> RepairBatchAsync(DbContext db, int batchSize, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);
        var pages = await db.QueryToListAsync<RepairPage>("""
            SET DEADLOCK_PRIORITY LOW;
            SET LOCK_TIMEOUT 3000;
            SELECT s.OriginalScale, s.LastReferenceId, s.ThroughReferenceId,
                COALESCE((
                    SELECT MAX(p.ReferenceId) FROM (
                        SELECT TOP (@batchSize) o.ReferenceId FROM EkomOrders o
                        WHERE o.ReferenceId > s.LastReferenceId AND o.ReferenceId <= s.ThroughReferenceId
                        ORDER BY o.ReferenceId
                    ) p
                ), s.ThroughReferenceId) AS EndReferenceId
            FROM EkomOrderTotalRepair s WITH (UPDLOCK)
            WHERE s.Id = 1 AND s.LastReferenceId < s.ThroughReferenceId;
            """, ct, new { batchSize }).ConfigureAwait(false);

        var page = pages.SingleOrDefault();
        if (page == null) return null;
        var changed = await db.QueryToListAsync<Guid>(RepairSql, ct, new
        {
            oldScale = page.OriginalScale,
            after = page.LastReferenceId,
            last = page.EndReferenceId,
        }).ConfigureAwait(false);
        return new Batch(page.EndReferenceId, page.ThroughReferenceId, changed);
    }

    private sealed class RepairPage
    {
        public int OriginalScale { get; set; }
        public int LastReferenceId { get; set; }
        public int ThroughReferenceId { get; set; }
        public int EndReferenceId { get; set; }
    }

    // Only recover an amount that explains the stored value at its original precision.
    // A capture alone is never evidence of the order total: real underpayments must remain partial.
    private const string RepairSql = """
        SET DEADLOCK_PRIORITY LOW;
        SET LOCK_TIMEOUT 3000;
        DECLARE @restored TABLE (ReferenceId int PRIMARY KEY, UniqueId uniqueidentifier);

        UPDATE o SET TotalAmount = snapshot.Payable
        OUTPUT inserted.ReferenceId, inserted.UniqueId INTO @restored
        FROM EkomOrders o
        CROSS APPLY (SELECT TRY_CONVERT(decimal(22,4),
            JSON_VALUE(CASE WHEN ISJSON(o.OrderInfo) = 1 THEN o.OrderInfo END, '$.ChargedAmount.Value'))) snapshot(Payable)
        -- A submitted checkout still has to match its frozen order data.
        WHERE o.ReferenceId > @after AND o.ReferenceId <= @last
          AND (o.OrderStateCol IN ('Open', 'Closed', 'Cancelled') OR (o.StatusMappingVersion = 0 AND o.PaidDate IS NOT NULL))
          AND snapshot.Payable > 0 AND snapshot.Payable <> o.TotalAmount
          AND ROUND(snapshot.Payable, @oldScale) = o.TotalAmount
        OPTION (RECOMPILE);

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

        UPDATE EkomOrderTotalRepair SET LastReferenceId = @last WHERE Id = 1;
        SELECT UniqueId FROM @restored;
        """;
}
