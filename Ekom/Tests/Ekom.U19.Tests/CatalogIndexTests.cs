using Ekom.DataEditors;
using Ekom.Models;
using Ekom.Umb.Services;
using Examine;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Infrastructure.Search.PropertyValueHandlers;
using Umbraco.Cms.Search.Provider.Examine.DependencyInjection;
using Xunit;
using static Umbraco.Cms.Core.Constants.Search;
using ISearcher = Umbraco.Cms.Core.Search.ISearcher;
using IIndexer = Umbraco.Cms.Core.Search.IIndexer;

namespace Ekom.U19.Tests;

public sealed class CatalogIndexTests
{
    private readonly Guid _catalog = Guid.NewGuid();
    private readonly Guid _productType = Guid.NewGuid();
    private readonly Guid _categoryType = Guid.NewGuid();
    private readonly Guid _category = Guid.NewGuid();

    [Fact]
    public async Task NestedPickerRanksPublishedExactBeforeDraftAndPrefixAcrossPages()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            await using var provider = CreateProvider(root);
            var index = provider.GetRequiredService<IIndexer>();
            var searcher = provider.GetRequiredService<ISearcher>();
            var draft = await AddAsync(index, "10166474", false, _catalog);
            var prefix = await AddAsync(index, "101664740", true, _catalog);
            var live = await AddAsync(index, "10166474", true, _catalog);
            await AddAsync(index, "10166474", true, Guid.NewGuid());
            await AddAsync(index, "10166474", true, _catalog, trashed: true);

            // Examine publishes writes asynchronously. Wait for all five documents to be visible.
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            while ((await searcher.SearchAsync(IndexAliases.DraftContent, query: "101664")).Total != 5)
                await Task.Delay(50, timeout.Token);

            await using var backoffice = CreateBackoffice(searcher, out var picker);
            var service = backoffice.GetRequiredService<IIndexedEntitySearchService>();

            Guid[] expected = [live, draft, prefix];
            for (var offset = 0; offset < expected.Length; offset++)
            {
                var page = await service.SearchKeysAsync(UmbracoObjectTypes.Document, "10166474", _catalog,
                    [_productType], false, "is-IS", offset, 1);
                Assert.Equal(3, page.Total);
                Assert.Equal(expected[offset], Assert.Single(page.Items));
            }

            foreach (var term in new[] { "vítamín", "vitamin", "sjalfsprof", "001234", "0012345678", "kalk", "baetiefni", "thorskur", "D3" })
            {
                var result = await service.SearchKeysAsync(UmbracoObjectTypes.Document, term, _catalog, [_productType], false);
                Assert.Equal(3, result.Total);
            }

            // A second path filter (user start node) must still intersect the catalog restriction.
            var restricted = await picker.GetSearcher(IndexAliases.DraftContent)!.SearchAsync(IndexAliases.DraftContent,
                "10166474", [new KeywordFilter(FieldNames.ParentId, [_catalog.ToString()], false),
                    new KeywordFilter(FieldNames.ContentTypeId, [_productType.ToString()], false),
                    new KeywordFilter(FieldNames.PathIds, [draft.ToString()], false)]);
            Assert.Equal(draft, Assert.Single(restricted.Documents).Id);

            // Ordinary document pickers still look only at direct children.
            var ordinary = await service.SearchKeysAsync(UmbracoObjectTypes.Document, "10166474", _catalog, null, false);
            Assert.Empty(ordinary.Items);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task GlobalTabsKeepTypeAndTrashFiltersAndRankExactAcrossRoots()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            await using var provider = CreateProvider(root);
            var index = provider.GetRequiredService<IIndexer>();
            var searcher = provider.GetRequiredService<ISearcher>();
            var prefix = await AddAsync(index, "ABC-1234", true, _catalog);
            var draft = await AddAsync(index, "ABC-123", false, _catalog);
            var live = await AddAsync(index, "ABC-123", true, Guid.NewGuid());
            await AddAsync(index, "ABC-123", true, _catalog, trashed: true);
            var category = await AddAsync(index, "", true, _catalog, category: true);

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            while ((await searcher.SearchAsync(IndexAliases.DraftContent, query: "sjalfsprof")).Total != 5)
                await Task.Delay(50, timeout.Token);

