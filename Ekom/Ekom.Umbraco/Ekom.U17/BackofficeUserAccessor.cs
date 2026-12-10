using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using Umbraco.Extensions;

namespace Ekom.Umb;

public sealed class BackofficeUserAccessor
{
    private readonly IOptionsSnapshot<CookieAuthenticationOptions> _cookieOptionsSnapshot;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public BackofficeUserAccessor(
        IOptionsSnapshot<CookieAuthenticationOptions> cookieOptionsSnapshot,
        IHttpContextAccessor httpContextAccessor)
    {
        _cookieOptionsSnapshot = cookieOptionsSnapshot;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// The backoffice user making the request: taken from the backoffice cookie when the browser
    /// sent one, otherwise from the identity the request was authenticated with. Management API
    /// requests carry a bearer token and no cookie, so only the second source sees their user.
    /// </summary>
    public ClaimsIdentity BackofficeUser
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;

            if (httpContext == null)
            {
                return new ClaimsIdentity();
            }

            var cookieOptions = _cookieOptionsSnapshot.Get(Umbraco.Cms.Core.Constants.Security.BackOfficeAuthenticationType);
            var backOfficeCookie = httpContext.Request.Cookies[cookieOptions.Cookie.Name!];

            if (!string.IsNullOrEmpty(backOfficeCookie))
            {
                var unprotected = cookieOptions.TicketDataFormat.Unprotect(backOfficeCookie);
                var cookieIdentity = unprotected?.Principal.GetUmbracoIdentity();

                if (cookieIdentity != null)
                {
                    return cookieIdentity;
                }
            }

            return GetRequestBackofficeIdentity(httpContext.User) ?? new ClaimsIdentity();
        }
    }

    /// <summary>
    /// Finds a backoffice identity on the principal the request was authenticated with.
    /// A member can be signed in on the same request, and a member token also names its subject,
    /// so an identity is only accepted when it is authenticated, is not a member's, carries every
    /// claim Umbraco requires of a backoffice user and names that user's key.
    /// <see cref="Services.SecurityService"/> then checks the key against the user it loads.
    /// </summary>
    internal static ClaimsIdentity? GetRequestBackofficeIdentity(ClaimsPrincipal? principal)
    {
        if (principal == null)
        {
            return null;
        }

        foreach (var identity in principal.Identities)
        {
            if (!identity.IsAuthenticated
                || identity.HasClaim(claim => claim.Type == Umbraco.Cms.Core.Constants.OAuthClaims.MemberKey)
                || identity.GetUserKey() == null
                || !identity.VerifyBackOfficeIdentity(out var backOfficeIdentity))
            {
                continue;
            }

            return backOfficeIdentity;
        }

        return null;
    }
}
