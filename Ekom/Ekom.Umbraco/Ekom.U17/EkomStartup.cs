using Ekom.Cache;
using Ekom.Payments;
using Ekom.Repositories;
using Ekom.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Services;

namespace Ekom.Umb;

#pragma warning disable CA1001 // Types that own disposable fields should be disposable
internal sealed class EkomStartup : IAsyncComponent
#pragma warning restore CA1001 // Types that own disposable fields should be disposable
{
    private readonly ILogger<EkomStartup> _logger;
    private readonly IServiceProvider _factory;
    private readonly IMemoryCache _cache;
    private readonly IRuntimeState _runtimeState;
    private readonly IOptions<RequestLocalizationOptions> _requestLocalizationOptions;

    public EkomStartup(
        ILogger<EkomStartup> logger,
        IServiceProvider factory,
        IMemoryCache cache,
        IRuntimeState runtimeState,
        IOptions<RequestLocalizationOptions> requestLocalizationOptions)
    {
        _logger = logger;
        _factory = factory;
        _cache = cache;
        _runtimeState = runtimeState;
        _requestLocalizationOptions = requestLocalizationOptions;
    }

    public Task InitializeAsync(bool isRestarting, CancellationToken cancellationToken)
    {
        try
        {
            Configuration.Resolver = _factory;
            PriceCache.SetCache(_cache);

            if (_runtimeState.Level < RuntimeLevel.Run)
            {
                return Task.CompletedTask;
            }

            _logger.LogInformation("Initializing Ekom...");

            using var scope = _factory.CreateScope();
            EkomCultureRequestLocalizationOptions.ConfigureCultures(
                _requestLocalizationOptions.Value,
                scope.ServiceProvider.GetRequiredService<Ekom.Services.IUmbracoService>());

            var orderRepository = _factory.GetService<OrderRepository>();
            orderRepository?.MigrateOrderTableAsync();
            orderRepository?.MigrateStockToDecimalAsync();

            Payments.Events.SuccessAsync += CompleteCheckoutAsync;
            Payments.Events.CheckoutCompletionAsync += RetryCheckoutCompletionAsync;

            _logger.LogInformation("Ekom started");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ekom startup failed");
        }

        return Task.CompletedTask;
    }

    public Task TerminateAsync(bool isRestarting, CancellationToken cancellationToken)
    {
        Payments.Events.SuccessAsync -= CompleteCheckoutAsync;
        Payments.Events.CheckoutCompletionAsync -= RetryCheckoutCompletionAsync;
        return Task.CompletedTask;
    }

    private async Task RetryCheckoutCompletionAsync(object sender, SuccessEventArgs args)
    {
        var settings = args.OrderStatus.EkomPaymentSettings;
        // Standalone payments (for example donations) are completed by their own success handlers.
        if (!settings.OrderCustomData.TryGetValue("ekomOrderUniqueId", out var value))
            return;
        if (!Guid.TryParse(value, out var orderId) || orderId == Guid.Empty)
            throw new InvalidOperationException("Payment has an invalid Ekom order reference for checkout completion.");
        var checkout = _factory.GetRequiredService<CheckoutService>();
        var attempts = _factory.GetRequiredService<CheckoutPaymentAttemptService>();
        Guid? attemptId = settings.OrderCustomData.TryGetValue("ekomPaymentAttemptId", out var token)
            && Guid.TryParse(token, out var parsed) ? parsed : null;
        await attempts.CompleteAsync(orderId, attemptId, () => checkout.CompleteAsync(orderId), CancellationToken.None)
            .ConfigureAwait(false);
    }

    private async Task CompleteCheckoutAsync(object sender, SuccessEventArgs args)
    {
        var orderStatus = args.OrderStatus;
        var settings = orderStatus.EkomPaymentSettings;

        if (settings.OrderCustomData.TryGetValue("ekomOrderUniqueId", out var value) &&
            Guid.TryParse(value, out var orderId))
        {
            var paymentLog = _factory.GetRequiredService<PaymentSuccessLogService>();
            await paymentLog.LogAsync(orderId, settings.OrderNumber, orderStatus.Amount, settings.Currency,
                string.IsNullOrWhiteSpace(settings.PaymentProviderName)
                    ? settings.PaymentProviderKey.ToString()
                    : settings.PaymentProviderName).ConfigureAwait(false);

            if (args.CompletionHandledSeparately) return;

            var checkoutService = _factory.GetRequiredService<CheckoutService>();

            var attempts = _factory.GetService<CheckoutPaymentAttemptService>();
            if (attempts == null)
            {
                await checkoutService.CompleteAsync(orderId);
            }
            else
            {
                Guid? attemptId = settings.OrderCustomData.TryGetValue("ekomPaymentAttemptId", out var attemptValue)
                    && Guid.TryParse(attemptValue, out var parsedAttempt) ? parsedAttempt : null;
                await attempts.CompleteAsync(orderId, attemptId, () => checkoutService.CompleteAsync(orderId), CancellationToken.None)
                    .ConfigureAwait(false);
            }
        }
    }
}
