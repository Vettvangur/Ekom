#if UMBRACO_19
using Ekom.ActionFilters;
using Ekom.Authorization;
using Ekom.Models;
using Ekom.Services;
using Ekom.Umb.CatalogCollection.Services;
using Ekom.Umb.Services;
using Ekom.Utilities;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Actions;
using Umbraco.Cms.Core.Services;

namespace Ekom.Umb.CatalogCollection.Controllers;

public sealed record CatalogSearchTypes(Guid[] Products, Guid[] Categories);
public sealed record CatalogPickerPage(IReadOnlyList<Guid> Keys, Guid? DocumentKey);
public sealed record CatalogPickerDetail(Guid Key, string Sku, string Image, bool Published, bool Available);

[ApiController]
[Route("ekom/backoffice/CatalogPicker")]
[CamelCaseJson]
public sealed class CatalogPickerController(
    ISecurityService security, IUserService users, IContentPermissionService permissions,
    IContentService content, INodeService nodes, IStoreService stores) : ControllerBase
{
    // Document type keys differ between installations. Missing types must never widen a search.
    [HttpGet("types")]
    [UmbracoUserAuthorize]
    public CatalogSearchTypes Types([FromServices] IContentTypeService types)
    {
        Guid[] Keys(params string[] aliases) =>
            aliases.Select(alias => types.Get(alias)?.Key).OfType<Guid>().Distinct().ToArray();

        return new(Keys("ekmProduct", "ekmProductVariant", "ekmVariant"), Keys("ekmCategory"));
    }

    // Enrich just the current Umbraco result page. Never trust client-provided keys as proof of access.
    [HttpPost("details")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<CatalogPickerDetail[]>> Details([FromBody] CatalogPickerPage? page)
    {
        if (page?.Keys is not { Count: > 0 and <= 100 }) return BadRequest();
        // This Ekom route uses the backoffice cookie, outside Umbraco's Management API.
        var userName = security.GetAuthenticatedUserName();
        var user = string.IsNullOrWhiteSpace(userName) ? null : users.GetByUsername(userName);
        if (user == null) return Unauthorized();

        var keys = page.Keys.ToHashSet();
        if (page.DocumentKey is Guid documentKey) keys.Add(documentKey);
        var readable = await permissions.FilterAuthorizedAccessAsync(user, keys,
            new HashSet<string> { ActionBrowse.ActionLetter }).ConfigureAwait(false);
        var ids = page.Keys.Distinct().Where(readable.Contains).ToArray();
        if (ids.Length == 0) return Array.Empty<CatalogPickerDetail>();

        var items = content.GetByIds(ids, ["sku", "images"], loadTemplates: false)
            .Where(item => !item.Trashed && CatalogContentIndexer.IsCatalogItem(item.ContentType.Alias))
            .ToArray();
        if (items.Length == 0) return Array.Empty<CatalogPickerDetail>();

        var scope = new SkuProductPickerStoreScope(nodes, stores);
        IStore? store = null;
        if (page.DocumentKey is Guid key && readable.Contains(key))
        {
            try
            {
                store = scope.ResolveStore(key);
            }
            catch (InvalidOperationException)
            {
                // A shared page may have no unique store. Preserve standard document selection.
            }
        }

        return items.Select(item => new CatalogPickerDetail(item.Key,
                item.HasProperty("sku") ? item.GetValue<string>("sku") ?? string.Empty : string.Empty,
                CatalogCollectionService.GetProductImage(item), item.Published,
                store == null || scope.Contains(item.Key, store))).ToArray();
    }
}
#endif
