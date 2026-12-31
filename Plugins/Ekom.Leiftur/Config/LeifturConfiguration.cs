using Microsoft.Extensions.Options;

namespace Ekom.Leiftur;

internal sealed record LeifturConnection(Uri Url, string Secret);

internal sealed class LeifturConfiguration(IOptions<LeifturOptions> options)
{
    public LeifturOptions Options => options.Value;

    public LeifturStoreOptions? Store(string alias)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(alias);
        return Options.Stores.FirstOrDefault(x => string.Equals(x.Alias, alias, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The connection a store reports to: its own when it has one, otherwise the shared one. Null when either part is missing.</summary>
    public LeifturConnection? Connection(string alias)
    {
        var store = Store(alias);
        // A store that names its own address must also name its own secret: mixing the two would sign for the wrong shop.
        var url = store?.Url ?? Options.Url;
        string? secret = store?.Url != null ? store.Secret : store?.Secret ?? Options.Secret;
        return url == null || string.IsNullOrWhiteSpace(secret) ? null : new(url, secret);
    }
}

internal sealed class LeifturOptionsValidator : IValidateOptions<LeifturOptions>
{
    public ValidateOptionsResult Validate(string? name, LeifturOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ConsentProperty))
            return ValidateOptionsResult.Fail("Leiftur ConsentProperty cannot be empty.");
        if (options.Stores.Any(x => string.IsNullOrWhiteSpace(x.Alias))
            || options.Stores.Select(x => x.Alias).Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Stores.Count)
            return ValidateOptionsResult.Fail("Leiftur store aliases must be nonempty and unique.");
        foreach (var url in options.Stores.Select(x => x.Url).Append(options.Url))
        {
            if (url != null && !ValidUrl(url))
                return ValidateOptionsResult.Fail("A Leiftur Url must be an absolute HTTPS address without a query or credentials.");
        }
        foreach (string? secret in options.Stores.Select(x => x.Secret).Append(options.Secret))
        {
            if (secret?.Any(char.IsControl) == true)
                return ValidateOptionsResult.Fail("A Leiftur Secret cannot contain control characters.");
        }
        var dispatcher = options.Dispatching;
        if (dispatcher.MaxQueueSize <= 0 || dispatcher.MaxAttempts is < 1 or > 10
            || dispatcher.InitialRetryDelaySeconds <= 0 || dispatcher.MaxRetryDelaySeconds < dispatcher.InitialRetryDelaySeconds)
            return ValidateOptionsResult.Fail("Leiftur queue limits and retry settings are invalid.");
        return ValidateOptionsResult.Success;
    }

    // Plain HTTP is allowed only to this machine, for development against a local Leiftur.
    private static bool ValidUrl(Uri url)
        => url.IsAbsoluteUri && string.IsNullOrEmpty(url.Query) && string.IsNullOrEmpty(url.UserInfo)
            && (url.Scheme == Uri.UriSchemeHttps || (url.Scheme == Uri.UriSchemeHttp && url.IsLoopback));
}
