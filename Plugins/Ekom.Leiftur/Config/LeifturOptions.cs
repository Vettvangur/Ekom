using System.Collections.ObjectModel;

namespace Ekom.Leiftur;

public sealed class LeifturOptions
{
    public bool Enabled { get; set; }
    /// <summary>The shop connection's address, as Leiftur returned it when the connection was created.</summary>
    public Uri? Url { get; set; }
    /// <summary>The shop connection's signing secret.</summary>
    public string? Secret { get; set; }
    /// <summary>The customer property the checkout's SMS consent box is posted as.</summary>
    public string ConsentProperty { get; set; } = "customerLeifturConsentToSms";
    public LeifturSubscriptionOptions Subscriptions { get; set; } = new();
    public LeifturOrderOptions Orders { get; set; } = new();
    public LeifturDispatcherOptions Dispatching { get; set; } = new();
    public Collection<LeifturStoreOptions> Stores { get; } = [];
}

public sealed class LeifturStoreOptions
{
    public string Alias { get; set; } = "";
    public Uri? Url { get; set; }
    public string? Secret { get; set; }
}

public sealed class LeifturSubscriptionOptions
{
    /// <summary>Report SMS consent given at checkout. Without it nobody is added to a list.</summary>
    public bool Enabled { get; set; } = true;
}

public sealed class LeifturOrderOptions
{
    /// <summary>Report completed checkouts, so Leiftur can credit orders to sends and run order automations.</summary>
    public bool Enabled { get; set; } = true;
}

public sealed class LeifturDispatcherOptions
{
    public int MaxQueueSize { get; set; } = 1000;
    public int MaxAttempts { get; set; } = 5;
    public int InitialRetryDelaySeconds { get; set; } = 2;
    public int MaxRetryDelaySeconds { get; set; } = 120;
}
