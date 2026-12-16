#if UMBRACO_19
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Querying;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Core.Search.Querying.Sorting;
using static Umbraco.Cms.Core.Constants.Search;

namespace Ekom.Umb.Services;

// Run two disjoint searches so exact identifiers are first even across page boundaries.
// The provider retains responsibility for text analysis and relevance within the second set.
internal static class CatalogSearch
{
    internal static async Task<SearchResult> SearchAsync(ISearcher searcher, string indexAlias, string query,
        IReadOnlyCollection<Filter> filters, string? culture, AccessContext? accessContext, int skip, int take,
        CancellationToken cancellationToken, IEnumerable<Sorter>? sorters = null)
    {
        var text = CatalogContentIndexer.Normalize(query);
        var term = query.Trim();
        if (term.Length == 0 || term.Any(char.IsWhiteSpace))
            return await SearchTextAsync(filters, skip, take).ConfigureAwait(false);

        var identifier = new KeywordFilter(CatalogContentIndexer.Identifier, [CatalogContentIndexer.IdentifierKey(term)], false);
        var exact = await searcher.SearchAsync(indexAlias, filters: [.. filters, identifier],
            sorters: indexAlias == IndexAliases.DraftContent
                ? [new IntegerSorter(CatalogContentIndexer.Published, Direction.Descending)] : null,
            culture: culture, accessContext: accessContext, skip: skip, take: take,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (text.Length == 0) return exact;
        var first = exact.Documents.ToArray();
        // Examine reports zero total for take=0. Ask for one hit when exact matches
        // fill the page, then drop that hit while retaining the real total.
        var available = take - first.Length;
        var remaining = await SearchTextAsync(exact.Total == 0 ? filters : [.. filters, identifier with { Negate = true }],
            (int)Math.Max(0, skip - exact.Total), Math.Max(1, available)).ConfigureAwait(false);
        return remaining with { Total = exact.Total + remaining.Total, Documents = first.Concat(remaining.Documents.Take(available)) };

        Task<SearchResult> SearchTextAsync(IEnumerable<Filter> scope, int offset, int size) =>
            searcher.SearchAsync(indexAlias, query: text, filters: scope, sorters: sorters,
                culture: culture, accessContext: accessContext, skip: offset, take: size,
                cancellationToken: cancellationToken);
    }
}
#endif
