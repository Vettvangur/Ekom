using Ekom.Models;
using Ekom.Services;
using Ekom.Utilities;
using Moq;
using Xunit;

namespace Ekom.Tests.Tests;

public class SkuProductPickerStoreScopeTests
{
    private readonly Mock<INodeService> _nodes = new();
    private readonly Mock<IStoreService> _stores = new();

    [Theory]
    [InlineData("IS", 100)]
    [InlineData("FI", 200)]
    public void DocumentRootSelectsItsStoreAndOnlyItsNanoFoamer(string alias, int rootId)
    {
        var stores = new[] { Store("IS", 100), Store("FI", 200) };
        _stores.Setup(x => x.GetAllStores()).Returns(stores);
        var document = Node("npPackage", $"-1,{rootId},300,301");
        var iceland = Node("ekmProduct", "-1,10,11,12", "12619105");
        var finland = Node("ekmProduct", "-1,10,21,22", "12619105");
        _nodes.Setup(x => x.GetAllCatalogAncestors(iceland)).Returns(new[] { Category("{\"FI\":true}") });
        _nodes.Setup(x => x.GetAllCatalogAncestors(finland)).Returns(new[] { Category("{\"IS\":true}") });
        var scope = new SkuProductPickerStoreScope(_nodes.Object, _stores.Object);

        var store = scope.ResolveStore(document.Key);
        var matches = new[] { iceland, finland }.Where(product => scope.Contains(product.Key, store)).ToList();

        Assert.Equal(alias, store.Alias);
        Assert.Equal(alias == "IS" ? iceland.Key : finland.Key, Assert.Single(matches).Key);
    }

    [Fact]
    public void CatalogDocumentUsesCategoryStoreAvailability()
    {
        _stores.Setup(x => x.GetAllStores()).Returns(new[] { Store("IS", 100), Store("FI", 200) });
        var document = Node("ekmProduct", "-1,10,11,12");
        _nodes.Setup(x => x.GetAllCatalogAncestors(document)).Returns(new[] { Category("{\"FI\":true}") });
        Assert.Equal("IS", new SkuProductPickerStoreScope(_nodes.Object, _stores.Object).ResolveStore(document.Key).Alias);
    }

    [Fact]
    public void AmbiguousContextDoesNotDefaultToFirstStore()
    {
        _stores.Setup(x => x.GetAllStores()).Returns(new[] { Store("IS", 100), Store("FI", 200) });
        var document = Node("page", "-1,300");
        _nodes.Setup(x => x.GetAllCatalogAncestors(document)).Returns(Array.Empty<UmbracoContent>());
        Assert.Throws<InvalidOperationException>(() => new SkuProductPickerStoreScope(_nodes.Object, _stores.Object).ResolveStore(document.Key));
    }

    [Fact]
    public void MissingDocumentDoesNotResolveAgainstAnArbitraryStore()
    {
        Assert.Throws<InvalidOperationException>(() => new SkuProductPickerStoreScope(_nodes.Object, _stores.Object).ResolveStore(Guid.NewGuid()));
    }

    [Fact]
    public void ClosestConfiguredRootWins()
    {
        _stores.Setup(x => x.GetAllStores()).Returns(new[] { Store("IS", 100), Store("FI", 200) });
        var document = Node("npPackage", "-1,100,200,300");
        Assert.Equal("FI", new SkuProductPickerStoreScope(_nodes.Object, _stores.Object).ResolveStore(document.Key).Alias);
    }

    private UmbracoContent Node(string alias, string path, string sku = "")
    {
        var node = new UmbracoContent(new Dictionary<string, string>(), new Dictionary<string, string> { ["sku"] = sku })
        { Key = Guid.NewGuid(), ContentTypeAlias = alias, Path = path };
        _nodes.Setup(x => x.NodeById(node.Key, true)).Returns(node);
        return node;
    }

    private static UmbracoContent Category(string disable) => new(new Dictionary<string, string>(),
        new Dictionary<string, string> { ["disable"] = disable }) { ContentTypeAlias = "ekmCategory" };

    private static IStore Store(string alias, int root)
    {
        var store = new Mock<IStore>();
        store.SetupGet(x => x.Alias).Returns(alias);
        store.SetupGet(x => x.StoreRootNodeId).Returns(root);
        return store.Object;
    }
}
