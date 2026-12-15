using Ekom.Models;
using Ekom.Utilities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Xunit;

namespace Ekom.U19.Tests;

[CollectionDefinition(nameof(PickerValueTests), DisableParallelization = true)]
public sealed class PickerCollection;

[Collection(nameof(PickerValueTests))]
public sealed class PickerValueTests : IDisposable
{
    private const string Key = "11111111-2222-3333-4444-555555555555";
    private static readonly Guid Id = Guid.Parse(Key);
    private readonly IServiceProvider _original = Configuration.Resolver;
    private readonly Mock<IPublishedMediaCache> _media = new(MockBehavior.Strict);
    private readonly Mock<IPublishedUrlProvider> _urls = new(MockBehavior.Strict);
    private readonly DefaultHttpContext _http = new();
    private readonly ServiceProvider _services;

    public PickerValueTests()
    {
        SetLanguage("is-IS");
        _services = new ServiceCollection()
            .AddSingleton(Mock.Of<IHttpContextAccessor>(x => x.HttpContext == _http))
            .AddSingleton(_media.Object)
            .AddSingleton(_urls.Object)
            .AddSingleton(Mock.Of<IPublishedValueFallback>())
            .BuildServiceProvider();
        Configuration.Resolver = _services;
    }

    public void Dispose()
    {
        Configuration.Resolver = _original;
        _services.Dispose();
    }

    private void SetLanguage(string culture) =>
        _http.Features.Set<IRequestCultureFeature>(new RequestCultureFeature(new RequestCulture(culture), null));

    private sealed class Node(string raw) : NodeEntity(new UmbracoContent(
        new Dictionary<string, string> { ["__Key"] = Guid.NewGuid().ToString() },
        new Dictionary<string, string> { ["picker"] = raw }));

    [Theory]
    [InlineData("""{"udi":"umb://document/11111111222233334444555555555555","url":"#"}""")]
    [InlineData("""{"type":"document","unique":"11111111-2222-3333-4444-555555555555","url":"/stale/"}""")]
    public void ResolvesBothInternalLinkFormatsAgainstTheCurrentPublishedRoute(string item)
    {
        _urls.Setup(x => x.GetUrl(Id, UrlMode.Default, null, null)).Returns("/current/");
        var node = new Node($$"""{"values":{"is-IS":[{{item}}]},"type":"Language"}""");
        var link = Assert.IsType<Link>(node.GetValue<Link>("picker"));
        Assert.Equal(LinkType.Content, link.Type);
        Assert.Equal(Id, Assert.IsType<Umbraco.Cms.Core.GuidUdi>(link.Udi).Guid);
        Assert.Equal("/current/", link.Url);
        _urls.Verify(x => x.GetUrl(Id, UrlMode.Default, null, null), Times.Once);
    }

    [Fact]
    public void SelectsTheCurrentRequestOrExplicitStoreWithoutLeakingBetweenReads()
    {
        var node = new Node("""
            {"values":{"en-US":[{"name":"View","url":"/en/"}],"is-IS":[{"name":"Open","url":"/is/","target":"_blank","queryString":"?a=1&b=2"}],
            "Web":"[{\"url\":\"https://example.org/\"}]"}}
            """);
        Assert.True(node.GetValue<Link>("picker") is { Name: "Open", Target: "_blank", Url: "/is/?a=1&b=2" });
        SetLanguage("en-US");
        Assert.Equal("/en/", node.GetValue<Link>("picker")?.Url);
        Assert.Equal("https://example.org/", node.GetValue<Link>("picker", "web")?.Url);
        SetLanguage("de-DE");
        Assert.Null(node.GetValue<Link>("picker"));
        Assert.Empty(node.GetValue<IEnumerable<Link>>("picker")!);
        _urls.VerifyNoOtherCalls();
    }

    [Fact]
    public void HandlesMediaLinksAndSkipsMissingTargetsInOrder()
    {
        _urls.Setup(x => x.GetMediaUrl(Id, UrlMode.Default, null, "umbracoFile", null)).Returns("/media/file.pdf");
        _urls.Setup(x => x.GetUrl(Id, UrlMode.Default, null, null)).Returns("#");
        var node = new Node("""
            {"values":{"is-IS":[
                {"type":"document","unique":"11111111-2222-3333-4444-555555555555","url":"/old/"},
                {"type":"media","unique":"11111111-2222-3333-4444-555555555555","name":"Download"},
                {"type":"external","url":"https://example.org/"}]}}
            """);
        Assert.Collection(node.GetValue<IEnumerable<Link>>("picker")!,
            link => Assert.True(link is { Type: LinkType.Media, Url: "/media/file.pdf" }),
            link => Assert.True(link is { Type: LinkType.External, Url: "https://example.org/" }));
    }

