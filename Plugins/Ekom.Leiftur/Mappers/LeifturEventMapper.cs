using Ekom.Leiftur.Models;
using Ekom.Models;
using global::Leiftur.Client;

namespace Ekom.Leiftur.Mappers;

public static class LeifturEventMapper
{
    /// <summary>
    /// A completed order as Leiftur's shop event, or null when the customer gave no phone number.
    /// Name and email are only included for a customer who agreed to SMS: without consent Leiftur gets
    /// the number and the order, which is what crediting an order to a send needs, and nothing else.
    /// </summary>
    public static ShopEvent? ToLeifturEvent(this IOrderInfo order, bool smsConsent, bool includeOrder = true, DateTimeOffset? now = null)
    {
        ArgumentNullException.ThrowIfNull(order);
        var customer = order.CustomerInformation.Customer;
        string? phone = Clean(customer.Phone);
        if (phone == null) return null;
        return new ShopEvent
        {
            Phone = phone,
            FirstName = smsConsent ? Clean(customer.FirstName) : null,
            LastName = smsConsent ? Clean(customer.LastName) : null,
            Email = smsConsent ? Clean(customer.Email) : null,
            // Missing consent says nothing either way: it never withdraws consent given before.
            SmsConsent = smsConsent ? true : null,
            ConsentAt = smsConsent ? now ?? DateTimeOffset.UtcNow : null,
            Order = includeOrder ? ToOrder(order) : null,
        };
    }

    public static ShopEvent ToLeifturEvent(this LeifturContact contact, DateTimeOffset? now = null)
    {
        ArgumentNullException.ThrowIfNull(contact);
        ArgumentException.ThrowIfNullOrWhiteSpace(contact.Phone);
        return new ShopEvent
        {
            Phone = contact.Phone.Trim(),
            FirstName = Clean(contact.FirstName),
            LastName = Clean(contact.LastName),
            Email = Clean(contact.Email),
            SmsConsent = true,
            ConsentAt = contact.ConsentAt ?? now ?? DateTimeOffset.UtcNow,
        };
    }

    private static ShopEventOrder ToOrder(IOrderInfo order)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(order.StoreInfo.Alias);
        // Scoped by store, so two stores reporting to one connection cannot overwrite each other's orders.
        return new ShopEventOrder(
            Id: $"{order.StoreInfo.Alias.ToUpperInvariant()}:{order.UniqueId:N}",
            Total: order.GrandTotal.Value,
            Currency: order.StoreInfo.Currency.ISOCurrencySymbol,
            PlacedAt: new DateTimeOffset((order.PaidDate ?? order.CreateDate).ToUniversalTime()),
            Number: Clean(order.OrderNumber));
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
