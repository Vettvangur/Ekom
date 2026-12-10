#if NET10_0
using Ekom.Umb;
using Ekom.Umb.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Moq;
using System.Security.Claims;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Services;
using Xunit;
using UmbracoConstants = Umbraco.Cms.Core.Constants;

namespace Ekom.Tests.Tests;

public class BackofficeUserAccessorTests
{
    private const string CookieName = "UMB_UCONTEXT";
    private static readonly Guid StaffKey = Guid.NewGuid();

    [Fact]
    public void BearerRequestWithoutACookieResolvesTheBackofficeUser()
    {
        var accessor = Accessor(new ClaimsPrincipal(BackofficeIdentity("staff", StaffKey, "OpenIddict.Validation.AspNetCore")));

        var identity = accessor.BackofficeUser;

        Assert.True(identity.IsAuthenticated);
        Assert.Equal("staff", identity.Name);
        Assert.True(Security(accessor, User("staff", StaffKey, "ekom")).IsAuthenticated());
    }

    [Fact]
    public void RequestWithoutAnyIdentityIsAnonymous()
    {
        Assert.False(Accessor(new ClaimsPrincipal(new ClaimsIdentity())).BackofficeUser.IsAuthenticated);
        Assert.False(Accessor(null).BackofficeUser.IsAuthenticated);
        Assert.False(new BackofficeUserAccessor(CookieOptions(null), new HttpContextAccessor()).BackofficeUser.IsAuthenticated);
    }

