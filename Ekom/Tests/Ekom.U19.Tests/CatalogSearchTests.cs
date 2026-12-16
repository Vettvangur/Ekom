using Ekom.Models;
using Ekom.Umb.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Querying;
using Umbraco.Cms.Core.Search.Querying.Faceting;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Core.Search.Querying.Sorting;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Xunit;
using SearchConstants = Umbraco.Cms.Core.Constants.Search;

namespace Ekom.U19.Tests;

public sealed class CatalogSearchTests
{
    [Theory]
    [InlineData("")]
    [InlineData("ExternalIndex")]
    [InlineData("externalindex")]
    public async Task LegacyIndexResolvesToPublishedContent(string index)
    {
        var fixture = new Fixture();

        await fixture.Service.ProductQueryAsync(new SearchRequest { SearchQuery = "shoe", ExamineIndex = index });

        Assert.Equal(SearchConstants.IndexAliases.PublishedContent, Assert.Single(fixture.Searcher.Invocations).Arguments[0]);
    }

    [Fact]
    public async Task ForwardsPaginationCultureAndCancellationToProvider()
    {
        var fixture = new Fixture();
        fixture.Variation.SetupGet(x => x.VariationContext).Returns(new VariationContext("is-IS"));
        using var cancellation = new CancellationTokenSource();

        await fixture.Service.ProductQueryAsync(new SearchRequest
        {
            SearchQuery = "shoe", ExamineIndex = "CustomCatalog", Page = 10, PageSize = 5,
        }, cancellation.Token);

        var call = Assert.Single(fixture.Searcher.Invocations);
        Assert.Equal("CustomCatalog", call.Arguments[0]);
        Assert.Equal("is-IS", call.Arguments[5]);
        Assert.Equal(10, call.Arguments[8]);
        Assert.Equal(5, call.Arguments[9]);
        Assert.Equal(cancellation.Token, call.Arguments[11]);
    }

    [Fact]
    public async Task UnknownContentTypeCannotBroadenSearch()
    {
        var fixture = new Fixture();

        var (ids, total) = await fixture.Service.ProductQueryAsync(new SearchRequest
        {
            SearchQuery = "shoe", NodeTypeAlias = ["missing"],
        });

        Assert.Empty(ids);
        Assert.Equal(0, total);
        Assert.Empty(fixture.Searcher.Invocations);
    }