            await using var backoffice = CreateBackoffice(searcher, out var resolver);
            var service = backoffice.GetRequiredService<IIndexedEntitySearchService>();
            var products = await service.SearchKeysAsync(UmbracoObjectTypes.Document, "abc-123", null, [_productType], false);
            Assert.Equal([live, draft, prefix], products.Items);
            var categories = await service.SearchKeysAsync(UmbracoObjectTypes.Document, "sjálfspróf", null, [_categoryType], false);
            Assert.Equal(category, Assert.Single(categories.Items));
            var restricted = await resolver.GetSearcher(IndexAliases.DraftContent)!.SearchAsync(IndexAliases.DraftContent,
                "abc-123", [new KeywordFilter(FieldNames.ContentTypeId, [_productType.ToString()], false),
                    new KeywordFilter(FieldNames.PathIds, [draft.ToString()], false)]);
            Assert.Equal(draft, Assert.Single(restricted.Documents).Id);
            var documents = await service.SearchKeysAsync(UmbracoObjectTypes.Document, "sjalfsprof", null, null, false);
            Assert.Equal(4, documents.Total);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private ServiceProvider CreateBackoffice(ISearcher searcher, out CatalogPickerSearchResolver picker)
    {
        var types = new Mock<IContentTypeService>();
        types.Setup(x => x.Get(_productType)).Returns(Mock.Of<IContentType>(t => t.Alias == "ekmProduct"));
        types.Setup(x => x.Get(_categoryType)).Returns(Mock.Of<IContentType>(t => t.Alias == "ekmCategory"));
        var entities = new Mock<IEntityService>();
        entities.Setup(x => x.Get(_catalog, UmbracoObjectTypes.Document))
            .Returns(Mock.Of<IDocumentEntitySlim>(x => x.ContentTypeAlias == "ekmCatalog"));
        var resolver = Mock.Of<ISearcherResolver>(x => x.GetSearcher(IndexAliases.DraftContent) == searcher);
        picker = new CatalogPickerSearchResolver(resolver, entities.Object, types.Object);

        var services = new ServiceCollection();
        services.AddSingleton(resolver);
        services.AddSingleton(entities.Object);
        services.AddSingleton(types.Object);
        services.AddSingleton(AppCaches.Disabled);
        services.AddSingleton(Mock.Of<IBackOfficeSecurityAccessor>());
        services.AddSingleton(Mock.Of<IIdKeyMap>());
        services.AddTransient<IIndexedEntitySearchService, IndexedEntitySearchService>();
        new CatalogSearchRegistration().RegisterWith(services);
        var provider = services.BuildServiceProvider();
        Assert.Same(resolver, provider.GetRequiredService<ISearcherResolver>());
        return provider;
    }

    [Fact]
    public async Task StorefrontRanksPublishedSkuAndSearchesLocalizedTextWithoutAlgolia()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            await using var provider = CreateProvider(root);
            var index = provider.GetRequiredService<IIndexer>();
            var searcher = provider.GetRequiredService<ISearcher>();
            var prefix = await AddAsync(index, "ABC-0077", true, _catalog, published: true);
            var live = await AddAsync(index, "ABC-007", true, _catalog, published: true);
            await AddAsync(index, "ABC-007", true, Guid.NewGuid(), published: true);

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            while ((await searcher.SearchAsync(IndexAliases.PublishedContent, query: "sjalfsprof")).Total != 3)
                await Task.Delay(50, timeout.Token);

            var service = CreateStorefront(searcher, live, prefix, out var types);

            var request = new SearchRequest
            {
                SearchQuery = "abc-007", NodeTypeAlias = ["ekmProduct", "ekmVariant"],
                SearchNodeById = _catalog.ToString(), PageSize = 1,
            };
            var first = await service.ProductQueryAsync(request);
            Assert.Equal(2, first.Total);
            Assert.Equal(10, Assert.Single(first.Ids));
            request.Page = 1;
            Assert.Equal(20, Assert.Single((await service.ProductQueryAsync(request)).Ids));
            request.Page = 0;
            request.SearchQuery = "vitamin";
            Assert.Equal(2, (await service.ProductQueryAsync(request)).Total);
            foreach (var tag in new[] { "kalk", "bætiefni", "baetiefni", "thorskur", "D3" })
            {
                request.SearchQuery = tag;
                Assert.Equal(2, (await service.ProductQueryAsync(request)).Total);
            }
            request.SearchQuery = "drafttag";
            Assert.Empty((await service.ProductQueryAsync(request)).Ids);
            request.SearchQuery = "draft-only";
            Assert.Empty((await service.ProductQueryAsync(request)).Ids);
            types.Verify(x => x.Get("ekmProductVariant"), Times.AtLeastOnce);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task PublishedCatalogRecoversBeyondExamineWindow()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            await using var provider = CreateProvider(root);
            var index = provider.GetRequiredService<IIndexer>();
            var searcher = provider.GetRequiredService<ISearcher>();
            var keys = new HashSet<Guid>();
            for (var id = 1; id <= 10_025; id++)
            {
                var key = Guid.NewGuid();
                keys.Add(key);
                await index.AddOrUpdateAsync(IndexAliases.PublishedContent, key, UmbracoObjectTypes.Document,
                    [new Variation(null, null)],
                    [
                        Field(FieldNames.Id, key),
                        Field(FieldNames.ContentTypeId, _productType),
                        new IndexField(CatalogContentIndexer.Identifier, new IndexValue { TextsR1 = ["running"] }, null, null),
                        new IndexField(CatalogProductMatches.Partition,
                            new IndexValue { Keywords = CatalogProductMatches.PartitionKeys(id) }, null, null),
                    ], null, default);
            }

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            while ((await searcher.SearchAsync(IndexAliases.PublishedContent, "running", take: 1)).Total != keys.Count)
                await Task.Delay(50, timeout.Token);

