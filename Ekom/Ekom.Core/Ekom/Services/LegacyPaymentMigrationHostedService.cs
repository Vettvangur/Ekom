using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ekom.Services;

/// <summary>
/// Copies old payments onto their orders in the background after startup, so a large history
/// does not delay the site, then repairs incomplete orders with no payment evidence.
/// A failure is logged and tried again at the next startup.
/// </summary>
internal sealed class LegacyPaymentMigrationHostedService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<LegacyPaymentMigrationHostedService> _logger;

    public LegacyPaymentMigrationHostedService(IServiceProvider services, IHostApplicationLifetime lifetime,
        ILogger<LegacyPaymentMigrationHostedService> logger)
    {
        _services = services;
        _lifetime = lifetime;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var operation = "Copying old payments onto their orders";
        try
        {
            // Wait until the site has started: Ekom's tables are created during startup.
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await using var registration = _lifetime.ApplicationStarted.Register(() => started.TrySetResult());
            await started.Task.WaitAsync(stoppingToken).ConfigureAwait(false);

            await using var scope = _services.CreateAsyncScope();
            var services = scope.ServiceProvider;
            services.GetRequiredService<DatabaseService>().EnsureOrderPaymentTables();
            await services.GetRequiredService<LegacyPaymentMigrationService>().MigrateAsync(ct: stoppingToken).ConfigureAwait(false);

            operation = "Repairing incomplete order payment statuses";
            var repaired = await services.GetRequiredService<OrderStateService>()
                .RepairIncompletePaymentsAsync(stoppingToken).ConfigureAwait(false);
            _logger.LogInformation("Startup payment status repair updated {OrderCount} incomplete orders to Not Started.", repaired);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
#pragma warning disable CA1031 // Old payment history must never stop the site; the copy resumes at the next startup.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _logger.LogError(ex, "{Operation} failed. It continues at the next startup.", operation);
        }
    }
}
