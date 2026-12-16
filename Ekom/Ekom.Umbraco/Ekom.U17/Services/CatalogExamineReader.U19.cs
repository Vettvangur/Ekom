#if UMBRACO_19
using Examine;
using Examine.Lucene.Providers;
using Examine.Lucene.Search;
using Examine.Search;
using Lucene.Net.Index;
using Lucene.Net.Search;
using Lucene.Net.Util;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Buffers.Text;
using System.Diagnostics.CodeAnalysis;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Querying;
using static Umbraco.Cms.Core.Constants.Search;
using Filter = Umbraco.Cms.Core.Search.Querying.Filtering.Filter;
using ISearcher = Umbraco.Cms.Core.Search.ISearcher;
using SearchResult = Umbraco.Cms.Core.Search.Querying.SearchResult;

namespace Ekom.Umb.Services;

// The standard Examine provider materializes stored fields, dictionaries and strings for
// every hit. For large published product batches we only need the ordered document keys.
internal sealed class CatalogExamineReader(IServiceProvider services, ILogger<CatalogExamineReader> logger)
{
    // Reference the Lucene library only. Installing Ekom must not register an Umbraco
    // search provider or bypass a site's own searcher, decorator or custom filter logic.
    private const string Provider = "Umbraco.Cms.Search.Provider.Examine.Services.Searcher";

    internal async Task<SearchResult?> TryReadAsync(ISearcher searcher, string? value, IEnumerable<Filter> filters,
        string? culture, int skip, int take, long total, CancellationToken ct)
    {
        var type = searcher.GetType();
        if (type.FullName != Provider || type.Assembly.GetName().Name != "Umbraco.Cms.Search.Provider.Examine"
            || services.GetService<IExamineManager>() is not { } manager)
            return null;

        try
        {
            // Let Umbraco build the entire query, including culture, stop words, field boosts,
            // type, path, SKU exclusions and partitions. One normal hit verifies the projection.
            var capture = new QueryCapture(manager);
            var provider = (ISearcher)ActivatorUtilities.CreateInstance(services, type, capture);
            var probe = await provider.SearchAsync(IndexAliases.PublishedContent, value, filters, culture: culture,
                accessContext: AccessContext.BypassProtection(), take: 1, cancellationToken: ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            if (probe.Total <= 1 && skip == 0) return probe;
            if (capture.Query == null || capture.Source is not BaseLuceneSearcher lucene
                || probe.Documents.FirstOrDefault() is not { ObjectType: UmbracoObjectTypes.Document } first)
                return null;

            return Project(lucene, capture.Query, probe, first.Id, skip, take, total, ct);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or NotSupportedException or MissingMethodException)
        {
            logger.LogWarning(ex, "Examine ID projection unavailable. Retrying with the standard searcher.");
            return null;
        }
    }

    private static SearchResult? Project(BaseLuceneSearcher lucene, LuceneSearchQuery query, SearchResult probe,
        Guid first, int skip, int take, long total, CancellationToken ct)
    {
        using var lease = lucene.GetSearchContext().GetSearcher();
        var engine = lease.IndexSearcher;
        // FieldCache populates a whole segment on first use. Avoid that cost for
        // sparse matches in a large mixed index, or very large indexes.
        var size = engine.IndexReader.MaxDoc;
        if (size > 1_000_000 || size > Math.Max(100_000, 32 * total)) return null;

        var hits = engine.Search(query.Query, skip + take);
        if (hits.TotalHits != probe.Total || hits.ScoreDocs.Length <= skip) return null;

        var leaves = engine.IndexReader.Leaves;
        var bytes = new BytesRef();
        var readers = new BinaryDocValues?[leaves.Count];
        if (!TryGetKey(0, out var key) || key != first) return null;
        var documents = new Document[hits.ScoreDocs.Length - skip];
        for (var i = 0; i < documents.Length; i++)
        {
            ct.ThrowIfCancellationRequested();
            if (!TryGetKey(skip + i, out key)) return null;
            documents[i] = new Document(key, UmbracoObjectTypes.Document);
        }
        return new SearchResult(hits.TotalHits, documents, [], []);

        bool TryGetKey(int position, out Guid id)
        {
            var doc = hits.ScoreDocs[position].Doc;
            var segment = ReaderUtil.SubIndex(doc, leaves);
            var leaf = leaves[segment];
            var ids = readers[segment] ??= FieldCache.DEFAULT.GetTerms(leaf.AtomicReader, "__NodeId", false);
            ids.Get(doc - leaf.DocBase, bytes);
            // Umbraco stores the GUID alone or followed by "_<culture>".
            var data = bytes.Bytes.AsSpan(bytes.Offset, bytes.Length);
            id = default;
            return (data.Length == 36 || (data.Length > 37 && data[36] == (byte)'_'))
                && Utf8Parser.TryParse(data[..36], out id, out _, 'D');
        }
    }

    // Per-call, read-only adapter. Observe CreateQuery on the active index selected by
    // Umbraco, without changing the shared index, searcher, query or DI registrations.
    private sealed class QueryCapture(IExamineManager manager) : IExamineManager, IIndex, Examine.ISearcher
    {
        private IIndex _index = null!;
        public LuceneSearchQuery? Query { get; private set; }
        public Examine.ISearcher? Source { get; private set; }

        public bool TryGetIndex(string name, [MaybeNullWhen(false)] out IIndex index)
        {
            if (!manager.TryGetIndex(name, out index)) return false;
            _index = index;
            index = this;
            return true;
        }

        public IQuery CreateQuery(string? category = null, BooleanOperation defaultOperation = BooleanOperation.And)
        {
            Source = _index.Searcher;
            var query = Source.CreateQuery(category, defaultOperation);
            Query = query as LuceneSearchQuery;
            return query;
        }

        public string Name => _index.Name;
        public Examine.ISearcher Searcher => this;
        public ISearchResults Search(string text, QueryOptions? options = null) => _index.Searcher.Search(text, options);
        public IEnumerable<IIndex> Indexes => manager.Indexes;
        public IEnumerable<Examine.ISearcher> RegisteredSearchers => manager.RegisteredSearchers;
        public bool TryGetSearcher(string name, [MaybeNullWhen(false)] out Examine.ISearcher searcher) =>
            manager.TryGetSearcher(name, out searcher);
        // The container owns all resources.
        public void Dispose() { }
        public ReadOnlyFieldDefinitionCollection FieldDefinitions => _index.FieldDefinitions;
        public bool IndexExists() => _index.IndexExists();
        public void CreateIndex() => throw new NotSupportedException();
        public void DeleteFromIndex(IEnumerable<string> itemIds) => throw new NotSupportedException();
        public void IndexItems(IEnumerable<ValueSet> values) => throw new NotSupportedException();
        public event EventHandler<IndexOperationEventArgs> IndexOperationComplete { add => throw new NotSupportedException(); remove { } }
        public event EventHandler<IndexingItemEventArgs> TransformingIndexValues { add => throw new NotSupportedException(); remove { } }
        public event EventHandler<IndexingErrorEventArgs> IndexingError { add => throw new NotSupportedException(); remove { } }
    }
}
#endif