            var type = new KeywordFilter(FieldNames.ContentTypeId, [_productType.ToString()], false);
            var first = await searcher.SearchAsync(IndexAliases.PublishedContent, "running", [type], take: 24);
            var matches = new List<Guid>();
            var total = await CatalogProductMatches.CollectAsync(searcher, "running", true, [type],
                null, matches.Add, timeout.Token);

            Assert.Equal(keys.Count, total);
            Assert.Equal(first.Documents.Select(doc => doc.Id), matches.Take(24));
            Assert.Equal(keys.Count, matches.Count);
            Assert.True(keys.SetEquals(matches));

            var reader = new CatalogExamineReader(provider, NullLogger<CatalogExamineReader>.Instance);
            var page = await reader.TryReadAsync(searcher, "running", [type], null, 1024, 8976, total, timeout.Token);
            Assert.NotNull(page);
            Assert.Equal(matches.Skip(1024).Take(8976), page.Documents.Select(x => x.Id));

            var optimized = new List<Guid>();
            var count = await CatalogProductMatches.CollectAsync(searcher, "running", true, [type],
                null, optimized.Add, timeout.Token, reader);
            Assert.Equal(total, count);
            Assert.Equal(matches, optimized);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ExamineReaderUsesTheProviderCulturePathAndIdentifierFilters()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            await using var provider = CreateProvider(root);
            var index = provider.GetRequiredService<IIndexer>();
            var searcher = provider.GetRequiredService<ISearcher>();
            var keys = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
            for (var i = 0; i < keys.Length; i++)
            {
                await index.AddOrUpdateAsync(IndexAliases.PublishedContent, keys[i], UmbracoObjectTypes.Document,
                    [new Variation(i == 4 ? "en-US" : "is-IS", null)],
                    [
                        Field(FieldNames.Id, keys[i]),
                        Field(FieldNames.ContentTypeId, _productType),
                        Field(FieldNames.PathIds, i == 3 ? Guid.NewGuid() : _catalog),
                        new IndexField(CatalogContentIndexer.Identifier, new IndexValue
                        {
                            TextsR1 = ["running"],
                            Keywords = [CatalogContentIndexer.IdentifierKey(i == 2 ? "skip" : "shoe")],
                        }, null, null),
                    ], null, default);
            }

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            while ((await searcher.SearchAsync(IndexAliases.PublishedContent, "running", culture: "is-IS")).Total != 4)
                await Task.Delay(50, timeout.Token);

