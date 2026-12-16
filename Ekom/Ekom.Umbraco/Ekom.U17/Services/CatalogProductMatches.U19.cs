#if UMBRACO_19
using Ekom.Utilities;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Querying;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using static Umbraco.Cms.Core.Constants.Search;

namespace Ekom.Umb.Services;

// Read a complete set of published matches for product-level paging. The provider owns
// relevance. Keep its ranked window first, then recover hits past an offset limit.
internal static class CatalogProductMatches
{
    internal const string Partition = "Ekom_SearchPartition";
    private const int Levels = 12;
    private const int MaxPartitions = 1 << Levels;
    private const int Window = 10_000;

    // A document has one keyword at each depth of a binary tree. Distribute consecutive
    // Umbraco IDs evenly, with stable keys across processes, cultures and rebuilds.
    internal static string[] PartitionKeys(int id)
    {
        var hash = unchecked((uint)id * 2654435761u);
        var keys = new string[Levels];
        for (var level = 1; level <= keys.Length; level++)
            keys[level - 1] = Key((1 << level) + (int)(hash >> (32 - level)));
        return keys;
    }

    private static string Key(int node) => $"p{node}";

    internal static async Task<long> CollectAsync(ISearcher searcher, string query, bool rankIdentifiers,
        IReadOnlyCollection<Filter> filters, string? culture, Action<Guid> collect, CancellationToken ct,
        CatalogExamineReader? reader = null)
    {
        long exact = 0;
        var text = rankIdentifiers
            ? CatalogContentIndexer.Normalize(query)
            : SearchHelper.RemoveDiacritics(query).Trim();
        var term = query.Trim();
        if (rankIdentifiers && !term.Any(char.IsWhiteSpace))
        {
            var identifier = new KeywordFilter(CatalogContentIndexer.Identifier, [CatalogContentIndexer.IdentifierKey(term)], false);
            exact = await ReadAsync(null, [.. filters, identifier], 64).ConfigureAwait(false);
            if (exact > 0) filters = [.. filters, identifier with { Negate = true }];
        }

        if (text.Length == 0) return exact;
        return exact + await ReadAsync(text, filters, 1024).ConfigureAwait(false);

        async Task<long> ReadAsync(string? value, IReadOnlyCollection<Filter> scope, int take)
        {
            var skip = 0;
            long? expected = null;
            HashSet<Guid>? ranked = null;
            while (true)
            {
                var result = await SearchAsync(scope, skip, take).ConfigureAwait(false);
                // Beyond its offset window Examine can return zero for Total as well.
                if (expected == null)
                {
                    expected = result.Total;
                    if (expected > Window) ranked = new HashSet<Guid>(Window);
                }
                var count = Visit(result.Documents, ranked);
                if ((long)skip + count >= expected.Value) return expected.Value;
                if (count == 0)
                {
                    // Examine stops returning documents after 10,000, even when Total is larger.
                    // Only split if the provider actually stopped. Other providers can page normally.
                    if (skip == 0) throw new InvalidOperationException("Search returned no documents for a nonempty result.");
                    var partitions = 2;
                    while (partitions < MaxPartitions && (long)partitions * Window < expected.Value)
                        partitions *= 2;

                    long recovered = 0;
                    for (var i = partitions; i < 2 * partitions; i++)
                        recovered += await ReadPartitionAsync(i).ConfigureAwait(false);

                    if (recovered != expected.Value || ranked?.Count > 0)
                        throw new InvalidOperationException("Incomplete catalog partitions. Check the published search index.");
                    return recovered;
                }

                skip = checked(skip + count);
                take = (int)Math.Min(expected.Value - skip, Window);
            }

            async Task<long> ReadPartitionAsync(int node)
            {
                var result = await SearchAsync([.. scope, new KeywordFilter(Partition, [Key(node)], false)], 0, Window)
                    .ConfigureAwait(false);
                var docs = result.Documents as IReadOnlyCollection<Document> ?? result.Documents.ToArray();
                if (docs.Count == result.Total)
                {
                    Visit(docs, ranked, recovering: true);
                    return result.Total;
                }
                if (node >= MaxPartitions)
                    throw new InvalidOperationException("A catalog partition exceeds the search provider's result window.");

                return await ReadPartitionAsync(node * 2).ConfigureAwait(false)
                    + await ReadPartitionAsync(node * 2 + 1).ConfigureAwait(false);
            }

            async Task<SearchResult> SearchAsync(IReadOnlyCollection<Filter> constraints, int offset, int size)
            {
                ct.ThrowIfCancellationRequested();
                // Only optimize follow-up batches of known large, catalog-only searches.
                // Keep the provider's first page and normal offset-limit handling.
                if (reader != null && rankIdentifiers && expected.HasValue && offset < Window && size > 1024)
                {
                    var batch = await reader.TryReadAsync(searcher, value, constraints, culture,
                        offset, Math.Min(size, Window - offset), expected.Value, ct).ConfigureAwait(false);
                    if (batch != null) return batch;
                }
                return await searcher.SearchAsync(IndexAliases.PublishedContent, value, constraints, culture: culture,
                    accessContext: AccessContext.BypassProtection(), skip: offset, take: size, cancellationToken: ct)
                    .ConfigureAwait(false);
            }
        }

        int Visit(IEnumerable<Document> documents, HashSet<Guid>? ranked, bool recovering = false)
        {
            ct.ThrowIfCancellationRequested();
            var count = 0;
            foreach (var document in documents)
            {
                ct.ThrowIfCancellationRequested();
                count++;
                if (document.ObjectType != UmbracoObjectTypes.Document) continue;
                // Recovery revisits the ranked window. Avoid a second published-content
                // lookup (and parent traversal for variants) for those documents.
                if (ranked != null)
                {
                    if (recovering && ranked.Remove(document.Id)) continue;
                    if (!recovering && ranked.Count < Window) ranked.Add(document.Id);
                }
                collect(document.Id);
            }
            return count;
        }
    }
}
#endif
