namespace Ekom.Models.Manager;

/// <summary>
/// The filters of a manager order search. Text filters that are null or empty are not applied.
/// </summary>
public sealed class OrderSearchQuery
{
    /// <summary>First day of the range, inclusive.</summary>
    public DateTime Start { get; set; }

    /// <summary>Last day of the range, inclusive.</summary>
    public DateTime End { get; set; }

    /// <summary>Free text: order number, customer name, email or user name, order id and gateway or carrier references.</summary>
    public string? Query { get; set; }

    /// <summary>Alias of the store whose orders are searched.</summary>
    public string? Store { get; set; }

    /// <summary>
    /// An order status name, a <c>states:</c> filter, <c>AllOrders</c>, or <c>NeedsReview</c>. <c>NeedsReview</c>
    /// may be followed by payment and fulfillment statuses, as in <c>NeedsReview;Paid;Unfulfilled,Picking</c>.
    /// </summary>
    public string? OrderStatus { get; set; } = "AllOrders";

    public string? PaymentProvider { get; set; }

    public string? ProductSku { get; set; }

    public string? TrackingSource { get; set; }

    public string? TrackingMedium { get; set; }

    public string? TrackingCampaign { get; set; }

    public string? TrackingTerm { get; set; }

    public string? TrackingContent { get; set; }

    public string? TrackingClickId { get; set; }

    /// <summary>One-based page number.</summary>
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 30;

    public string? CouponCode { get; set; }

    public string? ShippingProvider { get; set; }

    public string? GiftcardCode { get; set; }

    public string? Currency { get; set; }

    /// <summary>Only orders with (true) or without (false) an open review. Null does not filter.</summary>
    public bool? NeedsReview { get; set; }

    /// <summary>Also count the orders by payment and by fulfillment status. Needs a <c>states:</c> or <c>NeedsReview</c> order status.</summary>
    public bool StatusCounts { get; set; }

    /// <summary>Manager views to count alongside the search. Null counts none.</summary>
    public IReadOnlyCollection<string>? Views { get; set; }
}