            var reader = new CatalogExamineReader(provider, NullLogger<CatalogExamineReader>.Instance);
            Filter[] filters =
            [
                new KeywordFilter(FieldNames.ContentTypeId, [_productType.ToString()], false),
                new KeywordFilter(FieldNames.PathIds, [_catalog.ToString()], false),
                new KeywordFilter(CatalogContentIndexer.Identifier, [CatalogContentIndexer.IdentifierKey("skip")], true),
            ];
            var result = await reader.TryReadAsync(searcher, "runn", filters, "is-IS", 0, 10, 2, timeout.Token);
            Assert.NotNull(result);
            Assert.Equal(2, result.Total);
            Assert.Equal(keys.Take(2).Order(), result.Documents.Select(x => x.Id).Order());
            Assert.Null(await reader.TryReadAsync(Mock.Of<ISearcher>(), "runn", filters, "is-IS", 0, 10, 2, timeout.Token));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private CatalogSearchService CreateStorefront(ISearcher searcher, Guid live, Guid prefix, out Mock<IContentTypeService> types)
    {
        types = new Mock<IContentTypeService>();
        types.Setup(x => x.Get("ekmProduct")).Returns(Mock.Of<IContentType>(t => t.Key == _productType));
        var cache = new Mock<IPublishedContentCache>();
        cache.Setup(x => x.GetById(live)).Returns(Mock.Of<IPublishedContent>(x => x.Id == 10 && x.ContentType.Alias == "ekmProduct"));
        cache.Setup(x => x.GetById(prefix)).Returns(Mock.Of<IPublishedContent>(x => x.Id == 20 && x.ContentType.Alias == "ekmProduct"));
        var resolver = Mock.Of<ISearcherResolver>(x => x.GetSearcher(IndexAliases.PublishedContent) == searcher);
        return new CatalogSearchService(NullLogger<CatalogSearchService>.Instance, resolver, cache.Object,
            Mock.Of<IVariationContextAccessor>(), types.Object, Mock.Of<IIdKeyMap>(),
            Mock.Of<IDocumentNavigationQueryService>(), new Configuration(new ConfigurationBuilder().Build()));
    }

    private static ServiceProvider CreateProvider(DirectoryInfo root)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var builder = new Mock<IUmbracoBuilder>();
        builder.SetupGet(x => x.Config).Returns(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Umbraco:CMS:Search:Examine:ZeroDowntimeIndexing"] = "false" }).Build());
        builder.SetupGet(x => x.Services).Returns(services);
        builder.Object.AddExamineSearchProvider();
        services.AddSingleton(Mock.Of<IApplicationRoot>(x => x.ApplicationRoot == root));
        return services.BuildServiceProvider();
    }

    private async Task<Guid> AddAsync(IIndexer index, string sku, bool live, Guid catalog, bool trashed = false, bool published = false, bool category = false)
    {
        var key = Guid.NewGuid();
        var product = new Mock<IContent>();
        var alias = category ? "ekmCategory" : "ekmProduct";
        product.SetupGet(x => x.ContentType).Returns(Mock.Of<ISimpleContentType>(x => x.Alias == alias));
        product.SetupGet(x => x.Name).Returns(published ? "draft-only" : "Sjálfspróf");
        product.SetupGet(x => x.PublishName).Returns("Sjálfspróf");
        product.SetupGet(x => x.Published).Returns(live);
        product.Setup(x => x.HasProperty(It.IsAny<string>())).Returns(true);
        product.Setup(x => x.GetValue("sku", null, null, published)).Returns(sku);
        product.Setup(x => x.GetValue("barcodes", null, null, published)).Returns("00987, 0012345678");
        product.Setup(x => x.GetValue("searchTags", null, null, false)).Returns("kalk,bætiefni;Þorskur\nD3,drafttag");
        product.Setup(x => x.GetValue("searchTags", null, null, true)).Returns("kalk,bætiefni;Þorskur\nD3");
        var title = new Mock<IProperty>();
        title.SetupGet(x => x.Alias).Returns("title");
        title.Setup(x => x.GetValue(null, null, published)).Returns("""{"values":{"is-IS":"D vítamín","en-US":"Vitamin D"}}""");
        var handler = new EkomPropertySearchValueHandler(new HtmlIndexValueParser(NullLogger<HtmlIndexValueParser>.Instance));
        var fields = (await new CatalogContentIndexer().GetIndexFieldsAsync(product.Object, [null], published, default)).ToList();
        fields.AddRange(handler.GetIndexFields(title.Object, null, null, published, product.Object));
        fields.Add(Field(FieldNames.Id, key));
        fields.Add(Field(FieldNames.ContentTypeId, category ? _categoryType : _productType));
        fields.Add(Field(FieldNames.ParentId, _category));
        fields.Add(Field(FieldNames.PathIds, trashed ? [Constants.System.RecycleBinContentKey, catalog, key] : [catalog, _category, key]));
        await index.AddOrUpdateAsync(published ? IndexAliases.PublishedContent : IndexAliases.DraftContent, key, UmbracoObjectTypes.Document,
            [new Variation(null, null)], fields, null, default);
        return key;
    }

    private static IndexField Field(string name, params Guid[] values) =>
        new(name, new IndexValue { Keywords = values.Select(x => x.ToString()).ToArray() }, null, null);
}
