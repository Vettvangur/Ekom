#if UMBRACO_19
using Ekom.Models;
using Ekom.Services;
using Ekom.Utilities;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Querying;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Extensions;
using UmbracoSearchConstants = Umbraco.Cms.Core.Constants.Search;

namespace Ekom.Umb.Services;

/// <summary>
/// Catalog search for Umbraco 19, where the legacy Examine indexes were replaced by the
/// provider based search abstraction. Relevance, analysis and matching are decided by the
/// registered search provider, so per-field boosts, fuzzy and wildcard settings on
/// <see cref="ProductQueryBase.SearchFields"/> do not apply here.
/// </summary>
internal sealed class CatalogSearchService : ICatalogSearchService, IProductMatchSearch
{
    // Mirrors the legacy Examine default, used when a request carries no page size.
    private const int DefaultMaxResults = 500;

    private readonly ILogger<CatalogSearchService> _logger;
    private readonly ISearcherResolver _searcherResolver;
    private readonly IPublishedContentCache _publishedContentCache;
    private readonly IVariationContextAccessor _variationContextAccessor;
    private readonly IContentTypeService _contentTypeService;
    private readonly IIdKeyMap _idKeyMap;
    private readonly IDocumentNavigationQueryService _navigation;
    private readonly Configuration _config;
    private readonly CatalogProductMatchCache? _matches;
    private readonly CatalogExamineReader? _reader;

    public CatalogSearchService(
        ILogger<CatalogSearchService> logger,
        ISearcherResolver searcherResolver,
        IPublishedContentCache publishedContentCache,
        IVariationContextAccessor variationContextAccessor,
        IContentTypeService contentTypeService,
        IIdKeyMap idKeyMap,
        IDocumentNavigationQueryService navigation,
        Configuration config,
        CatalogProductMatchCache? matches = null,
        CatalogExamineReader? reader = null)
    {
        _logger = logger;
        _searcherResolver = searcherResolver;
        _publishedContentCache = publishedContentCache;
        _variationContextAccessor = variationContextAccessor;
        _contentTypeService = contentTypeService;
        _idKeyMap = idKeyMap;
        _navigation = navigation;
        _config = config;
        _matches = matches;
        _reader = reader;
    }

    public async Task<(IEnumerable<SearchResultEntity> Results, long Total)> PublicQueryAsync(
        SearchRequest req,
        CancellationToken ct = default)
    {
        var (content, total) = await SearchAsync(req, ct).ConfigureAwait(false);
        var results = new List<SearchResultEntity>(content.Count);

        for (var i = 0; i < content.Count; i++)
        {
            var item = content[i];
            results.Add(new SearchResultEntity
            {
                Name = item.Name,
                Id = item.Id,
                Key = item.Key,
                Score = total - i,
                Path = item.Path,
                DocType = item.ContentType.Alias,
                ParentName = item.Parent()?.Name ?? string.Empty,
                ParentId = item.ContentType.Alias is "ekmVariant" or "ekmProductVariant"
                    ? VariantProduct(item.Key)?.Id ?? item.Id
                    : item.Id,
                SKU = item.HasProperty("sku") ? item.Value<string>("sku") ?? string.Empty : string.Empty,
                Url = item.Url(),
            });
        }

        return (results, total);
    }

    public async Task<(IEnumerable<SearchResultEntity> Results, long Total)> InternalQueryAsync(
        SearchRequest req,
        CancellationToken ct = default)
    {
        var (content, total) = await SearchAsync(req, ct).ConfigureAwait(false);
        var results = new List<SearchResultEntity>(content.Count);

        for (var i = 0; i < content.Count; i++)
        {
            var item = content[i];
            var parentId = item.Parent()?.Id ?? -1;

            // Root level nodes are never catalog items, matching the legacy behaviour.
            if (parentId == -1)
            {
                continue;
            }

            results.Add(new SearchResultEntity
            {
                DocType = item.ContentType.Alias,
                Name = item.Name,
                Id = item.Id,
                Key = item.Key,
                Score = total - i,
                Path = item.Path,
                SKU = item.HasProperty("sku") ? item.Value<string>("sku") ?? string.Empty : string.Empty,
                ParentId = parentId,
            });
        }

        return (results, total);
    }

