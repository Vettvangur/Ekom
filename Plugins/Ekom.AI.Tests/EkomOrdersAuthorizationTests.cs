using Ekom.AI.Services;
using Ekom.Models;
using Ekom.Services;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace Ekom.AI.Tests;

public sealed class EkomOrdersAuthorizationTests
{
    private readonly EkomOptions _ekom = new();
    private readonly EkomAIOptions _options = new();

    public EkomOrdersAuthorizationTests()
    {
        _ekom.Manager.SectionAccessGroup = "ekom";
        _ekom.Manager.StoreGroupPermissions["Main"] = ["mainEkom"];
        _ekom.Manager.StoreGroupPermissions["Second"] = ["secondEkom"];
    }

    [Theory]
    [InlineData("mainEkom", "Main", true)]
    [InlineData("mainEkom", " main ", true)]
    [InlineData("ekom", "Main", false)]
    [InlineData("secondEkom", "Main", false)]
    [InlineData("mainEkom", "Second", false)]
    [InlineData("mainEkom", "Unknown", false)]
    [InlineData("editor", "Main", false)]
    public void UsesEkomManagerAndStorePermissions(string group, string store, bool allowed)
    {
        var authorization = Authorization(new FakeSecurity(true, group));

        if (allowed)
        {
            Assert.Equal(store.Trim(), authorization.EnsureStoreAccess(store));
        }
        else
        {
            Assert.Throws<UnauthorizedAccessException>(() => authorization.EnsureStoreAccess(store));
        }
    }

    [Fact]
    public void UnauthenticatedRequestsAreDeniedEvenWithoutConfiguredGroups()
    {
        _ekom.Manager.SectionAccessGroup = "";
        _ekom.Manager.StoreGroupPermissions.Clear();
        var authorization = Authorization(new FakeSecurity(false, "admin"));

        Assert.Throws<UnauthorizedAccessException>(() => authorization.EnsureStoreAccess("Main"));
        Assert.Throws<UnauthorizedAccessException>(() => authorization.EnsureStoreAccess(null));
    }

    [Fact]
    public void AllowedStoresNarrowsWhatAManagerUserCanRead()
    {
        _options.AllowedStores.Add("second");
        var authorization = Authorization(new FakeSecurity(true, "mainEkom", "secondEkom"));

        Assert.Equal("Second", authorization.EnsureStoreAccess("Second"));
        Assert.Throws<UnauthorizedAccessException>(() => authorization.EnsureStoreAccess("Main"));
    }

    [Fact]
    public void AllowedStoresNeverGrantsAccessTheUserDoesNotHave()
    {
        _options.AllowedStores.Add("Second");
        var authorization = Authorization(new FakeSecurity(true, "mainEkom"));

        Assert.Throws<UnauthorizedAccessException>(() => authorization.EnsureStoreAccess("Second"));
    }

    [Fact]
    public void AdministratorsStillNeedAnExistingAllowedStore()
    {
        _options.AllowedStores.Add("Main");
        var authorization = Authorization(new FakeSecurity(true, "admin"));

        Assert.Equal("Main", authorization.EnsureStoreAccess("Main"));
        Assert.Throws<UnauthorizedAccessException>(() => authorization.EnsureStoreAccess("Second"));
        Assert.Throws<UnauthorizedAccessException>(() => authorization.EnsureStoreAccess("Missing"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void MissingStoreTellsAnAuthorisedUserWhichStoresTheyCanRead(string? store)
    {
        _options.AllowedStores.Add("Main");
        _options.AllowedStores.Add("Second");

        var error = Assert.Throws<ArgumentException>(() => Authorization(new FakeSecurity(true, "secondEkom")).EnsureStoreAccess(store));

        Assert.Contains("Second", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Main", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingStoreRevealsNothingToAUserWithoutManagerAccess()
    {
        Assert.Throws<UnauthorizedAccessException>(() => Authorization(new FakeSecurity(true, "editor")).EnsureStoreAccess(""));
    }

    private EkomOrdersAuthorization Authorization(ISecurityService security)
    {
        var stores = new Mock<IStoreService>();
        stores.Setup(x => x.GetAllStores()).Returns(new[] { "Main", "Second" }.Select(alias => Mock.Of<IStore>(store => store.Alias == alias)));

        return new EkomOrdersAuthorization(security, new ManagerAccessService(Options.Create(_ekom), security, stores.Object), Options.Create(_options));
    }

    private sealed class FakeSecurity(bool authenticated, params string[] groups) : ISecurityService
    {
        public bool IsAuthenticated() => authenticated;

        public IReadOnlyCollection<string> GetUmbracoUserGroups() => authenticated ? groups : [];

        public bool IsCurrentUserAdmin() => GetUmbracoUserGroups().Contains("admin", StringComparer.OrdinalIgnoreCase);
    }
}
