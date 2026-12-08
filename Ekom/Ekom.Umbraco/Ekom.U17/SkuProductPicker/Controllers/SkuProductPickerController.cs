using Ekom.ActionFilters;
using Ekom.Authorization;
using Ekom.Umb.SkuProductPicker.Models;
using Ekom.Umb.SkuProductPicker.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ekom.Umb.SkuProductPicker.Controllers;

[Route("ekom/backoffice/SkuProductPicker")]
[CamelCaseJson]
public sealed class SkuProductPickerController : ControllerBase
{
    private readonly ISkuProductPickerService _skuProductPickerService;

    public SkuProductPickerController(ISkuProductPickerService skuProductPickerService)
    {
        _skuProductPickerService = skuProductPickerService;
    }

    [HttpPost("keys")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public ActionResult<IReadOnlyList<SkuProductPickerItem>> ResolveKeys([FromBody] SkuProductPickerKeysRequest request)
        => Resolve(() => _skuProductPickerService.ResolveKeys(request.Keys, request.DocumentKey));

    [HttpPost("skus")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public ActionResult<IReadOnlyList<SkuProductPickerItem>> ResolveSkus([FromBody] SkuProductPickerSkusRequest request)
        => Resolve(() => _skuProductPickerService.ResolveSkus(request.Skus, request.DocumentKey));

    private ActionResult<IReadOnlyList<SkuProductPickerItem>> Resolve(Func<IReadOnlyList<SkuProductPickerItem>> resolve)
    {
        try
        {
            return Ok(resolve());
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }
}