    [Fact]
    public async Task FiltersByContentTypeAndAncestorKeys()
    {
        var fixture = new Fixture();
        var typeKey = Guid.NewGuid();
        var ancestorKey = Guid.NewGuid();
        var contentType = new Mock<IContentType>();
        contentType.SetupGet(x => x.Key).Returns(typeKey);
        fixture.ContentTypes.Setup(x => x.Get("ekmProduct")).Returns(contentType.Object);

        await fixture.Service.ProductQueryAsync(new SearchRequest
        {
            SearchQuery = "shoe", NodeTypeAlias = ["ekmProduct"], SearchNodeById = ancestorKey.ToString(),
        });

        Assert.Equal(2, fixture.Searcher.Invocations.Count);
        foreach (var call in fixture.Searcher.Invocations)
        {
            var filters = Assert.IsAssignableFrom<IEnumerable<Filter>>(call.Arguments[2]);
            Assert.Contains(filters, x => x is KeywordFilter keyword &&
                keyword.FieldName == SearchConstants.FieldNames.ContentTypeId && keyword.Values.Contains(typeKey.ToString("D")));
            Assert.Contains(filters, x => x is KeywordFilter keyword &&
                keyword.FieldName == SearchConstants.FieldNames.PathIds && keyword.Values.Contains(ancestorKey.ToString("D")));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankQueryDoesNotCallProvider(string query)
    {
        var fixture = new Fixture();

        var (ids, total) = await fixture.Service.ProductQueryAsync(new SearchRequest { SearchQuery = query });

        Assert.Empty(ids);
        Assert.Equal(0, total);
        Assert.Empty(fixture.Searcher.Invocations);
    }

    [Fact]
    public async Task CancelledRequestDoesNotCallProvider()
    {
        var fixture = new Fixture();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Service.ProductQueryAsync(
            new SearchRequest { SearchQuery = "shoe" }, cancellation.Token));

        Assert.Empty(fixture.Searcher.Invocations);
    }

    [Fact]
    public async Task ReturnsOnlyPublishedDocumentsAndPreservesProviderTotal()
    {
        var fixture = new Fixture();
        var publishedKey = Guid.NewGuid();
        var missingKey = Guid.NewGuid();
        var mediaKey = Guid.NewGuid();
        fixture.Result = new SearchResult(12,
            [new Document(publishedKey, UmbracoObjectTypes.Document),
             new Document(missingKey, UmbracoObjectTypes.Document),
             new Document(mediaKey, UmbracoObjectTypes.Media)], [], []);
        var published = new Mock<IPublishedContent>();
        published.SetupGet(x => x.Id).Returns(123);
        fixture.PublishedCache.Setup(x => x.GetById(publishedKey)).Returns(published.Object);

        var (ids, total) = await fixture.Service.ProductQueryAsync(new SearchRequest { SearchQuery = "shoe" });

        Assert.Equal([123], ids);
        Assert.Equal(12, total);
        Assert.Equal(500, Assert.Single(fixture.Searcher.Invocations).Arguments[9]);
        fixture.PublishedCache.Verify(x => x.GetById(mediaKey), Times.Never);
    }

    [Fact]
    public async Task MatchingVariantAndProductReturnOnePublishedProduct()
    {
        var fixture = new Fixture();
        var variant = Guid.NewGuid();
        Guid? group = Guid.NewGuid();
        Guid? product = Guid.NewGuid();
        fixture.Navigation.Setup(x => x.TryGetParentKey(variant, out group)).Returns(true);
        fixture.Navigation.Setup(x => x.TryGetParentKey(group.Value, out product)).Returns(true);
        fixture.PublishedCache.Setup(x => x.GetById(variant)).Returns(Mock.Of<IPublishedContent>(x =>
            x.Key == variant && x.Id == 13 && x.ContentType.Alias == "ekmProductVariant"));
        fixture.PublishedCache.Setup(x => x.GetById(product.Value)).Returns(Mock.Of<IPublishedContent>(x =>
            x.Id == 11 && x.ContentType.Alias == "ekmProduct"));
        fixture.Result = new SearchResult(2, [new Document(variant, UmbracoObjectTypes.Document),
            new Document(product.Value, UmbracoObjectTypes.Document)], [], []);

        var result = await fixture.Service.ProductQueryAsync(new SearchRequest { SearchQuery = "running shoe" });
        Assert.Equal([11], result.Ids);
        Assert.Equal(2, result.Total);

        var custom = await fixture.Service.ProductQueryAsync(new SearchRequest { SearchQuery = "running shoe", ExamineIndex = "Custom" });
        Assert.Equal([13, 11], custom.Ids);
    }

    private sealed class Fixture
    {
        public Mock<ISearcher> Searcher { get; } = new();
        public Mock<IContentTypeService> ContentTypes { get; } = new();
        public Mock<IVariationContextAccessor> Variation { get; } = new();
        public Mock<IDocumentNavigationQueryService> Navigation { get; } = new();
        public Mock<IPublishedContentCache> PublishedCache { get; } = new();
        public SearchResult Result { get; set; } = new(0, [], [], []);
        public CatalogSearchService Service { get; }

        public Fixture()
        {
            Searcher.Setup(x => x.SearchAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<Filter>>(),
                It.IsAny<IEnumerable<Facet>>(), It.IsAny<IEnumerable<Sorter>>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<AccessContext>(),
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Result);
            var resolver = new Mock<ISearcherResolver>();
            resolver.Setup(x => x.GetSearcher(It.IsAny<string>())).Returns(Searcher.Object);
            Service = new CatalogSearchService(
                NullLogger<CatalogSearchService>.Instance, resolver.Object,
                PublishedCache.Object, Variation.Object, ContentTypes.Object,
                Mock.Of<IIdKeyMap>(), Navigation.Object, new Configuration(new ConfigurationBuilder().Build()));
        }
    }
}
