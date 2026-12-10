using System.ComponentModel;
using System.Text.Json.Serialization;

namespace Ekom.AI.Models;

/// <summary>Arguments of the <c>ekom-search-orders</c> tool.</summary>
public sealed record EkomOrderSearchArgs(
    [property: Description("Alias of the Ekom store to search. Required.")] string? Store = null,
    [property: Description("Optional first day, yyyy-MM-dd or today. Without dates the last 30 days are searched. At most 93 days. Ignored when Identifier is set.")] string? From = null,
    [property: Description("Optional last day, yyyy-MM-dd or today, inclusive. The server resolves today.")] string? To = null,
    [property: Description("Optional free text: order number, customer name or email, or the order's UUID.")] string? Query = null,
    [property: Description("Optional exact Ekom order status name. Leave out to search every status.")] string? Status = null,
    [property: Description("Optional product or variant SKU the order must contain.")] string? Sku = null,
    [property: Description("Page number, starting at 1.")] int Page = 1,
    [property: Description("Orders per page, 1 to 50.")] int PageSize = 20,
    [property: Description("Exact order number, reference number (ReferenceId) or order UUID. Searches every date and status; do not ask the user for a date.")] string? Identifier = null);

/// <summary>Arguments of the <c>ekom-order-details</c> tool.</summary>
public sealed record EkomOrderDetailsArgs(
    [property: Description("Alias of the Ekom store the order belongs to. Required.")] string? Store = null,
    [property: Description("The order's UUID, as returned by ekom-search-orders.")] Guid OrderId = default);

/// <summary>Arguments of the <c>ekom-order-activity</c> tool.</summary>
public sealed record EkomOrderActivityArgs(
    [property: Description("Alias of the Ekom store the order belongs to. Required.")] string? Store = null,
    [property: Description("The order's UUID, as returned by ekom-search-orders.")] Guid OrderId = default,
    [property: Description("Page number, starting at 1. Newest entries come first.")] int Page = 1,
    [property: Description("Entries per page, 1 to 50.")] int PageSize = 25);

/// <summary>The fields of an order the tools return. Customer contact is null unless enabled.</summary>
public sealed record EkomOrderSummary(
    Guid Id,
    string Number,
    int Reference,
    string Store,
    string Status,
    string? OrderState,
    string? PaymentState,
    string? FulfillmentState,
    DateTime Created,
    DateTime Updated,
    DateTime? Paid,
    decimal Total,
    string Currency,
    string? CustomerName,
    string? CustomerEmail);

/// <summary>One page of an order search.</summary>
public sealed record EkomOrderSearchResult(
    string Store,
    IReadOnlyList<EkomOrderSummary> Orders,
    int Page,
    int PageSize,
    int TotalMatches,
    string DateField,
    string? From = null,
    string? To = null);

/// <summary>A purchased line of an order.</summary>
public sealed record EkomOrderLineSummary(string? Sku, string? Title, decimal Quantity, decimal TotalWithVat);

/// <summary>An order with its first lines.</summary>
public sealed record EkomOrderDetailsResult(
    EkomOrderSummary Order,
    IReadOnlyList<EkomOrderLineSummary> Lines,
    int TotalLines,
    bool LinesTruncated);

/// <summary>One activity log entry.</summary>
public sealed record EkomOrderActivityItem(DateTime Date, string Type, string User, string Message, bool MessageTruncated);

/// <summary>One page of an order's activity log, newest first.</summary>
public sealed record EkomOrderActivityResult(
    Guid OrderId,
    IReadOnlyList<EkomOrderActivityItem> Entries,
    int Page,
    int PageSize,
    int TotalEntries);

/// <summary>What a tool returns instead of data when it cannot answer.</summary>
public sealed record EkomAIToolError([property: JsonPropertyName("error")] string Error);
