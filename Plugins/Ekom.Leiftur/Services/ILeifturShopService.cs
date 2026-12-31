using Ekom.Leiftur.Models;
using Ekom.Models;

namespace Ekom.Leiftur.Services;

public interface ILeifturShopService
{
    /// <summary>
    /// Reports a completed order. Pass smsConsent true only when the customer ticked the SMS consent box;
    /// false says nothing either way and never withdraws consent given before.
    /// </summary>
    ValueTask<LeifturSubmission> TrackOrderAsync(IOrderInfo order, bool smsConsent = false, CancellationToken cancellationToken = default);
    /// <summary>Adds a person to the shop's contact list. Call only after explicit consent to marketing by SMS.</summary>
    ValueTask<LeifturSubmission> SubscribeAsync(LeifturContact contact, CancellationToken cancellationToken = default);
    /// <summary>Reports that a person has withdrawn their consent. Leiftur stops sending them marketing texts.</summary>
    ValueTask<LeifturSubmission> UnsubscribeAsync(string storeAlias, string phone, CancellationToken cancellationToken = default);
}
