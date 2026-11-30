using Ekom.Cache;
using Ekom.Models;
using Ekom.Services;
using Ekom.Tests.Objects;
using Ekom.Umb.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Collections.Concurrent;
using System.Text.Json;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;
using Xunit;

namespace Ekom.Tests.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class StoreDomainCollection
{
    public const string Name = "Store domain configuration";
}

[Collection(StoreDomainCollection.Name)]
public class StoreDomainTests
{
    [Theory]
    [InlineData("/", "/")]
    [InlineData("/shop/", "/shop/")]
    [InlineData("https://example.test/shop/", "/shop/")]
    public void MissingDomainsUseDefaultLanguageAndRootPath(string rootAddress, string expectedPath)
    {
        // A domain on another root must not suppress the fallback.
        var otherDomain = CreateDomain(99, "example.test/da", "da-DK");
        using var scope = CreateScope(rootAddress, otherDomain);

        var store = CreateStore();
        var domain = Assert.Single(store.Domains);

        Assert.Equal("is-IS", domain.LanguageIsoCode);
        Assert.Equal(expectedPath, domain.DomainName);
        Assert.Equal(42, domain.RootContentId);
    }

    [Fact]
    public void ConfiguredDomainsArePreservedWithDefaultLanguageFirst()
    {
        var english = CreateDomain(42, "example.test/en", "en-US");
        var icelandic = CreateDomain(42, "example.test/is", "is-IS");
        using var scope = CreateScope("/", english, icelandic);

        var domains = CreateStore().Domains.ToList();

        Assert.Equal(2, domains.Count);
        Assert.Same(icelandic, domains[0]);
        Assert.Same(english, domains[1]);
    }