    public async Task<(IEnumerable<int> Ids, long Total)> ProductQueryAsync(
        SearchRequest req,
        CancellationToken ct = default)
    {
        if (req == null || !UsesProductPaging(req))
        {
            var (content, total) = await SearchAsync(req, ct).ConfigureAwait(false);
            return (content.Select(item => item.Id), total);
        }

        var matches = await GetProductMatchesAsync(req, ct).ConfigureAwait(false);
        if (matches == null) return (Array.Empty<int>(), 0);

        // SearchRequest.Page is the existing zero-based result offset.
        var take = req.PageSize is > 0 ? req.PageSize.Value : DefaultMaxResults;
        return (matches.Skip(Math.Max(0, req.Page ?? 0)).Take(take), matches.Count);
    }

    public bool UsesProductPaging(SearchRequest request) =>
        ResolveIndexAlias(request.ExamineIndex) == UmbracoSearchConstants.IndexAliases.PublishedContent;

    public async Task<IReadOnlyList<int>?> GetProductMatchesAsync(SearchRequest request, CancellationToken ct)
    {
        if (!UsesProductPaging(request))
        {
            var ids = new List<int>();
            var take = request.PageSize is > 0 ? request.PageSize.Value : DefaultMaxResults;
            var count = await CollectAsync(request, Math.Max(0, request.Page ?? 0), take, false,
                item => ids.Add(item.Id), ct).ConfigureAwait(false);
            return count.HasValue ? ids : null;
        }

        if (_matches == null) return await LoadProductIdsAsync(request, ct).ConfigureAwait(false);
        return await _matches.GetAsync(request, _variationContextAccessor.VariationContext?.Culture,
            () => LoadProductIdsAsync(request, ct), ct).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<int>?> LoadProductIdsAsync(SearchRequest request, CancellationToken ct)
    {
        var ids = new List<int>();
        var seen = new HashSet<int>();
        var total = await CollectAsync(request, 0, DefaultMaxResults, true, item =>
        {
            var product = item.ContentType?.Alias is "ekmProductVariant" or "ekmVariant"
                ? VariantProduct(item.Key)
                : item;
            if (product?.ContentType?.Alias == "ekmProduct" && seen.Add(product.Id))
                ids.Add(product.Id);
        }, ct).ConfigureAwait(false);

        return total.HasValue ? ids : null;
    }

    private IPublishedContent? VariantProduct(Guid variant)
    {
        if (!_navigation.TryGetParentKey(variant, out var group) || group == null ||
            !_navigation.TryGetParentKey(group.Value, out var key) || key == null)
            return null;

        var product = _publishedContentCache.GetById(key.Value);
        return product?.ContentType.Alias == "ekmProduct" ? product : null;
    }

    private async Task<(IReadOnlyList<IPublishedContent> Content, long Total)> SearchAsync(
        SearchRequest? req, CancellationToken ct)
    {
        var content = new List<IPublishedContent>();
        var take = req?.PageSize is > 0 ? req.PageSize.Value : DefaultMaxResults;
        var skip = Math.Max(0, req?.Page ?? 0);
        var total = await CollectAsync(req, skip, take, false, content.Add, ct).ConfigureAwait(false);
        return total.HasValue ? (content, total.Value) : (Array.Empty<IPublishedContent>(), 0);
    }

    // Consume bounded batches in relevance order. Only product searches need every match
    // to count distinct owners across pages. Never expose a partial page on provider failure.
    private async Task<long?> CollectAsync(SearchRequest? req, int skip, int take, bool allMatches,
        Action<IPublishedContent> collect, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (req == null || string.IsNullOrWhiteSpace(req.SearchQuery)) return 0;

        var indexAlias = ResolveIndexAlias(req.ExamineIndex);
        try
        {
            var searcher = _searcherResolver.GetSearcher(indexAlias);
            if (searcher == null)
            {
                _logger.LogWarning("No searcher is registered for the search index. Index: {Index}", indexAlias);
                return null;
            }

            var query = BuildQuery(req.SearchQuery);
            if (string.IsNullOrWhiteSpace(query) || !TryBuildFilters(req, indexAlias, out var filters))
                return 0;

            var culture = _variationContextAccessor.VariationContext?.Culture;
            var useCatalogRanking = indexAlias == UmbracoSearchConstants.IndexAliases.PublishedContent
                && req.NodeTypeAlias is { Length: > 0 } && req.NodeTypeAlias.All(CatalogContentIndexer.IsCatalogItem);
            if (allMatches)
                return await CatalogProductMatches.CollectAsync(searcher, req.SearchQuery, useCatalogRanking,
                    filters, culture, Collect, ct, _reader).ConfigureAwait(false);

            var result = useCatalogRanking
                ? await CatalogSearch.SearchAsync(searcher, indexAlias, req.SearchQuery, filters, culture,
                    AccessContext.BypassProtection(), skip, take, ct).ConfigureAwait(false)
                : await searcher.SearchAsync(
                    indexAlias,
                    query: query,
                    filters: filters,
                    culture: string.IsNullOrWhiteSpace(culture) ? null : culture,
                    accessContext: AccessContext.BypassProtection(),
                    skip: skip,
                    take: take,
                    cancellationToken: ct)
                .ConfigureAwait(false);

            ct.ThrowIfCancellationRequested();
            foreach (var document in result.Documents)
            {
                ct.ThrowIfCancellationRequested();
                if (document.ObjectType == UmbracoObjectTypes.Document) Collect(document.Id);
            }
            return result.Total;

            void Collect(Guid key)
            {
                if (_publishedContentCache.GetById(key) is { } item) collect(item);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to query search service. Index: {Index}", indexAlias);
            return null;
        }
    }

    private string ResolveIndexAlias(string? requestedIndex)
    {
        var alias = string.IsNullOrWhiteSpace(requestedIndex) ? _config.ExamineSearchIndex : requestedIndex;

        // "ExternalIndex" is the Ekom default from the legacy Examine setup and no longer exists.
        return string.IsNullOrWhiteSpace(alias) || alias.Equals("ExternalIndex", StringComparison.OrdinalIgnoreCase)
            ? UmbracoSearchConstants.IndexAliases.PublishedContent
            : alias;
    }

    private static string BuildQuery(string searchQuery)
    {
        // Stop words are left to the search provider's own text analysis.
        return SearchHelper.RemoveDiacritics(searchQuery).Trim();
    }

    private bool TryBuildFilters(SearchRequest req, string indexAlias, out List<Filter> filters)
    {
        filters = [];

        if (req.NodeTypeAlias?.Length > 0)
        {
            var contentTypeKeys = new List<string>(req.NodeTypeAlias.Length);
            foreach (var alias in req.NodeTypeAlias)
            {
                var contentType = string.IsNullOrWhiteSpace(alias) ? null : _contentTypeService.Get(alias);
                // Older callers use ekmVariant. Current Ekom installs ekmProductVariant.
                if (alias == "ekmVariant" && indexAlias == UmbracoSearchConstants.IndexAliases.PublishedContent)
                    contentType ??= _contentTypeService.Get("ekmProductVariant");
                if (contentType != null)
                {
                    contentTypeKeys.Add(contentType.Key.ToString("D"));
                }
            }

            // None of the requested document types exist, so nothing can match.
            if (contentTypeKeys.Count == 0)
            {
                return false;
            }

            filters.Add(new KeywordFilter(UmbracoSearchConstants.FieldNames.ContentTypeId, contentTypeKeys.ToArray(), false));
        }

        if (!string.IsNullOrWhiteSpace(req.SearchNodeById))
        {
            if (!TryResolveDocumentKey(req.SearchNodeById, out var ancestorKey))
            {
                return false;
            }

            filters.Add(new KeywordFilter(UmbracoSearchConstants.FieldNames.PathIds, [ancestorKey.ToString("D")], false));
        }

        return true;
    }

    private bool TryResolveDocumentKey(string value, out Guid key)
    {
        if (Guid.TryParse(value, out key))
        {
            return true;
        }

        if (int.TryParse(value, out var id))
        {
            var attempt = _idKeyMap.GetKeyForId(id, UmbracoObjectTypes.Document);
            if (attempt.Success)
            {
                key = attempt.Result;
                return true;
            }
        }

        key = Guid.Empty;
        return false;
    }
}
#endif
