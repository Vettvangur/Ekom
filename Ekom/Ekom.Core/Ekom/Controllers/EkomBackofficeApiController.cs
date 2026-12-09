using Ekom.ActionFilters;
using Ekom.Authorization;
using Ekom.Exceptions;
using Ekom.Interfaces;
using Ekom.Models;
using Ekom.Services;
using Ekom.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text;

namespace Ekom.Controllers;

/// <summary>
/// 
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Reliability",
    "CA2007:Consider calling ConfigureAwait on the awaited task",
    Justification = "Async controller actions don't need ConfigureAwait")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Style",
    "VSTHRD200:Use \"Async\" suffix for async methods",
    Justification = "Async controller action")]

[Route("ekom/backoffice")]
[CamelCaseJson]
public class EkomBackofficeApiController : ControllerBase
{
    private readonly Configuration _config;
    private readonly IUmbracoService _umbracoService;
    private readonly IMetafieldService _metafieldService;
    private readonly INodeService _nodeService;
    private readonly IMemoryCache _memoryCache;
    private readonly IServiceProvider _serviceProvider;
    private readonly IWarehouseDefinitionService _warehouseDefinitionService;
    private readonly API.Warehouse _warehouse;
    private readonly ICacheRefreshService _cacheRefreshService;
    private readonly ILogger<EkomBackofficeApiController> _logger;

    public EkomBackofficeApiController(Configuration config, IUmbracoService umbracoService, IMetafieldService metafieldService, INodeService nodeService, IMemoryCache memoryCache, IServiceProvider serviceProvider, IWarehouseDefinitionService warehouseDefinitionService, API.Warehouse warehouse, ICacheRefreshService cacheRefreshService, ILogger<EkomBackofficeApiController> logger)
    {
        _config = config;
        _umbracoService = umbracoService;
        _metafieldService = metafieldService;
        _nodeService = nodeService;
        _memoryCache = memoryCache;
        _serviceProvider = serviceProvider;
        _warehouseDefinitionService = warehouseDefinitionService;
        _warehouse = warehouse;
        _cacheRefreshService = cacheRefreshService;
        _logger = logger;
    }