    [Fact]
    public void StoreCulturesLimitRootWithFiveLanguagesToTwo()
    {
        var english = CreateDomain(42, "example.test/en", "en-US");
        var icelandic = CreateDomain(42, "example.test/is", "is-IS");
        using var scope = CreateScope("/", english, icelandic,
            CreateDomain(42, "example.test/da", "da-DK"),
            CreateDomain(42, "example.test/de", "de-DE"),
            CreateDomain(42, "example.test/fr", "fr-FR"));

        var store = CreateStore("en-US\nis-IS");

        Assert.Equal(new[] { icelandic, english }, store.Domains);
        Assert.Equal(new[] { "en-US", "is-IS" }, store.Cultures.Select(culture => culture.Name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \r\n \n")]
    public void EmptyStoreCulturesUseRootCultures(string? configuredCultures)
    {
        var english = CreateDomain(42, "example.test/en", "en-US");
        var danish = CreateDomain(42, "example.test/da", "da-DK");
        using var scope = CreateScope("/", english, danish);

        var store = CreateStore(configuredCultures);

        Assert.Equal(2, store.Domains.Count());
        Assert.Contains(english, store.Domains);
        Assert.Contains(danish, store.Domains);
        Assert.Equal(new[] { "da-DK", "en-US" },
            store.Cultures.Select(culture => culture.Name).OrderBy(culture => culture, StringComparer.Ordinal));
    }

    [Fact]
    public void SelectedCulturesWithoutDomainsUseTheirRootPaths()
    {
        using var scope = CreateScope("/shop/");
        var nodeService = Mock.Get(Configuration.Resolver.GetRequiredService<INodeService>());
        nodeService.Setup(service => service.GetUrl("root", "en-US")).Returns("/shop/en/");
        nodeService.Setup(service => service.GetUrl("root", "da-DK")).Returns("/shop/da/");

        var domains = CreateStore("en-US\nda-DK").Domains.ToList();

        Assert.Equal(2, domains.Count);
        Assert.Contains(domains, domain => domain.LanguageIsoCode == "en-US" && domain.DomainName == "/shop/en/");
        Assert.Contains(domains, domain => domain.LanguageIsoCode == "da-DK" && domain.DomainName == "/shop/da/");
        Assert.DoesNotContain(domains, domain => domain.LanguageIsoCode == "is-IS");
    }

    [Fact]
    public void SelectedCultureWithoutMatchingDomainDoesNotUseOtherRootLanguages()
    {
        using var scope = CreateScope("/shop/", CreateDomain(42, "example.test/is", "is-IS"));

        var domain = Assert.Single(CreateStore("en-US").Domains);

        Assert.Equal("en-US", domain.LanguageIsoCode);
        Assert.Equal("/shop/", domain.DomainName);
    }

    [Fact]
    public void CultureEntriesIgnoreWhitespaceAndDuplicates()
    {
        using var scope = CreateScope("/");

        var store = CreateStore(" en-US \r\n\r\nEN-us\nis-IS\r ");

        Assert.Equal(new[] { "en-US", "is-IS" }, store.Cultures.Select(culture => culture.Name));
        Assert.Equal(2, store.Domains.Count());
    }

    [Fact]
    public void EmptyStoreAndRootCulturesUseDefaultLanguage()
    {
        using var scope = CreateScope("/");

        var store = CreateStore("");

        Assert.Equal("is-IS", Assert.Single(store.Domains).LanguageIsoCode);
        Assert.Equal("is-IS", Assert.Single(store.Cultures).Name);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SharedCategoryPathsRetainBothCulturesForProductUrls(bool storeSlugs)
    {
        using var scope = CreateScope("/");
        var store = CreateStore("en-US\nis-IS");
        var helper = new Mock<IShortStringHelper>();
        helper.Setup(value => value.CleanStringForUrlSegment(It.IsAny<string>()))
            .Returns((string value) => value);
        helper.Setup(value => value.CleanStringForUrlSegment(It.IsAny<string>(), It.IsAny<string>()))
            .Returns((string value, string _) => value);
        var service = new UrlService(NullLogger<UrlService>.Instance,
            Mock.Of<IUmbracoContextFactory>(), new HttpContextAccessor(), helper.Object, AppCaches.Disabled);
        var categoryContent = CreateSlugContent(storeSlugs ? "Store" : "Language",
            storeSlugs
                ? new Dictionary<string, string> { ["Store"] = "category" }
                : new Dictionary<string, string> { ["en-US"] = "category", ["is-IS"] = "category" });
        var productContent = CreateSlugContent("Language",
            new Dictionary<string, string> { ["en-US"] = "product", ["is-IS"] = "vara" });

        var categoryUrls = service.BuildCategoryUrls(new[] { categoryContent }, store);
        var category = new Mock<ICategory>();
        category.SetupGet(value => value.UrlsWithContext).Returns(categoryUrls);
        var productUrls = service.BuildProductUrlsWithContext(productContent, new[] { category.Object }, store, 1);

        Assert.Equal(2, categoryUrls.Count);
        Assert.All(categoryUrls, url => Assert.Equal("/category/", url.Url));
        Assert.Equal(2, productUrls.Count);
        Assert.Contains(productUrls, url => url.Culture == "en-US" && url.Url == "/category/product/");
        Assert.Contains(productUrls, url => url.Culture == "is-IS" && url.Url == "/category/vara/");
    }

    private static UmbracoContent CreateSlugContent(string type, Dictionary<string, string> values) => new(
        new Dictionary<string, string>(),
        new Dictionary<string, string>
        {
            ["slug"] = JsonSerializer.Serialize(new { type, values }),
        });

    private static Store CreateStore(string? cultures = null)
    {
        var properties = new Dictionary<string, string> { ["storeRootNode"] = "root" };
        if (cultures != null)
        {
            properties["cultures"] = cultures;
        }

        return new Store(new UmbracoContent(
            new Dictionary<string, string> { ["id"] = "1", ["nodeName"] = "Store" },
            properties));
    }

    private static ConfigurationScope CreateScope(string rootAddress, params UmbracoDomain[] domains)
    {
        var nodeService = new Mock<INodeService>();
        nodeService.Setup(x => x.GetUrl("root", It.IsAny<string>())).Returns(rootAddress);
        nodeService.Setup(x => x.NodeById("root", false)).Returns(new UmbracoContent { Id = 42 });

        var cache = new Mock<IStoreDomainCache>();
        cache.SetupGet(x => x.Cache).Returns(new ConcurrentDictionary<Guid, UmbracoDomain>(
            domains.ToDictionary(x => x.Key)));
        var umbracoService = new Mock<IUmbracoService>();
        umbracoService.Setup(x => x.DefaultLanguage()).Returns("is-IS");

        return new ConfigurationScope(addServices: services =>
        {
            services.AddSingleton(nodeService.Object);
            services.AddSingleton(cache.Object);
            services.AddSingleton(umbracoService.Object);
        });
    }

    private static UmbracoDomain CreateDomain(int rootId, string domain, string culture) => new(
        new Dictionary<string, string>
        {
            ["Key"] = Guid.NewGuid().ToString(),
            ["RootContentId"] = rootId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["DomainName"] = domain,
            ["LanguageIsoCode"] = culture,
        });
}