    [Fact]
    public void UsesTheMediaKeyAndRetainsLocalCropsAndFocalPoint()
    {
        _media.Setup(x => x.GetById(false, Id)).Returns(Mock.Of<IPublishedContent>(m => m.Key == Id));
        var node = new Node("""
            {"type":"Language","values":{"is-IS":[
                {"key":"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa","mediaKey":"11111111-2222-3333-4444-555555555555",
                 "crops":[{"alias":"mobile","width":396,"height":324,"coordinates":{"x1":0.1,"y1":0.4,"x2":0.2,"y2":0.05}}],
                 "focalPoint":{"left":0.5,"top":0.2}},
                {"mediaKey":"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"}]}}
            """);
        var image = Assert.IsType<MediaWithCrops>(node.GetValue<MediaWithCrops>("picker"));
        Assert.Equal(Id, image.Key);
        Assert.Equal(0.2m, image.LocalCrops.FocalPoint?.Top);
        var crop = Assert.Single(image.LocalCrops.Crops!);
        Assert.Equal("mobile", crop.Alias);
        Assert.Equal(396, crop.Width);
        Assert.Equal(0.4m, crop.Coordinates?.Y1);
        _media.Verify(x => x.GetById(false, Id), Times.Once);
    }

    [Fact]
    public void AcceptsLegacyMediaUdisAndSkipsMissingMedia()
    {
        _media.Setup(x => x.GetById(false, Id)).Returns(Mock.Of<IPublishedContent>(m => m.Key == Id));
        _media.Setup(x => x.GetById(false, Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"))).Returns((IPublishedContent?)null);
        var node = new Node("""
            {"values":{"IS":["umb://media/11111111222233334444555555555555",{"mediaKey":"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"}]}}
            """);
        var image = Assert.Single(node.GetValue<IEnumerable<MediaWithCrops>>("picker", "IS")!);
        Assert.Equal(Id, image.Key);
        Assert.NotNull(image.LocalCrops);
    }

    [Theory]
    [InlineData("""{"values":{}}""")]
    [InlineData("""{"values":{"is-IS":[]}}""")]
    [InlineData("""{"values":{"is-IS":"[invalid]"}}""")]
    [InlineData("""{"values":{"is-IS":[null,{},{"mediaKey":"bad"}]}}""")]
    public void EmptyAndMalformedPickersNeedNoLookups(string raw)
    {
        var node = new Node(raw);
        Assert.Null(node.GetValue<MediaWithCrops>("picker"));
        Assert.Null(node.GetValue<Link>("picker"));
        _media.VerifyNoOtherCalls();
        _urls.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("""[{"mediaKey":"11111111-2222-3333-4444-555555555555"}]""")]
    [InlineData("""{"url":"/native/"}""")]
    [InlineData("")]
    public void LeavesNativePropertiesToThePublishedConverter(string raw)
    {
        var node = new Node(raw);
        Assert.False(PickerValues.TryReadWrapped<Link>(node, "picker", null, out _));
        Assert.False(PickerValues.TryReadWrapped<MediaWithCrops>(node, "picker", null, out _));
    }

    [Fact]
    public void StillReadsUnwrappedLegacyLinksWithAnExplicitAlias()
    {
        var node = new Node("""{"Name":"View","Url":"https://example.org/","Target":"_blank"}""");
        Assert.True(node.GetValue<Link>("picker", "shop") is { Name: "View", Url: "https://example.org/", Target: "_blank" });
    }

    [Fact]
    public void PreservesTheTypeOfSerializedUmbracoLinks()
    {
        var raw = System.Text.Json.JsonSerializer.Serialize(new Link { Type = LinkType.Media, Url = "/media/item.pdf" });
        var node = new Node(raw);
        Assert.True(node.GetValue<Link>("picker", "shop") is { Type: LinkType.Media, Url: "/media/item.pdf" });
    }

    [Fact]
    public void DoesNotCacheLinkDestinationsAcrossRequests()
    {
        var node = new Node("""
            {"values":{"is-IS":[{"type":"document","unique":"11111111-2222-3333-4444-555555555555"}]}}
            """);
        _urls.SetupSequence(x => x.GetUrl(Id, UrlMode.Default, null, null)).Returns("/one/").Returns("/two/");
        Assert.Equal("/one/", node.GetValue<Link>("picker")?.Url);
        Assert.Equal("/two/", node.GetValue<Link>("picker")?.Url);
    }
}
