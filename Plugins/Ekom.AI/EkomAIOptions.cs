namespace Ekom.AI;

/// <summary>
/// Settings for the Ekom order tools. Everything that widens what the tools return is off by default.
/// </summary>
public sealed class EkomAIOptions
{
    /// <summary>
    /// Store aliases the tools may read. Empty means any store the current backoffice user can
    /// access in the Ekom manager. A listed store still requires that access.
    /// </summary>
    public IList<string> AllowedStores { get; } = new List<string>();

    /// <summary>
    /// Whether order results include the customer's name and email address. Off by default,
    /// because tool results are sent to the configured AI model.
    /// </summary>
    public bool IncludeCustomerContact { get; set; }

    /// <summary>
    /// Whether the <c>ekom-order-activity</c> tool is available. Off by default: activity
    /// messages are free text that can contain customer or integration data.
    /// </summary>
    public bool IncludeActivityLog { get; set; }

    /// <summary>
    /// Whether to create an orders assistant agent at startup when none with
    /// <see cref="AgentAlias"/> exists. Requires <see cref="AgentProfileId"/>.
    /// An existing agent is never changed.
    /// </summary>
    public bool ProvisionAgent { get; set; }

    /// <summary>The Umbraco AI profile the provisioned agent uses. Required to provision.</summary>
    public Guid? AgentProfileId { get; set; }

    /// <summary>Alias of the provisioned agent.</summary>
    public string AgentAlias { get; set; } = "ekom-orders-assistant";

    /// <summary>Display name of the provisioned agent.</summary>
    public string AgentName { get; set; } = "Ekom orders assistant";

    /// <summary>Description of the provisioned agent.</summary>
    public string AgentDescription { get; set; } = "Order search, order details and activity logs for staff with Ekom manager access. Read-only.";

    /// <summary>
    /// Instructions of the provisioned agent. Null uses the built-in English instructions.
    /// </summary>
    public string? AgentInstructions { get; set; }

    /// <summary>Surfaces the provisioned agent is offered on.</summary>
    public IList<string> AgentSurfaceIds { get; } = new List<string> { "copilot" };

    /// <summary>
    /// Replacement tool descriptions keyed by tool id (see <see cref="EkomAIConstants"/>),
    /// for example to describe the tools in the site's own language.
    /// </summary>
    public IDictionary<string, string> ToolDescriptions { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}
