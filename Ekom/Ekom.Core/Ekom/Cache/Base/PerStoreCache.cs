using Ekom.Exceptions;
using Ekom.Interfaces;
using Ekom.Models;
using Ekom.Services;
using Ekom.Utilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace Ekom.Cache;

/// <summary>
/// Per store caching for entities of generic type TItem
/// Supports optional secondary indexes per store:
///  - Id (int) -> Key (Guid)
///  - Sku (string) -> Key (Guid)
///  - Route (string) -> Key (Guid)
/// Primary store remains: storeAlias -> (Key Guid -> TItem)
/// </summary>
abstract class PerStoreCache<TItem> : ICache, IClearableCache, IPerStoreCache, IPerStoreCache<TItem>, IPerStoreIndexedCache<TItem>
    where TItem : class
{
    protected readonly Configuration _config;
    protected readonly ILogger _logger;
    protected readonly IBaseCache<IStore> _storeCache;
    protected readonly IPerStoreFactory<TItem> _objFac;
    protected readonly IServiceProvider _serviceProvider;
    protected readonly IServiceScopeFactory _serviceScopeFactory;

    protected PerStoreCache(
        Configuration config,
        ILogger<IPerStoreCache<TItem>> logger,
        IBaseCache<IStore> storeCache,
        IPerStoreFactory<TItem> objFac,
        IServiceProvider serviceProvider)
    {
        _config = config;
        _logger = logger;
        _storeCache = storeCache;
        _objFac = objFac;
        _serviceProvider = serviceProvider;
        _serviceScopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();
    }

    /// <summary>
    /// Umbraco Node Alias
    /// </summary>
    public abstract string NodeAlias { get; }
    protected virtual string? StoreDisableFolderAlias => null;

    // -----------------------------
    // Primary per-store cache
    // -----------------------------

    /// <summary>
    /// Concurrent dictionaries per store: storeAlias -> (Key Guid -> TItem)
    /// </summary>
    public virtual ConcurrentDictionary<string, ConcurrentDictionary<Guid, TItem>> Cache =>
        _config.CacheRebuild.Get(this, nameof(Cache), static () => new ConcurrentDictionary<string, ConcurrentDictionary<Guid, TItem>>());

    /// <summary>
    /// Store cache indexer: returns the Key->Item dictionary for a store alias
    /// </summary>
    public ConcurrentDictionary<Guid, TItem> this[string storeAlias] => Cache[storeAlias];

    // -----------------------------
    // Optional secondary indexes
    // -----------------------------

    /// <summary>
    /// Opt-in Id index. Override to true for caches that support item.Id.
    /// </summary>
    protected virtual bool EnableIdIndex => false;

    /// <summary>
    /// Opt-in SKU index. Override to true for caches that support item.SKU.
    /// </summary>
    protected virtual bool EnableSkuIndex => false;

    /// <summary>
    /// Opt-in Route index. Override to true for caches that support route/urls.
    /// </summary>
    protected virtual bool EnableRouteIndex => false;

    /// <summary>
    /// Return the stable int Id for this item (only used if EnableIdIndex == true).
    /// </summary>
    protected virtual int GetId(TItem item) =>
        throw new NotSupportedException($"{GetType().Name} does not support Id indexing. Override EnableIdIndex/GetId.");

    /// <summary>
    /// Return the SKU for this item (only used if EnableSkuIndex == true).
    /// </summary>
    protected virtual string? GetSku(TItem item) => null;

    /// <summary>
    /// Return 0..N routes/urls for this item (only used if EnableRouteIndex == true).
    /// </summary>
    protected virtual IEnumerable<string> GetRoutes(TItem item) => Enumerable.Empty<string>();

    /// <summary>
    /// Normalize SKU before storing/looking up in SKU index.
    /// </summary>
    protected virtual string NormalizeSku(string sku) => sku.Trim();

    /// <summary>
    /// SKU comparer for dictionary (default case-insensitive).
    /// </summary>
    protected virtual StringComparer SkuComparer => StringComparer.OrdinalIgnoreCase;

    /// <summary>
    /// Normalize route before storing/looking up in Route index.
    /// Default behavior:
    ///  - Trim
    ///  - Remove query/hash
    ///  - Ensure leading slash
    ///  - Remove trailing slash (except "/")
    /// </summary>
    protected virtual string NormalizeRoute(string route)
    {
        if (string.IsNullOrWhiteSpace(route)) return string.Empty;

        var r = route.Trim();

        var cut = r.IndexOfAny(new[] { '?', '#' });
        if (cut >= 0)
            r = r.Substring(0, cut);

        if (!r.StartsWith("/"))
            r = "/" + r;

        if (r.Length > 1 && r.EndsWith("/"))
            r = r.TrimEnd('/');

        return r;
    }

    /// <summary>
    /// Route comparer for dictionary (default case-insensitive).
    /// </summary>
    protected virtual StringComparer RouteComparer => StringComparer.OrdinalIgnoreCase;

    /// <summary>
    /// storeAlias -> (Id -> Key)
    /// </summary>
    protected virtual ConcurrentDictionary<string, ConcurrentDictionary<int, Guid>> IdIndex =>
        _config.CacheRebuild.Get(this, nameof(IdIndex), static () => new ConcurrentDictionary<string, ConcurrentDictionary<int, Guid>>());

    /// <summary>
    /// storeAlias -> (Sku -> Key)
    /// </summary>
    protected virtual ConcurrentDictionary<string, ConcurrentDictionary<string, Guid>> SkuIndex =>
        _config.CacheRebuild.Get(this, nameof(SkuIndex), static () => new ConcurrentDictionary<string, ConcurrentDictionary<string, Guid>>());

    /// <summary>
    /// storeAlias -> (Route -> Key)
    /// </summary>
    protected virtual ConcurrentDictionary<string, ConcurrentDictionary<string, Guid>> RouteIndex =>
        _config.CacheRebuild.Get(this, nameof(RouteIndex), static () => new ConcurrentDictionary<string, ConcurrentDictionary<string, Guid>>());

    /// <summary>
    /// Key set for secondary indexes. These exist per product, group or category, so they are
    /// created small: a default ConcurrentDictionary costs about 1 KB before holding anything.
    /// </summary>
    protected static ConcurrentDictionary<Guid, byte> NewKeySet() => new(concurrencyLevel: 1, capacity: 4);

    private ConcurrentDictionary<Guid, TItem> GetStoreCache(string alias) =>
        Cache.GetOrAdd(alias, _ => new ConcurrentDictionary<Guid, TItem>());

    private ConcurrentDictionary<int, Guid> GetStoreIdIndex(string alias) =>
        IdIndex.GetOrAdd(alias, _ => new ConcurrentDictionary<int, Guid>());

    private ConcurrentDictionary<string, Guid> GetStoreSkuIndex(string alias) =>
        SkuIndex.GetOrAdd(alias, _ => new ConcurrentDictionary<string, Guid>(SkuComparer));

    private ConcurrentDictionary<string, Guid> GetStoreRouteIndex(string alias) =>
        RouteIndex.GetOrAdd(alias, _ => new ConcurrentDictionary<string, Guid>(RouteComparer));

    // -----------------------------
    // Fill
    // -----------------------------

    public virtual void FillCache() => FillCache(null);

    public virtual void FillCache(IStore? storeParam = null)
    {
        using var cacheUpdate = _config.CacheRebuild.Update();
        if (string.IsNullOrWhiteSpace(NodeAlias))
        {
            _logger.LogError("No NodeAlias, can not fill cache.");
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        _logger.LogDebug("Starting to fill per store cache for {NodeAlias}...", NodeAlias);

        int count = 0;

        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var nodeService = scope.ServiceProvider.GetRequiredService<INodeService>();

            List<UmbracoContent> results = nodeService.NodesByTypes(NodeAlias).ToList();
            IReadOnlyDictionary<int, IReadOnlyList<UmbracoContent>>? ancestorsByNodeId = null;

            if (!string.IsNullOrEmpty(StoreDisableFolderAlias))
            {
                ancestorsByNodeId = results.ToDictionary(
                    node => node.Id,
                    node => (IReadOnlyList<UmbracoContent>)nodeService.NodeAncestors(node.Id.ToString()).ToList());
            }

            _logger.LogInformation("Filling per store cache for {NodeAlias}... Nodes: {Count}", NodeAlias, results.Count);

            if (storeParam == null)
            {
                foreach (IStore store in _storeCache.Cache.Select(x => x.Value))
                    count += FillStoreCache(store, results, NodeAlias, ancestorsByNodeId);
            }
            else
            {
                count += FillStoreCache(storeParam, results, NodeAlias, ancestorsByNodeId);
            }
        }
        catch (Exception ex)
        {
            if (_config.CacheRebuild.IsRebuilding) throw;
            _logger.LogError(ex, "Filling per store cache failed for {NodeAlias}!", NodeAlias);
        }

        stopwatch.Stop();
        _logger.LogInformation(
            "Finished filling per store cache with {Count} items for {NodeAlias}. Time it took to fill: {Elapsed}",
            count,
            NodeAlias,
            stopwatch.Elapsed
        );
    }

    public virtual void ClearCache()
    {
        using var cacheUpdate = _config.CacheRebuild.Update();
        Cache.Clear();
        IdIndex.Clear();
        SkuIndex.Clear();
        RouteIndex.Clear();
    }

    /// <summary>
    /// Fill the given store's cache of TItem (and optional indexes).
    /// </summary>
    protected virtual int FillStoreCache(
        IStore store,
        List<UmbracoContent> results,
        string nodeAlias,
        IReadOnlyDictionary<int, IReadOnlyList<UmbracoContent>>? ancestorsByNodeId)
    {
        using var cacheUpdate = _config.CacheRebuild.Update();
        int count = 0;

        // Replace whole store cache (fast + consistent)
        var curStoreCache = Cache[store.Alias] = new ConcurrentDictionary<Guid, TItem>();

        ConcurrentDictionary<int, Guid>? curIdIndex = null;
        ConcurrentDictionary<string, Guid>? curSkuIndex = null;
        ConcurrentDictionary<string, Guid>? curRouteIndex = null;

        if (EnableIdIndex)
            curIdIndex = IdIndex[store.Alias] = new ConcurrentDictionary<int, Guid>();

        if (EnableSkuIndex)
            curSkuIndex = SkuIndex[store.Alias] = new ConcurrentDictionary<string, Guid>(SkuComparer);

        if (EnableRouteIndex)
            curRouteIndex = RouteIndex[store.Alias] = new ConcurrentDictionary<string, Guid>(RouteComparer);

        LoopTimer timer = new LoopTimer(results.Count, _logger, nodeAlias);

        foreach (UmbracoContent r in results)
        {
            timer.StartIteration();

            try
            {
                var isDisabled = ancestorsByNodeId != null
                    ? r.IsItemDisabled(store, ancestorsByNodeId[r.Id])
                    : r.IsItemDisabled(store);

                if (isDisabled)
                    continue;

                TItem? item = _objFac?.Create(r, store)
                              ?? (TItem)Activator.CreateInstance(typeof(TItem), r, store);

                if (item == null)
                    continue;

                count++;

                // Primary cache
                curStoreCache[r.Key] = item;

                // Optional Id index
                if (EnableIdIndex)
                {
                    var id = GetId(item);
                    curIdIndex![id] = r.Key;
                }

                // Optional SKU index
                if (EnableSkuIndex)
                {
                    var sku = GetSku(item);
                    if (!string.IsNullOrWhiteSpace(sku))
                        curSkuIndex![NormalizeSku(sku)] = r.Key;
                }

                // Optional Route index
                if (EnableRouteIndex)
                {
                    foreach (var route in GetRoutes(item))
                    {
                        if (string.IsNullOrWhiteSpace(route)) continue;

                        var norm = NormalizeRoute(route);
                        if (string.IsNullOrWhiteSpace(norm)) continue;

                        curRouteIndex![norm] = r.Key;
                    }
                }

                OnStoreCacheItemAdded(store, r.Key, item);
            }
            catch (MissingProductSlugException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Skipping product with missing slug. ProductId: {ProductId} UniqueId: {ProductKey} Store: {StoreAlias}",
                    r.Id,
                    r.Key,
                    store.Alias
                );
            }
            catch (Exception ex)
            {
                if (_config.CacheRebuild.IsRebuilding) throw;
                _logger.LogWarning(
                    ex,
                    "Error on adding item with id: {Id} in Store: {StoreAlias} to cache.",
                    r.Id,
                    store.Alias
                );
            }

            timer.EndIteration();
        }

        return count;
    }

    protected virtual void OnStoreCacheItemAdded(IStore store, Guid key, TItem item)
    {
    }

    // -----------------------------
    // Event updates
    // -----------------------------

    public virtual void AddOrReplaceFromCache(Guid key, Store store, TItem item)
    {
        using var cacheUpdate = _config.CacheRebuild.Update();
        var alias = store.Alias;

        var storeCache = GetStoreCache(alias);

        // If item already exists, remove stale index entries (Id/Sku/Routes might have changed)
        if (storeCache.TryGetValue(key, out var old))
        {
            if (EnableIdIndex)
                GetStoreIdIndex(alias).TryRemove(GetId(old), out _);

            if (EnableSkuIndex)
            {
                var oldSku = GetSku(old);
                if (!string.IsNullOrWhiteSpace(oldSku))
                    GetStoreSkuIndex(alias).TryRemove(NormalizeSku(oldSku), out _);
            }

            if (EnableRouteIndex)
            {
                foreach (var oldRoute in GetRoutes(old))
                {
                    if (string.IsNullOrWhiteSpace(oldRoute)) continue;
                    GetStoreRouteIndex(alias).TryRemove(NormalizeRoute(oldRoute), out _);
                }
            }
        }

        storeCache[key] = item;

        if (EnableIdIndex)
            GetStoreIdIndex(alias)[GetId(item)] = key;

        if (EnableSkuIndex)
        {
            var sku = GetSku(item);
            if (!string.IsNullOrWhiteSpace(sku))
                GetStoreSkuIndex(alias)[NormalizeSku(sku)] = key;
        }

        if (EnableRouteIndex)
        {
            var routeIdx = GetStoreRouteIndex(alias);

            foreach (var route in GetRoutes(item))
            {
                if (string.IsNullOrWhiteSpace(route)) continue;

                var norm = NormalizeRoute(route);
                if (string.IsNullOrWhiteSpace(norm)) continue;

                routeIdx[norm] = key;
            }
        }
    }

    public virtual bool RemoveItemFromCache(IStore store, Guid key)
        => RemoveItemFromCacheCore(store, key);

    protected bool RemoveItemFromCacheCore(IStore store, Guid key)
    {
        using var cacheUpdate = _config.CacheRebuild.Update();
        var alias = store.Alias;

        if (!GetStoreCache(alias).TryRemove(key, out var item))
            return false;

        if (EnableIdIndex)
            GetStoreIdIndex(alias).TryRemove(GetId(item), out _);

        if (EnableSkuIndex)
        {
            var sku = GetSku(item);
            if (!string.IsNullOrWhiteSpace(sku))
                GetStoreSkuIndex(alias).TryRemove(NormalizeSku(sku), out _);
        }

        if (EnableRouteIndex)
        {
            foreach (var route in GetRoutes(item))
            {
                if (string.IsNullOrWhiteSpace(route)) continue;
                GetStoreRouteIndex(alias).TryRemove(NormalizeRoute(route), out _);
            }
        }

        return true;
    }

    public void AddOrReplaceFromAllCaches(UmbracoContent node)
    {
        using var cacheUpdate = _config.CacheRebuild.Update();
        using var scope = _serviceScopeFactory.CreateScope();
        var nodeService = scope.ServiceProvider.GetRequiredService<INodeService>();

        IEnumerable<UmbracoContent> ancestors = nodeService.NodeAncestors(node.Id.ToString());

        foreach (KeyValuePair<Guid, IStore> store in _storeCache.Cache)
        {
            var alias = store.Value.Alias;

            try
            {
                bool isDisabled = node.IsItemDisabled(store.Value, ancestors);

                if (isDisabled)
                {
                    RemoveItemFromCache(store.Value, node.Key);
                    continue;
                }

                TItem? item = _objFac?.Create(node, store.Value)
                             ?? (TItem)Activator.CreateInstance(typeof(TItem), node, store.Value);

                if (item != null)
                    AddOrReplaceFromCache(node.Key, (Store)store.Value, item);
            }
            catch (Exception ex)
            {
                if (_config.CacheRebuild.IsRebuilding) throw;
                _logger.LogWarning(
                    ex,
                    "Error on adding item with id: {Id} in Store: {StoreAlias}",
                    node.Id,
                    alias
                );
            }
        }
    }

    public void RemoveItemFromAllCaches(Guid key)
    {
        using var cacheUpdate = _config.CacheRebuild.Update();
        foreach (KeyValuePair<Guid, IStore> store in _storeCache.Cache)
            RemoveItemFromCache(store.Value, key);
    }

    // -----------------------------
    // ICache implementation
    // -----------------------------

    public virtual void AddReplace(UmbracoContent node) => AddOrReplaceFromAllCaches(node);

    public virtual void Remove(Guid id) => RemoveItemFromAllCaches(id);

    public virtual void RemoveDescendants(int id)
    {
        using var cacheUpdate = _config.CacheRebuild.Update();
        foreach (var store in _storeCache.Cache.Values)
        {
            if (!Cache.TryGetValue(store.Alias, out var storeCache))
            {
                continue;
            }

            var keys = storeCache
                .Where(item => item.Value is INodeEntity node && IsDescendantOf(node, id))
                .Select(item => item.Key)
                .ToList();

            RemoveItemsFromCache(store, keys);
        }
    }

    protected virtual void RemoveItemsFromCache(IStore store, IReadOnlyCollection<Guid> keys)
    {
        using var cacheUpdate = _config.CacheRebuild.Update();
        foreach (var key in keys)
        {
            RemoveItemFromCacheCore(store, key);
        }
    }

    private static bool IsDescendantOf(INodeEntity node, int ancestorId)
        => node.Id != ancestorId
            && node.PathArray.Any(pathId => int.TryParse(pathId, out var id) && id == ancestorId);

    // -----------------------------
    // Lookups (O(1) when enabled)
    // -----------------------------

    public bool TryGetByKey(string storeAlias, Guid key, out TItem? item)
    {
        using var cacheRead = _config.CacheRebuild.Read();
        item = null;
        return Cache.TryGetValue(storeAlias, out var d) && d.TryGetValue(key, out item);
    }

    public bool TryGetById(string storeAlias, int id, out TItem? item)
    {
        using var cacheRead = _config.CacheRebuild.Read();
        item = null;
        if (!EnableIdIndex) return false;

        return IdIndex.TryGetValue(storeAlias, out var idx)
            && idx.TryGetValue(id, out var key)
            && Cache.TryGetValue(storeAlias, out var d)
            && d.TryGetValue(key, out item);
    }

    public bool TryGetBySku(string storeAlias, string sku, out TItem? item)
    {
        using var cacheRead = _config.CacheRebuild.Read();
        item = null;
        if (!EnableSkuIndex || string.IsNullOrWhiteSpace(sku)) return false;

        var norm = NormalizeSku(sku);

        return SkuIndex.TryGetValue(storeAlias, out var idx)
            && idx.TryGetValue(norm, out var key)
            && Cache.TryGetValue(storeAlias, out var d)
            && d.TryGetValue(key, out item);
    }

    public bool TryGetByRoute(string storeAlias, string route, out TItem? item)
    {
        using var cacheRead = _config.CacheRebuild.Read();
        item = null;
        if (!EnableRouteIndex || string.IsNullOrWhiteSpace(route)) return false;

        var norm = NormalizeRoute(route);

        return RouteIndex.TryGetValue(storeAlias, out var idx)
            && idx.TryGetValue(norm, out var key)
            && Cache.TryGetValue(storeAlias, out var d)
            && d.TryGetValue(key, out item);
    }
}
