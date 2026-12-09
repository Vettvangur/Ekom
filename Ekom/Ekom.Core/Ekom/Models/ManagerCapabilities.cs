namespace Ekom.Models;

/// <summary>Optional integrations with mapped manager endpoints. Access is checked by each integration.</summary>
public sealed class ManagerCapabilities
{
    /// <summary>Whether the printer manager GET endpoint is mapped.</summary>
    public bool PrintingAvailable { get; init; }
}
