namespace Ekom.Models.Orders;

internal static class OrderStateQuery
{
    // The legacy statuses in the order of their stored numbers: older rows hold the number as text.
    private static readonly string[] Legacy =
    {
        "Cancelled", "Closed", "PaymentFailed", "Incomplete", "OfflinePayment", "Pending", "ReadyForDispatch",
        "ReadyForDispatchWhenStockArrives", "Dispatched", "WaitingForPayment", "Returned", "Wishlist", "ReadyForPickup",
    };

    // What an order that has not been migrated to the three statuses counts as, by its legacy status.
    private static readonly Dictionary<string, string[]> LegacyOrder = new(StringComparer.Ordinal)
    {
        ["Draft"] = new[] { "Incomplete", "WaitingForPayment", "PaymentFailed", "Wishlist" },
        ["Open"] = new[] { "Pending", "OfflinePayment", "ReadyForDispatch", "ReadyForDispatchWhenStockArrives", "ReadyForPickup", "Dispatched" },
        ["Closed"] = new[] { "Closed", "Returned" },
        ["Cancelled"] = new[] { "Cancelled" },
    };

    private static readonly Dictionary<string, string[]> LegacyFulfillment = new(StringComparer.Ordinal)
    {
        ["Fulfilled"] = new[] { "Closed", "Dispatched", "Returned" },
        ["Packed"] = new[] { "ReadyForPickup" },
        ["Unfulfilled"] = new[] { "Cancelled", "Incomplete", "WaitingForPayment", "PaymentFailed", "Wishlist", "Pending", "OfflinePayment", "ReadyForDispatch", "ReadyForDispatchWhenStockArrives" },
    };

    // An order with a paid date is paid whatever its legacy status; unpaid mappings apply only without one.
    private static readonly string[] LegacyPaid = { "Closed", "OfflinePayment", "ReadyForDispatch", "ReadyForDispatchWhenStockArrives", "ReadyForPickup", "Dispatched" };
    private static readonly Dictionary<string, string[]> LegacyUnpaid = new(StringComparer.Ordinal)
    {
        ["Failed"] = new[] { "PaymentFailed" },
        ["NotStarted"] = new[] { "Incomplete" },
        ["Pending"] = new[] { "Cancelled", "WaitingForPayment", "Wishlist", "Pending" },
    };

    // Only enum-whitelisted values become SQL literals. Caller input is never interpolated directly.
    public static string? Predicate(string? filter)
    {
        if (string.IsNullOrEmpty(filter) || filter == "AllOrders") filter = "states:;;";
        if (!filter.StartsWith("states:", StringComparison.Ordinal)) return null;
        var parts = filter[7..].Split(';');
        if (parts.Length != 3) return "1 = 0";
        // Drafts and cancelled orders are opt-in, including when only payment or fulfillment is filtered:
        // neither is a sale, so they stay out of the default list and its count and amounts.
        if (string.IsNullOrEmpty(parts[0])) parts[0] = "Open,Closed";
        return $"({Match<OrderStatus>(parts[0], "OrderStateCol", LegacyOrder)} AND {Match<PaymentStatus>(parts[1], "PaymentStateCol", LegacyUnpaid, LegacyPaid)} AND {Match<FulfillmentStatus>(parts[2], "FulfillmentStateCol", LegacyFulfillment)})";
    }

    /// <summary>
    /// The parts of a <c>states:</c> filter that count its orders by payment and by fulfillment status.
    /// <c>Scope</c> selects on the order status alone. Each payment predicate also applies the filter's
    /// fulfillment statuses and each fulfillment predicate its payment statuses, so a count is the number
    /// of orders the list would hold with that status selected. Null when the filter is not a states filter.
    /// </summary>
    public static (string Scope, IReadOnlyList<(string Status, string Predicate)> Payment, IReadOnlyList<(string Status, string Predicate)> Fulfillment)? Facets(string? filter)
    {
        if (string.IsNullOrEmpty(filter) || filter == "AllOrders") filter = "states:;;";
        if (!filter.StartsWith("states:", StringComparison.Ordinal)) return null;
        var parts = filter[7..].Split(';');
        if (parts.Length != 3) return null;
        if (string.IsNullOrEmpty(parts[0])) parts[0] = "Open,Closed";

        string payment = Match<PaymentStatus>(parts[1], "PaymentStateCol", LegacyUnpaid, LegacyPaid);
        string fulfillment = Match<FulfillmentStatus>(parts[2], "FulfillmentStateCol", LegacyFulfillment);
        return (
            Match<OrderStatus>(parts[0], "OrderStateCol", LegacyOrder),
            Enum.GetNames<PaymentStatus>().Select(x => (x, $"{Match<PaymentStatus>(x, "PaymentStateCol", LegacyUnpaid, LegacyPaid)} AND {fulfillment}")).ToList(),
            Enum.GetNames<FulfillmentStatus>().Select(x => (x, $"{Match<FulfillmentStatus>(x, "FulfillmentStateCol", LegacyFulfillment)} AND {payment}")).ToList());
    }

    // Each status is tested with plain comparisons on the stored columns. Mapping the legacy status
    // to a state in SQL first costs hundreds of string comparisons per order and per status filter,
    // which is most of the time an order list over a long period takes on SQL Server.
    private static string Match<T>(string value, string column, Dictionary<string, string[]> legacy, string[]? paid = null) where T : struct, Enum
    {
        if (string.IsNullOrEmpty(value)) return "1 = 1";
        var names = Enum.GetNames<T>().ToHashSet(StringComparer.Ordinal);
        var values = value.Split(',');
        if (values.Any(x => !names.Contains(x))) return "1 = 0";

        string stored = $"{column} IN ({Literals(values)})";
        var statuses = values.Where(legacy.ContainsKey).SelectMany(x => legacy[x]).Distinct(StringComparer.Ordinal).ToArray();
        // A paid date only decides the payment status.
        string unpaid = paid == null ? string.Empty : "PaidDate IS NULL AND ";
        var mapped = new List<string>();
        if (paid != null && values.Contains("Paid")) mapped.Add($"PaidDate IS NOT NULL OR {LegacyIn(paid)}");
        if (statuses.Length != 0) mapped.Add(unpaid + LegacyIn(statuses));
        if (mapped.Count == 0) return stored;

        return $"({stored} OR ({column} IS NULL AND ({string.Join(" OR ", mapped)})))";
    }

    private static string LegacyIn(string[] statuses)
        => $"OrderStatusCol IN ({Literals(statuses.Concat(statuses.Select(x => Array.IndexOf(Legacy, x).ToString(System.Globalization.CultureInfo.InvariantCulture))))})";

    private static string Literals(IEnumerable<string> values) => string.Join(",", values.Select(x => "'" + x + "'"));
}
