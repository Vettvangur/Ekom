#if UMBRACO_19
using Ekom.Models;
using Ekom.Utilities;
using Microsoft.Extensions.Caching.Memory;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Web;
using static Umbraco.Cms.Core.Constants.Search;

namespace Ekom.Umb.Services;

// Reuse only ranked, published IDs. Store visibility, product filters, pricing and events
// are evaluated on every request after this step. Never cache a failed or partial search.
internal sealed class CatalogProductMatchCache(IUmbracoContextAccessor? contexts = null) : IDisposable
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = 1_000_000 });
    private readonly SemaphoreSlim[] _gates = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
    private long _generation;

    internal async Task<IReadOnlyList<int>?> GetAsync(SearchRequest request, string? culture,
        Func<Task<IReadOnlyList<int>?>> load, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (request.SearchQuery is not { Length: > 0 and <= SearchRequestGuard.MaxPublicSearchQueryLength }
            || request.NodeTypeAlias is not { Length: > 0 and <= 5 } types
            || !types.All(CatalogContentIndexer.IsCatalogItem)
            || request.SearchNodeById?.Length > 64 || request.StoreAlias?.Length > 100
            || (contexts != null && contexts.TryGetUmbracoContext(out var context) && context.InPreviewMode))
            return await load().ConfigureAwait(false);

        var generation = Interlocked.Read(ref _generation);
        var key = (request.SearchQuery.Trim(), culture, request.SearchNodeById, request.StoreAlias,
            string.Join(",", types), generation);
        if (_cache.TryGetValue(key, out int[]? hit)) return hit;

        // Concurrent page requests can share a scan without sharing the caller's cancellation.
        var gate = _gates[(uint)key.GetHashCode() % _gates.Length];
        await gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (generation == Interlocked.Read(ref _generation) && _cache.TryGetValue(key, out hit)) return hit;
            var matches = await load().ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            if (matches is { Count: >= 128 and <= 250_000 } && generation == Interlocked.Read(ref _generation))
            {
                _cache.Set(key, matches.ToArray(), new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30),
                    Size = matches.Count,
                });
            }
            return matches;
        }
        finally
        {
            gate.Release();
        }
    }

    internal void Invalidate()
    {
        // The generation protects against in-flight scans. Clear old entries immediately
        // so repeated publishes cannot consume the ID budget until their TTL elapses.
        Interlocked.Increment(ref _generation);
        if (_cache.Count > 0) _cache.Clear();
    }

    public void Dispose()
    {
        _cache.Dispose();
        foreach (var gate in _gates) gate.Dispose();
    }
}

internal sealed class CatalogProductMatchInvalidator(CatalogProductMatchCache cache) :
    INotificationHandler<ContentCacheRefresherNotification>,
    INotificationHandler<ContentIndexingNotification>,
    INotificationHandler<IndexRebuildStartingNotification>,
    INotificationHandler<IndexRebuildCompletedNotification>
{
    public void Handle(ContentCacheRefresherNotification notification) => cache.Invalidate();
    public void Handle(ContentIndexingNotification notification) => Invalidate(notification.IndexAlias);
    public void Handle(IndexRebuildStartingNotification notification) => Invalidate(notification.IndexAlias);
    public void Handle(IndexRebuildCompletedNotification notification) => Invalidate(notification.IndexAlias);

    private void Invalidate(string alias)
    {
        if (alias == IndexAliases.PublishedContent) cache.Invalidate();
    }
}
#endif
