using Ekom.Models;
using Ekom.Services;
using Ekom.Umb.CatalogCollection.Controllers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Umbraco.Cms.Core.Actions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Services;
using Xunit;

namespace Ekom.U19.Tests;

public sealed class CatalogPickerTests
{
    private readonly Mock<ISecurityService> _security = new();
    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IContentPermissionService> _permissions = new();
    private readonly Mock<IContentService> _content = new(MockBehavior.Strict);
    private readonly Mock<INodeService> _nodes = new();
    private readonly Mock<IStoreService> _stores = new();

    private CatalogPickerController Controller() =>
        new(_security.Object, _users.Object, _permissions.Object, _content.Object, _nodes.Object, _stores.Object);

    [Fact]
    public void GlobalTabsUseInstalledTypesAndExcludeMissingTypesAndGroups()
    {
        var types = new Mock<IContentTypeService>();
        var product = Guid.NewGuid();
        var variant = Guid.NewGuid();
        var category = Guid.NewGuid();
        types.Setup(x => x.Get("ekmProduct")).Returns(Mock.Of<IContentType>(t => t.Key == product));
        types.Setup(x => x.Get("ekmProductVariant")).Returns(Mock.Of<IContentType>(t => t.Key == variant));
        types.Setup(x => x.Get("ekmProductVariantGroup")).Returns(Mock.Of<IContentType>());
        Assert.Empty(Controller().Types(types.Object).Categories);
        types.Setup(x => x.Get("ekmCategory")).Returns(Mock.Of<IContentType>(t => t.Key == category));

        var result = Controller().Types(types.Object);
        Assert.Equal([product, variant], result.Products);
        Assert.Equal(category, Assert.Single(result.Categories));
    }

    [Fact]
    public async Task RejectsAnonymousOrOversizedRequestsBeforeLoadingContent()
    {
        var controller = Controller();
        Assert.IsType<UnauthorizedResult>((await controller.Details(new([Guid.NewGuid()], null))).Result);
        Assert.IsType<BadRequestResult>((await controller.Details(new(new Guid[101], null))).Result);
        Assert.Empty(_permissions.Invocations);
    }

    [Fact]
    public async Task UnresolvedEditorCannotLoadDetails()
    {
        _security.Setup(x => x.GetAuthenticatedUserName()).Returns("missing");
        var response = await Controller().Details(new([Guid.NewGuid()], null));
        Assert.IsType<UnauthorizedResult>(response.Result);
        Assert.Empty(_permissions.Invocations);
        Assert.Empty(_content.Invocations);
    }

    [Fact]
    public async Task OnlyLoadsReadableKeysAndMarksProductsDisabledByAnAncestor()
    {
        var user = Mock.Of<IUser>();
        _security.Setup(x => x.GetAuthenticatedUserName()).Returns("editor");
        _users.Setup(x => x.GetByUsername("editor")).Returns(user);
        var document = Guid.NewGuid();
        var product = Guid.NewGuid();
        var denied = Guid.NewGuid();
        _permissions.Setup(x => x.FilterAuthorizedAccessAsync(user,
                It.Is<IEnumerable<Guid>>(ids => ids.ToHashSet().SetEquals(new[] { product, denied, document })),
                It.Is<ISet<string>>(p => p.SetEquals(new[] { ActionBrowse.ActionLetter }))))
            .ReturnsAsync(new HashSet<Guid> { product, document });

        var item = new Mock<IContent>();
        item.SetupGet(x => x.Key).Returns(product);
        item.SetupGet(x => x.ContentType).Returns(Mock.Of<ISimpleContentType>(x => x.Alias == "ekmProduct"));
        _content.Setup(x => x.GetByIds(It.Is<IEnumerable<Guid>>(ids => ids.Single() == product),
                It.IsAny<string[]>(), false)).Returns(new[] { item.Object });

        var page = new UmbracoContent(new Dictionary<string, string>(), new Dictionary<string, string>()) { Path = "-1,100,200" };
        var node = new UmbracoContent(new Dictionary<string, string>(), new Dictionary<string, string>()) { ContentTypeAlias = "ekmProduct" };
        var category = new UmbracoContent(new Dictionary<string, string>(), new Dictionary<string, string> { ["disable"] = """{"IS":true}""" })
            { ContentTypeAlias = "ekmCategory" };
        _nodes.Setup(x => x.NodeById(document, true)).Returns(page);
        _nodes.Setup(x => x.NodeById(product, true)).Returns(node);
        _nodes.Setup(x => x.GetAllCatalogAncestors(node)).Returns(new[] { category });
        _stores.Setup(x => x.GetAllStores()).Returns(new[] { Mock.Of<IStore>(s => s.Alias == "IS" && s.StoreRootNodeId == 100) });

        var response = await Controller().Details(new([product, denied, product], document));
        var row = Assert.Single(response.Value!);
        Assert.Equal(product, row.Key);
        Assert.False(row.Available);
    }
}
