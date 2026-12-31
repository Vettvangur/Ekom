using Ekom.Events;
using Ekom.Leiftur.Models;
using Ekom.Leiftur.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace Ekom.Leiftur.Events;

internal sealed class LeifturEkomEvents : IAsyncComponent
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LeifturEkomEvents> _logger;

    public LeifturEkomEvents(IServiceScopeFactory scopeFactory, ILogger<LeifturEkomEvents> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public Task InitializeAsync(bool isRestarting, CancellationToken cancellationToken)
    {
        CheckoutEvents.CompleteCheckoutAsync += OnCompleteCheckoutAsync;
        return Task.CompletedTask;
    }

    internal async Task OnCompleteCheckoutAsync(object sender, CompleteCheckoutEventArgs args, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        // Null when the site installed the package without calling AddLeiftur().
        var service = scope.ServiceProvider.GetService<ILeifturShopService>();
        var options = scope.ServiceProvider.GetService<IOptions<LeifturOptions>>()?.Value;
        if (service == null || options is not { Enabled: true }) return;
        var order = args.OrderInfo;
        if (order == null) return;
        bool consent = options.Subscriptions.Enabled
            && HasConsent(order.CustomerInformation.Customer.Value(options.ConsentProperty));
        string store = order.StoreInfo.Alias;
        try
        {
            var result = await service.TrackOrderAsync(order, consent, ct).ConfigureAwait(false);
            if (result.Status is LeifturSubmissionStatus.ConfigurationMissing or LeifturSubmissionStatus.QueueFull)
                _logger.LogWarning("Leiftur checkout event for store {StoreAlias} was not queued: {Status}", store, result.Status);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            // Bad marketing data must not fail a completed checkout; exception messages can contain personal data.
            _logger.LogWarning("Leiftur checkout event for store {StoreAlias} failed validation ({ErrorType})", store, ex.GetType().Name);
        }
    }

    internal static bool HasConsent(string? value)
        => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "on", StringComparison.OrdinalIgnoreCase) || value == "1";

    public Task TerminateAsync(bool isRestarting, CancellationToken cancellationToken)
    {
        CheckoutEvents.CompleteCheckoutAsync -= OnCompleteCheckoutAsync;
        return Task.CompletedTask;
    }
}

public sealed class LeifturComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) => builder.Components().Append<LeifturEkomEvents>();
}
