using Ekom.Services;
using Microsoft.Extensions.Options;

namespace Ekom.AI.Services;

/// <summary>
/// Decides whether the current backoffice user may read the orders of a store through the tools.
/// </summary>
public interface IEkomOrdersAuthorization
{
    /// <summary>
    /// Returns the store alias to read, or throws <see cref="UnauthorizedAccessException"/> when
    /// the request has no backoffice user with Ekom manager access to that store, and
    /// <see cref="ArgumentException"/> when an authorised user named no store.
    /// </summary>
    string EnsureStoreAccess(string? storeAlias);
}

internal sealed class EkomOrdersAuthorization : IEkomOrdersAuthorization
{
    private readonly ISecurityService _security;
    private readonly IManagerAccessService _access;
    private readonly IOptions<EkomAIOptions> _options;

    public EkomOrdersAuthorization(ISecurityService security, IManagerAccessService access, IOptions<EkomAIOptions> options)
    {
        _security = security;
        _access = access;
        _options = options;
    }

    public string EnsureStoreAccess(string? storeAlias)
    {
        if (!_security.IsAuthenticated() || !_access.CanAccessManager())
        {
            throw new UnauthorizedAccessException("The current user has no Ekom manager access.");
        }

        var allowedStores = _options.Value.AllowedStores;
        var store = storeAlias?.Trim();

        if (string.IsNullOrEmpty(store))
        {
            // Only a user who already passed the manager check learns which stores exist for them.
            var available = _access.GetAllowedStoreAliases()
                .Where(alias => allowedStores.Count == 0 || allowedStores.Contains(alias, StringComparer.OrdinalIgnoreCase))
                .ToArray();

            throw new ArgumentException(available.Length == 0
                ? "A store alias is required, and there is no store you can read orders for."
                : "A store alias is required. Stores you can read orders for: " + string.Join(", ", available) + ".");
        }

        if (store.Length > 100
            || (allowedStores.Count > 0 && !allowedStores.Contains(store, StringComparer.OrdinalIgnoreCase))
            || !_access.CanAccessStore(store))
        {
            throw new UnauthorizedAccessException("The current user has no access to the requested store.");
        }

        return store;
    }
}