    [Fact]
    public void LoggedInMemberIsNeverStaff()
    {
        var member = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "staff"),
            new Claim(ClaimTypes.Email, "staff@example.com"),
            new Claim(UmbracoConstants.Security.SecurityStampClaimType, "stamp"),
        ], "Identity.Application");
        var accessor = Accessor(new ClaimsPrincipal(member));

        Assert.False(accessor.BackofficeUser.IsAuthenticated);
        Assert.False(Security(accessor, User("staff", StaffKey, "admin")).IsAuthenticated());
    }

    [Fact]
    public void MemberTokenIsRejectedEvenWhenItCarriesBackofficeLookingClaims()
    {
        var member = BackofficeIdentity("staff", Guid.NewGuid(), "OpenIddict.Validation.AspNetCore");
        member.AddClaim(new Claim(UmbracoConstants.OAuthClaims.MemberKey, Guid.NewGuid().ToString()));

        Assert.False(Accessor(new ClaimsPrincipal(member)).BackofficeUser.IsAuthenticated);
    }

    [Fact]
    public void IdentityWithoutAUserKeyOrARequiredClaimIsRejected()
    {
        var withoutKey = new ClaimsIdentity(BackofficeIdentity("staff", StaffKey, "Bearer").Claims
            .Where(claim => claim.Type != UmbracoConstants.Security.OpenIdDictSubClaimType), "Bearer");
        var withoutStamp = new ClaimsIdentity(BackofficeIdentity("staff", StaffKey, "Bearer").Claims
            .Where(claim => claim.Type != UmbracoConstants.Security.SecurityStampClaimType), "Bearer");
        var unauthenticated = new ClaimsIdentity(BackofficeIdentity("staff", StaffKey, "Bearer").Claims);

        Assert.Null(BackofficeUserAccessor.GetRequestBackofficeIdentity(new ClaimsPrincipal(withoutKey)));
        Assert.Null(BackofficeUserAccessor.GetRequestBackofficeIdentity(new ClaimsPrincipal(withoutStamp)));
        Assert.Null(BackofficeUserAccessor.GetRequestBackofficeIdentity(new ClaimsPrincipal(unauthenticated)));
    }

    [Fact]
    public void IdentityIssuedToAnotherKeyDoesNotResolveAUserOfTheSameName()
    {
        var accessor = Accessor(new ClaimsPrincipal(BackofficeIdentity("staff", Guid.NewGuid(), "Bearer")));

        var security = Security(accessor, User("staff", StaffKey, "admin"));

        Assert.False(security.IsAuthenticated());
        Assert.False(security.IsCurrentUserAdmin());
        Assert.Empty(security.GetUmbracoUserGroups());
    }

    [Fact]
    public void BackofficeIdentityIsFoundBesideAMemberIdentity()
    {
        var member = new ClaimsIdentity([new Claim(ClaimTypes.Name, "member")], "Identity.Application");
        var principal = new ClaimsPrincipal([member, BackofficeIdentity("staff", StaffKey, UmbracoConstants.Security.BackOfficeAuthenticationType)]);

        Assert.Equal("staff", Accessor(principal).BackofficeUser.Name);
    }

    [Fact]
    public void BackofficeCookieStillWinsOverTheRequestIdentity()
    {
        var cookieKey = Guid.NewGuid();
        var ticket = new AuthenticationTicket(
            new ClaimsPrincipal(BackofficeIdentity("cookie-user", cookieKey, UmbracoConstants.Security.BackOfficeAuthenticationType)),
            UmbracoConstants.Security.BackOfficeAuthenticationType);
        var accessor = Accessor(new ClaimsPrincipal(BackofficeIdentity("staff", StaffKey, "Bearer")), ticket, "protected");

        Assert.Equal("cookie-user", accessor.BackofficeUser.Name);
        Assert.True(Security(accessor, User("cookie-user", cookieKey, "ekom")).IsAuthenticated());
    }

    [Fact]
    public void UnreadableCookieFallsBackToTheRequestIdentityOnly()
    {
        Assert.Equal("staff", Accessor(new ClaimsPrincipal(BackofficeIdentity("staff", StaffKey, "Bearer")), null, "garbage").BackofficeUser.Name);
        Assert.False(Accessor(new ClaimsPrincipal(new ClaimsIdentity()), null, "garbage").BackofficeUser.IsAuthenticated);
    }

    [Fact]
    public void UserLookupIsCachedPerIdentityAndRefreshedWhenItChanges()
    {
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(BackofficeIdentity("staff", StaffKey, "Bearer")) };
        var accessor = new BackofficeUserAccessor(CookieOptions(null), new HttpContextAccessor { HttpContext = http });
        var otherKey = Guid.NewGuid();
        var users = new Mock<IUserService>();
        users.Setup(x => x.GetByUsername("staff")).Returns(User("staff", StaffKey, "admin").Object.GetByUsername("staff"));
        users.Setup(x => x.GetByUsername("other")).Returns(User("other", otherKey, "ekom").Object.GetByUsername("other"));
        var security = new SecurityService(accessor, users.Object);

        Assert.True(security.IsCurrentUserAdmin());
        Assert.True(security.IsAuthenticated());
        users.Verify(x => x.GetByUsername("staff"), Times.Once);

        http.User = new ClaimsPrincipal(BackofficeIdentity("other", otherKey, "Bearer"));

        Assert.False(security.IsCurrentUserAdmin());
        Assert.Equal(new[] { "ekom" }, security.GetUmbracoUserGroups());

        http.User = new ClaimsPrincipal(new ClaimsIdentity());

        Assert.False(security.IsAuthenticated());
        Assert.Empty(security.GetUmbracoUserGroups());
    }

    private static ClaimsIdentity BackofficeIdentity(string userName, Guid key, string authenticationType) => new(
    [
        new Claim(ClaimTypes.NameIdentifier, "7"),
        new Claim(ClaimTypes.Name, userName),
        new Claim(ClaimTypes.GivenName, "Staff Member"),
        new Claim(ClaimTypes.Locality, "en-US"),
        new Claim(UmbracoConstants.Security.SecurityStampClaimType, "stamp"),
        new Claim(UmbracoConstants.Security.OpenIdDictSubClaimType, key.ToString()),
    ], authenticationType);

    private static BackofficeUserAccessor Accessor(ClaimsPrincipal? user, AuthenticationTicket? ticket = null, string? cookie = null)
    {
        var http = new DefaultHttpContext();
        if (user != null) http.User = user;
        if (cookie != null) http.Request.Headers.Cookie = $"{CookieName}={cookie}";
        return new BackofficeUserAccessor(CookieOptions(ticket), new HttpContextAccessor { HttpContext = http });
    }

    private static IOptionsSnapshot<CookieAuthenticationOptions> CookieOptions(AuthenticationTicket? ticket)
    {
        var format = new Mock<ISecureDataFormat<AuthenticationTicket>>();
        format.Setup(x => x.Unprotect("protected")).Returns(ticket);
        var options = new CookieAuthenticationOptions { TicketDataFormat = format.Object };
        options.Cookie.Name = CookieName;
        return Mock.Of<IOptionsSnapshot<CookieAuthenticationOptions>>(x =>
            x.Get(UmbracoConstants.Security.BackOfficeAuthenticationType) == options);
    }

    private static Mock<IUserService> User(string userName, Guid key, string group)
    {
        var membership = new Mock<IReadOnlyUserGroup>();
        membership.SetupGet(x => x.Alias).Returns(group);
        var user = new Mock<IUser>();
        user.SetupGet(x => x.Key).Returns(key);
        user.SetupGet(x => x.IsApproved).Returns(true);
        user.SetupGet(x => x.IsLockedOut).Returns(false);
        user.SetupGet(x => x.Groups).Returns([membership.Object]);
        var users = new Mock<IUserService>();
        users.Setup(x => x.GetByUsername(userName)).Returns(user.Object);
        return users;
    }

    private static SecurityService Security(BackofficeUserAccessor accessor, Mock<IUserService> users) => new(accessor, users.Object);
}
#endif
