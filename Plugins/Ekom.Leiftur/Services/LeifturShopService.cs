using Ekom.Leiftur.Dispatching;
using Ekom.Leiftur.Mappers;
using Ekom.Leiftur.Models;
using Ekom.Models;
using global::Leiftur.Client;

namespace Ekom.Leiftur.Services;

internal sealed class LeifturShopService(LeifturConfiguration configuration, LeifturDispatcher dispatcher) : ILeifturShopService
{
    public ValueTask<LeifturSubmission> TrackOrderAsync(IOrderInfo order, bool smsConsent = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);
        var options = configuration.Options;
        bool consent = smsConsent && options.Subscriptions.Enabled;
        if (!options.Orders.Enabled && !consent) return Result(LeifturSubmissionStatus.Disabled);
        return Submit(order.StoreInfo.Alias, () => order.ToLeifturEvent(consent, options.Orders.Enabled), cancellationToken);
    }

    public ValueTask<LeifturSubmission> SubscribeAsync(LeifturContact contact, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contact);
        if (!configuration.Options.Subscriptions.Enabled) return Result(LeifturSubmissionStatus.Disabled);
        return Submit(contact.StoreAlias, () => contact.ToLeifturEvent(), cancellationToken);
    }

    public ValueTask<LeifturSubmission> UnsubscribeAsync(string storeAlias, string phone, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phone);
        // A withdrawal is passed on even when subscriptions are switched off: it must never be the thing that is dropped.
        return Submit(storeAlias, () => new ShopEvent { Phone = phone.Trim(), SmsConsent = false }, cancellationToken);
    }

    private ValueTask<LeifturSubmission> Submit(string alias, Func<ShopEvent?> build, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(alias);
        if (!configuration.Options.Enabled) return Result(LeifturSubmissionStatus.Disabled);
        var connection = configuration.Connection(alias);
        if (connection == null) return Result(LeifturSubmissionStatus.ConfigurationMissing);
        var shopEvent = build();
        return shopEvent == null
            ? Result(LeifturSubmissionStatus.NoPhone)
            : ValueTask.FromResult(dispatcher.Enqueue(alias, connection, shopEvent));
    }

    private static ValueTask<LeifturSubmission> Result(LeifturSubmissionStatus status)
        => ValueTask.FromResult(new LeifturSubmission(status, Guid.NewGuid().ToString("N")));
}
