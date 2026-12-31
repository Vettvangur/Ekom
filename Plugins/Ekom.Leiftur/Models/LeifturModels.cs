namespace Ekom.Leiftur.Models;

public enum LeifturSubmissionStatus
{
    Queued,
    Disabled,
    ConfigurationMissing,
    QueueFull,
    /// <summary>The customer has no phone number, so there is nothing Leiftur could use.</summary>
    NoPhone,
}

public enum LeifturDeliveryStatus
{
    /// <summary>Leiftur took the event. It does not mean a text was sent.</summary>
    Accepted,
    /// <summary>Leiftur refused the event, for example for a wrong secret. It is not tried again.</summary>
    Failed,
    /// <summary>Leiftur could not be reached within the configured attempts.</summary>
    Unknown,
    Cancelled,
}

public sealed record LeifturDeliveryResult(LeifturDeliveryStatus Status, int? HttpStatus = null);

/// <summary>Completion is available for queued work.</summary>
public sealed record LeifturSubmission(LeifturSubmissionStatus Status, string CorrelationId, Task<LeifturDeliveryResult>? Completion = null);

public sealed record LeifturContact
{
    public required string StoreAlias { get; init; }
    /// <summary>The mobile number, as typed or in international format.</summary>
    public required string Phone { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? Email { get; init; }
    /// <summary>When the person agreed. Defaults to now.</summary>
    public DateTimeOffset? ConsentAt { get; init; }
}
