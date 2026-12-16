#if UMBRACO_19
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Search.Querying;
using Umbraco.Cms.Core.Search.Querying.Faceting;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Core.Search.Querying.Sorting;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;
using static Umbraco.Cms.Core.Constants.Search;

namespace Ekom.Umb.Services;

internal sealed class CatalogSearchRegistration : ICollectionBuilder
{
    public void RegisterWith(IServiceCollection services)
    {
        services.AddTransient<IContentIndexer, CatalogContentIndexer>();
        if (services.Any(d => d.ServiceType == typeof(IDistributedContentIndexRebuilder)))
            services.AddRecurringBackgroundJob<CatalogIndexUpgrade>();

        // Only customize the built-in backoffice entity service. Leave custom services,
        // the global resolver and direct-child collection queries alone.
        var stock = services.LastOrDefault(d => d.ServiceType == typeof(IIndexedEntitySearchService) && !d.IsKeyedService);
        if (stock?.ImplementationType != typeof(IndexedEntitySearchService)) return;

        services[services.IndexOf(stock)] = ServiceDescriptor.Describe(typeof(IIndexedEntitySearchService),
            provider => ActivatorUtilities.CreateInstance<IndexedEntitySearchService>(provider,
                ActivatorUtilities.CreateInstance<CatalogPickerSearchResolver>(provider)), stock.Lifetime);
    }
}

internal sealed class CatalogPickerSearchResolver(
    ISearcherResolver inner, IEntityService entities, IContentTypeService types) : ISearcherResolver
{
    public ISearcher? GetSearcher(string indexAlias)
    {
        var searcher = inner.GetSearcher(indexAlias);
        return indexAlias == IndexAliases.DraftContent && searcher != null
            ? new PickerSearcher(searcher, entities, types)
            : searcher;
    }

    private sealed class PickerSearcher(ISearcher inner, IEntityService entities, IContentTypeService types) : ISearcher
    {
        public Task<SearchResult> SearchAsync(string indexAlias, string? query = null,
            IEnumerable<Filter>? filters = null, IEnumerable<Facet>? facets = null,
            IEnumerable<Sorter>? sorters = null, string? culture = null, string? segment = null,
            AccessContext? accessContext = null, int skip = 0, int take = 10,
            int maxSuggestions = 0, CancellationToken cancellationToken = default)
        {
            var scope = filters?.ToArray() ?? [];
            if (facets == null && segment == null && maxSuggestions == 0 && TryScopeCatalog(ref scope))
            {
                // Umbraco has already converted a GUID query to an Id filter.
                if (!string.IsNullOrWhiteSpace(query))
                    return CatalogSearch.SearchAsync(inner, indexAlias, query, scope, culture, accessContext,
                        skip, take, cancellationToken, sorters);
            }
            return inner.SearchAsync(indexAlias, query, scope, facets, sorters, culture, segment,
                accessContext, skip, take, maxSuggestions, cancellationToken);
        }

        private bool TryScopeCatalog(ref Filter[] scope)
        {
            var allowed = scope.OfType<KeywordFilter>().FirstOrDefault(f =>
                f.FieldName == FieldNames.ContentTypeId && !f.Negate);
            if (allowed == null || allowed.Values.Length == 0 ||
                !allowed.Values.All(value => Guid.TryParse(value, out var key) &&
                    CatalogContentIndexer.IsCatalogItem(types.Get(key)?.Alias)))
                return false;

            // The global catalog tabs search across roots. Keep Umbraco's type, start node
            // and recycle bin filters intact. Only rooted pickers need a path rewrite.
            var parentIndex = Array.FindIndex(scope, f => f.FieldName == FieldNames.ParentId);
            if (parentIndex < 0) return true;
            if (scope[parentIndex] is not KeywordFilter { Negate: false, Values.Length: 1 } parent ||
                !Guid.TryParse(parent.Values[0], out var root) ||
                entities.Get(root, UmbracoObjectTypes.Document) is not IContentEntitySlim node ||
                (node.ContentTypeAlias != "ekmCatalog" && !CatalogContentIndexer.IsCatalogItem(node.ContentTypeAlias)))
                return false;

            // PathIds includes the document itself. Never offer the starting node as its own descendant.
            scope[parentIndex] = parent with { FieldName = FieldNames.PathIds };
            scope = [.. scope, new KeywordFilter(FieldNames.Id, parent.Values, true)];
            return true;
        }
    }
}
#endif