    [HttpGet]
    [Route("GetNonEkomDataTypes")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public IEnumerable<object> GetNonEkomDataTypes()
        => _umbracoService.GetNonEkomDataTypes();

    [HttpGet]
    [Route("DataType/{id:guid}")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public object GetDataTypeById(Guid id)
        => _umbracoService.GetDataTypeById(id);


    [HttpGet]
    [Route("DataType/{contentTypeAlias}/propertyAlias/{propertyAlias}")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public object? GetDataTypeByAlias(
        string contentTypeAlias,
        string propertyAlias)
        => _umbracoService.GetDataTypeByAlias(contentTypeAlias, propertyAlias);

    [HttpGet]
    [Route("Metafields")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public IEnumerable<Metafield> GetMetafields()
        => _metafieldService.GetMetafields();

    [HttpGet]
    [Route("Languages")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public IEnumerable<object> GetLanguages()
        => _umbracoService.GetLanguages();

    [HttpGet]
    [Route("Languages/{id}")]
    [UmbracoUserAuthorize]
    public IEnumerable<object> GetLanguagesByNode([FromRoute] string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id == "0")
        {
            return _umbracoService.GetLanguages();
        }

        var stores = LoadStores(id);
        var supportedCultures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var store in stores)
        {
            foreach (var culture in store.Cultures)
            {
                if (!string.IsNullOrWhiteSpace(culture.Name))
                {
                    supportedCultures.Add(culture.Name);
                }
            }
        }

        var languages = _umbracoService.GetLanguages();

        if (languages == null)
        {
            return Array.Empty<object>();
        }

        if (supportedCultures.Count == 0)
        {
            return languages.ToList();
        }

        return languages.Where(language => supportedCultures.Contains(language.IsoCode)).ToList();
    }

    [HttpGet]
    [Route("Stores")]
    [UmbracoUserAuthorize]
    public async Task<IEnumerable<IStore>> GetAllStores()
    {
        return await _memoryCache.GetOrCreateAsync("AllStores", async cacheEntry =>
        {
            cacheEntry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(10);
            return API.Store.Instance.GetAllStores();
        });
    }

    [HttpGet]
    [Route("Stores/{id}")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public IEnumerable<IStore> GetStores([FromRoute] string id) => LoadStores(id);

    private IEnumerable<IStore> LoadStores(string id)
    {
        var allStores = API.Store.Instance.GetAllStores();
        var node = _nodeService.NodeById(id, true);
        if (node == null)
            return allStores;

        return FilterEnabledStores(node, allStores);
    }

    private IEnumerable<IStore> FilterEnabledStores(UmbracoContent node, IEnumerable<IStore> allStores)
    {
        var ancestors = node.ContentTypeAlias is "ekmOrderDiscount" or "ekmProductDiscount"
            or "ekmPaymentProvider" or "ekmShippingProvider"
            ? _nodeService.NodeAncestors(node.Id.ToString(), true) ?? Array.Empty<UmbracoContent>()
            : _nodeService.GetAllCatalogAncestors(node);
        return BackofficeStoreAvailability.FilterEnabledStores(node, ancestors, allStores);
    }

    /// <summary>
    /// Repopulates all Ekom cache
    /// </summary>
    /// <returns></returns>
    [HttpPost]
    [Route("Cache")]
    [UmbracoUserAuthorize]
    public bool PopulateCache()
    {
        _logger.LogInformation("Manual Ekom cache rebuild triggered by backoffice user {Username}.", User.Identity?.Name ?? "unknown");
        _cacheRefreshService.RefreshCache();

        return true;
    }

    /// <summary>
    /// Get Config
    /// </summary>
    [HttpGet]
    [Route("Config")]
    [UmbracoUserAuthorize]
    public Configuration GetConfig()
    {
        return _config;
    }

    /// <summary>Discover optional manager endpoints without calling an uninstalled plugin.</summary>
    [HttpGet]
    [Route("ManagerCapabilities")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public ManagerCapabilities GetManagerCapabilities()
    {
        var endpoints = _serviceProvider.GetService<EndpointDataSource>();
        return new ManagerCapabilities
        {
            PrintingAvailable = endpoints?.Endpoints.OfType<RouteEndpoint>().Any(endpoint =>
                string.Equals(endpoint.RoutePattern.RawText?.Trim('/'), "ekom/printer/manager/capabilities", StringComparison.OrdinalIgnoreCase)
                && endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Contains("GET") == true) == true,
        };
    }

    /// <summary>
    /// Get Stock By Store
    /// </summary>
    /// <returns></returns>
    [HttpGet]
    [Route("Stock/{id:Guid}/StoreAlias/{storeAlias}")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public decimal GetStockByStore(Guid id, string storeAlias)
    {
        return API.Stock.Instance.GetStock(id, storeAlias);
    }

    /// <summary>
    /// Get Stock 
    /// </summary>
    /// <returns></returns>
    [HttpGet]
    [Route("Stock/{id:Guid}")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public decimal GetStock(Guid id)
    {
        return API.Stock.Instance.GetStock(id);
    }

    [HttpGet]
    [Route("Prices/{id}/{propertyAlias}")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> GetPrices(string id, string propertyAlias, CancellationToken cancellationToken)
    {
        var node = _nodeService.NodeById(id, true);
        if (node == null) return NotFound();
        if (!_serviceProvider.GetRequiredService<ISecurityService>().CanEditPrices(node)) return StatusCode(403);
        if (!node.Properties.ContainsKey(propertyAlias)) return BadRequest("Unknown price property.");
        var prices = await _serviceProvider.GetRequiredService<API.Prices>()
            .GetAsync(node.Key, propertyAlias, cancellationToken).ConfigureAwait(false);
        var access = _serviceProvider.GetRequiredService<IManagerAccessService>();
        return Ok(prices.Where(x => access.CanAccessStore(x.StoreAlias)).ToList());
    }

    [HttpGet]
    [Route("PriceEditor/{id}/{propertyAlias}")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> GetPriceEditor(string id, string propertyAlias, CancellationToken cancellationToken)
    {
        var node = _nodeService.NodeById(id, true);
        if (node == null) return NotFound();
        if (!_serviceProvider.GetRequiredService<ISecurityService>().CanEditContent(node)) return StatusCode(403);
        if (!node.Properties.ContainsKey(propertyAlias)) return BadRequest("Unknown price property.");
        var access = _serviceProvider.GetRequiredService<IManagerAccessService>();
        var prices = await _serviceProvider.GetRequiredService<API.Prices>().GetAsync(node.Key, propertyAlias, cancellationToken).ConfigureAwait(false);
        return Ok(new
        {
            Prices = prices.Where(row => access.CanAccessStore(row.StoreAlias)).ToList(),
        });
    }

    [HttpPut]
    [Route("Prices/{id}/{propertyAlias}")]
    [UmbracoUserAuthorize]
    public async Task<IActionResult> SetPrice(string id, string propertyAlias, [FromBody] TablePriceRequest request, CancellationToken cancellationToken)
    {
        if (!_config.UseDatabasePrices) return BadRequest("Database prices are disabled.");
        if (!ModelState.IsValid || request?.Price == null) return BadRequest("A valid price is required.");
        var node = _nodeService.NodeById(id, true);
        if (node == null) return NotFound();
        if (!_serviceProvider.GetRequiredService<ISecurityService>().CanEditPrices(node)) return StatusCode(403);
        if (!node.Properties.ContainsKey(propertyAlias)) return BadRequest("Unknown price property.");
        if (!_serviceProvider.GetRequiredService<IManagerAccessService>().CanAccessStore(request.StoreAlias)) return StatusCode(403);
        var store = LoadStores(id).FirstOrDefault(x => string.Equals(x.Alias, request.StoreAlias, StringComparison.OrdinalIgnoreCase));
        if (store == null || !store.Currencies.Any(x => string.Equals(x.CurrencyValue, request.Currency, StringComparison.OrdinalIgnoreCase)))
            return BadRequest("Unknown store or currency.");
        try
        {
            await _serviceProvider.GetRequiredService<API.Prices>().SetPriceAsync(node.Key,
                request.StoreAlias, request.Currency, request.Price.Value, propertyAlias, cancellationToken).ConfigureAwait(false);
            return Ok();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete]
    [Route("Prices/{id}/{propertyAlias}/{storeAlias}/{currency}")]
    [UmbracoUserAuthorize]
    public async Task<IActionResult> RemovePrice(string id, string propertyAlias, string storeAlias, string currency, CancellationToken cancellationToken)
    {
        if (!_config.UseDatabasePrices) return BadRequest("Database prices are disabled.");
        var node = _nodeService.NodeById(id, true);
        if (node == null) return NotFound();
        if (!_serviceProvider.GetRequiredService<ISecurityService>().CanEditPrices(node)
            || !_serviceProvider.GetRequiredService<IManagerAccessService>().CanAccessStore(storeAlias)) return StatusCode(403);
        if (!node.Properties.ContainsKey(propertyAlias)) return BadRequest("Unknown price property.");
        await _serviceProvider.GetRequiredService<API.Prices>().RemovePriceAsync(node.Key, storeAlias, currency, propertyAlias, cancellationToken).ConfigureAwait(false);
        return Ok();
    }

    [HttpGet]
    [Route("WarehouseStock/{id:guid}")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<WarehouseStockEditorValue> GetWarehouseStock(Guid id, CancellationToken cancellationToken)
    {
        var node = _nodeService.NodeById(id, true);
        string sku = node?.GetValue("sku")?.Trim() ?? string.Empty;

        if (node == null || string.IsNullOrWhiteSpace(sku))
        {
            return new WarehouseStockEditorValue { Sku = sku };
        }

        var items = new List<WarehouseStockEditorItem>();
        foreach (var store in LoadStores(id.ToString()))
        {
            foreach (var warehouse in _warehouseDefinitionService.GetPublishedWarehouses(store.Alias))
            {
                WarehouseStockBalance? stock = await _warehouse
                    .GetAsync(store.Alias, warehouse.Key, sku, cancellationToken);

                items.Add(new WarehouseStockEditorItem
                {
                    StoreAlias = store.Alias,
                    WarehouseKey = warehouse.Key,
                    Code = warehouse.Code,
                    Name = warehouse.Name,
                    Visible = warehouse.Visible,
                    Balance = stock?.Balance,
                });
            }
        }

        return new WarehouseStockEditorValue
        {
            Sku = sku,
            Items = items,
        };
    }

    /// <summary>
    /// Increment stock count of item. 
    /// If PerStoreStock is configured, gets store from cache and updates relevant item.
    /// If no stock entry exists, creates a new one, then attempts to update.
    /// </summary>
    [HttpPatch]
    [Route("stock/{id:Guid}/value/{stock}")]
    [UmbracoUserAuthorize]
    public async Task<IActionResult> IncrementStock(Guid id, decimal stock)
    {
        try
        {
            await API.Stock.Instance.IncrementStockAsync(id, stock);

            return Ok();
        }
        catch (Exception ex)
        {
            var result = ExceptionHandler.Handle(ex);
            return result ?? StatusCode(500, "An unexpected error occurred.");
        }
    }


    /// <summary>
    /// Increment stock count of store item. 
    /// If no stock entry exists, creates a new one, then attempts to update.
    /// </summary>
    [HttpPatch]
    [Route("stock/{id:Guid}/StoreAlias/{storeAlias}/value/{stock}")]
    [UmbracoUserAuthorize]
    public async Task<IActionResult> IncrementStock(Guid id, string storeAlias, decimal stock)
    {
        try
        {
            await API.Stock.Instance.IncrementStockAsync(id, storeAlias, stock);

            return Ok();
        }
        catch (Exception ex) when (!(ex is HttpResponseException))
        {
            var result = ExceptionHandler.Handle(ex);
            return result ?? StatusCode(500, "An unexpected error occurred.");
        }
    }

    /// <summary>
    /// Sets stock count of item. 
    /// If PerStoreStock is configured, gets store from cache and updates relevant item.
    /// If no stock entry exists, creates a new one, then attempts to update.
    /// </summary>
    [HttpPut]
    [Route("stock/{id:Guid}/value/{stock}")]
    [UmbracoUserAuthorize]
    public async Task<IActionResult> SetStock(Guid id, decimal stock)
    {
        try
        {
            await API.Stock.Instance.SetStockAsync(id, stock);

            return Ok();
        }
        catch (Exception ex) when (!(ex is HttpResponseException))
        {
            var result = ExceptionHandler.Handle(ex);
            return result ?? StatusCode(500, "An unexpected error occurred.");
        }
    }

    /// <summary>
    /// Sets stock count of store item. 
    /// If no stock entry exists, creates a new one, then attempts to update.
    /// </summary>
    [HttpPut]
    [Route("stock/{id:Guid}/StoreAlias/{storeAlias}/value/{stock}")]
    [UmbracoUserAuthorize]
    public async Task<IActionResult> SetStock(Guid id, string storeAlias, decimal stock)
    {
        try
        {
            await API.Stock.Instance.SetStockAsync(id, storeAlias, stock);

            return Ok();
        }
        catch (Exception ex) when (!(ex is HttpResponseException))
        {
            var result = ExceptionHandler.Handle(ex);
            return result ?? StatusCode(500, "An unexpected error occurred.");
        }
    }

    /// <summary>
    /// Insert Coupon
    /// </summary>
    [HttpPost]
    [Route("coupon/{couponCode}/NumberAvailable/{numberAvailable}/discountId/{id:Guid}")]
    [UmbracoUserAuthorize]
    public async Task<IActionResult> InsertCoupon(string couponCode, int numberAvailable, Guid id, CancellationToken ct = default)
    {
        try
        {
            await _serviceProvider.GetRequiredService<OrderService>().InsertCouponCodeAsync(couponCode, numberAvailable, id, ct: ct);
            return Ok();
        }
        catch (Exception ex) when (!(ex is HttpResponseException))
        {
            if (ex.Message == "Duplicate coupon")
            {
                return Conflict("A coupon with this code already exists.");
            }

            var result = ExceptionHandler.Handle(ex);
            return result ?? StatusCode(500, "An unexpected error occurred.");
        }
    }

    /// <summary>
    /// Generate Coupons
    /// </summary>
    [HttpPost]
    [Route("coupon/generate/discountId/{id:Guid}")]
    [UmbracoUserAuthorize]
    public async Task<IActionResult> GenerateCoupons(Guid id, [FromBody] CouponGenerationRequest request, CancellationToken ct = default)
    {
        try
        {
            CouponGenerationResult result = await _serviceProvider.GetRequiredService<OrderService>().GenerateCouponCodesAsync(id, request, ct);
            return Ok(result);
        }
        catch (Exception ex) when (!(ex is HttpResponseException))
        {
            var result = ExceptionHandler.Handle(ex);
            return result ?? StatusCode(500, "An unexpected error occurred.");
        }
    }

    /// <summary>
    /// Export Coupons
    /// </summary>
    [HttpGet]
    [Route("coupon/export/discountId/{id:Guid}")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> ExportCoupons(Guid id, CancellationToken ct = default)
    {
        try
        {
            List<CouponData> coupons = await _serviceProvider.GetRequiredService<OrderService>().GetCouponsForDiscountAsync(id, ct);
            var csv = CreateCouponCsv(coupons);
            var fileName = $"coupons-{id:N}.csv";

            return File(Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
        }
        catch (Exception ex) when (!(ex is HttpResponseException))
        {
            var result = ExceptionHandler.Handle(ex);
            return result ?? StatusCode(500, "An unexpected error occurred.");
        }
    }

    /// <summary>
    /// Remove Coupon
    /// </summary>
    [HttpDelete]
    [Route("coupon/{couponCode}/discountId/{id:Guid}")]
    [UmbracoUserAuthorize]
    public async Task<IActionResult> RemoveCoupon(string couponCode, Guid id)
    {
        try
        {
            await _serviceProvider.GetRequiredService<OrderService>().RemoveCouponCodeAsync(couponCode, id);

            return Ok();
        }
        catch (Exception ex) when (!(ex is HttpResponseException))
        {
            var result = ExceptionHandler.Handle(ex);
            return result ?? StatusCode(500, "An unexpected error occurred.");
        }
    }

    /// <summary>
    /// Get Coupons for Discount
    /// </summary>
    [HttpGet]
    [Route("coupon/discountId/{id:Guid}")]
    [UmbracoUserAuthorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> GetCouponsForDiscount(Guid id, string query = "", int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        try
        {
            (List<CouponData> Data, int TotalPages) items = await _serviceProvider.GetRequiredService<OrderService>().GetCouponsForDiscountAsync(id, query, page, pageSize, ct);
            return Ok(items);
        }
        catch (Exception ex)
        {
            var result = ExceptionHandler.Handle(ex);
            return result ?? StatusCode(500, "An unexpected error occurred.");
        }
    }

    private static string CreateCouponCsv(IEnumerable<CouponData> coupons)
    {
        var builder = new StringBuilder();
        builder.AppendLine("CouponCode,NumberAvailable,Date");

        foreach (CouponData coupon in coupons)
        {
            builder
                .Append(EscapeCsv(coupon.CouponCode))
                .Append(',')
                .Append(coupon.NumberAvailable)
                .Append(',')
                .Append(EscapeCsv(coupon.Date.ToString("O")))
                .AppendLine();
        }

        return builder.ToString();
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (!value.Contains(',') && !value.Contains('"') && !value.Contains('\n'))
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
