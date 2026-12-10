namespace Ekom.AI;

/// <summary>
/// Identifiers of the tools and the tool scope this package adds to Umbraco AI.
/// </summary>
public static class EkomAIConstants
{
    /// <summary>The scope all Ekom order tools belong to.</summary>
    public const string OrdersReadScopeId = "ekom-orders-read";

    /// <summary>Searches the orders of one store.</summary>
    public const string SearchOrdersToolId = "ekom-search-orders";

    /// <summary>Reads one order's status, totals and lines.</summary>
    public const string OrderDetailsToolId = "ekom-order-details";

    /// <summary>Reads one order's activity log.</summary>
    public const string OrderActivityToolId = "ekom-order-activity";

    /// <summary>Configuration section bound to <see cref="EkomAIOptions"/>.</summary>
    public const string ConfigurationSection = "Ekom:AI";
}
