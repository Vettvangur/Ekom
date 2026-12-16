using Ekom.Events;
using Ekom.Services;
using Ekom.Utilities;
using Microsoft.Extensions.DependencyInjection;

namespace Ekom.Models;

public class ProductResponse
{
    public ProductResponse()
    {
        Products = Enumerable.Empty<IProduct>();
        ProductCount = 0;
        TotalProductCount = 0;
        Filters = Enumerable.Empty<MetafieldGrouped>();
    }

    /// <summary>
    /// Backwards compatible ctor (sync pipeline; no cancellation).
    /// </summary>
    public ProductResponse(
        IEnumerable<IProduct> products,
        ProductQuery? query = null,
        IProductFilterService? filterService = null,
        ICategory? category = null)
        : this()
    {
        // sync event raiser (no blocking)
        BuildCoreAsync(
            products,
            query,
            filterService,
            category,
            storeAlias: null,
            raiseBeforeReturnProducts: static (p, _) => new ValueTask<IEnumerable<IProduct>>(CatalogEvents.RaiseOnBeforeReturnProducts(p)),
            ct: CancellationToken.None
        ).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Build a response with explicit store context for the filter service.
    /// </summary>
    public ProductResponse(
        IEnumerable<IProduct> products,
        ProductQuery? query,
        IProductFilterService? filterService,
        ICategory? category,
        string storeAlias)
        : this()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storeAlias);
        BuildCoreAsync(
            products,
            query,
            filterService,
            category,
            storeAlias: storeAlias,
            raiseBeforeReturnProducts: static (p, _) => new ValueTask<IEnumerable<IProduct>>(CatalogEvents.RaiseOnBeforeReturnProducts(p)),
            ct: CancellationToken.None
        ).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Preferred async factory (async-first events + cancellation).
    /// </summary>
    public static async Task<ProductResponse> CreateAsync(
        IEnumerable<IProduct> products,
        ProductQuery? query = null,
        IProductFilterService? filterService = null,
        ICategory? category = null,
        CancellationToken ct = default)
    {
        var pr = new ProductResponse();

        await pr.BuildCoreAsync(
            products,
            query,
            filterService,
            category,
            storeAlias: null,
            raiseBeforeReturnProducts: static (p, token) => CatalogEvents.RaiseOnBeforeReturnProductsAsync(p, token),
            ct: ct
        );

        return pr;
    }

    /// <summary>
    /// Build an async response with explicit store context for the filter service.
    /// </summary>
    public static async Task<ProductResponse> CreateAsync(
        IEnumerable<IProduct> products,
        ProductQuery? query,
        IProductFilterService? filterService,
        ICategory? category,
        string storeAlias,
        CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storeAlias);
        var pr = new ProductResponse();

        await pr.BuildCoreAsync(
            products,
            query,
            filterService,
            category,
            storeAlias: storeAlias,
            raiseBeforeReturnProducts: static (p, token) => CatalogEvents.RaiseOnBeforeReturnProductsAsync(p, token),
            ct: ct
        );

        return pr;
    }

    // =========================
    // Public result properties
    // =========================
    public IEnumerable<IProduct> Products { get; set; }
    public int? PageCount { get; set; }
    public int? PageSize { get; set; }
    public int? Page { get; set; }
    public int ProductCount { get; set; }
    public int TotalProductCount { get; set; }

    /// <summary>True when a search could not be completed. No provider details are exposed.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Ignore)]
    public bool SearchUnavailable { get; internal set; }

    public IEnumerable<MetafieldGrouped> Filters { get; set; } = new List<MetafieldGrouped>();

    public Dictionary<string, List<PropertySelectorValue>> PropertySelectors { get; } = new();

    // =========================
    // Single shared pipeline
    // =========================
    private async Task BuildCoreAsync(
        IEnumerable<IProduct> products,
        ProductQuery? query,
        IProductFilterService? filterService,
        ICategory? category,
        string? storeAlias,
        Func<IEnumerable<IProduct>, CancellationToken, ValueTask<IEnumerable<IProduct>>> raiseBeforeReturnProducts,
        CancellationToken ct)
    {
        IEnumerable<IProduct> working;

        // Preserve your "query == null" behavior
        if (query == null)
        {
            var baseList = products as List<IProduct> ?? products.ToList();
            working = baseList;

            if (filterService != null)
                working = await ApplyFilterServiceAsync(filterService, baseList, query: null, category, storeAlias, ct);

            working = await raiseBeforeReturnProducts(working, ct);

            Products = working;
            ProductCount = baseList.Count;
            TotalProductCount = ProductCount;
            return;
        }

        // Materialize once
        working = products as List<IProduct> ?? products.ToList();

        // Functional-ish pipeline composition
        working = StepPropertySelectors(working, query);
        working = StepFiltersVisibleAll(working, query);

        working = StepApplyMetaAndPropertyFilters(working, query);

        working = await StepApplySearchAsync(working, query, ct);

        working = StepFiltersVisibleNotAll(working, query);

        working = await StepApplyFilterServiceAndEventsAsync(working, query, filterService, category, storeAlias, raiseBeforeReturnProducts, ct);

        working = StepApplyQueryPredicate(working, query);
        working = StepFilterOutZeroPrice(working, query);

        // Materialize once for counts/sort/paging
        var finalList = working as List<IProduct> ?? working.ToList();

        TotalProductCount = finalList.Count;

        if (query.OrderBy != Utilities.OrderBy.NoOrder)
            finalList = OrderBy(finalList, query.OrderBy ?? Configuration.Instance.DefaultProductOrderBy).ToList();

        ProductCount = finalList.Count;

        ApplyPaging(finalList, query);
    }

    // =========================
    // Steps
    // =========================

    private IEnumerable<IProduct> StepPropertySelectors(IEnumerable<IProduct> working, ProductQuery query)
    {
        if (query.PropertySelectors?.Any() != true)
            return working;

        foreach (var selector in query.PropertySelectors.Where(s => !string.IsNullOrEmpty(s.Key)))
        {
            if (selector.Key.Equals("category", StringComparison.OrdinalIgnoreCase))
            {
                PropertySelectors[selector.Key] = BuildCategorySelectorValues(working);
                continue;
            }

            var sep = query.PropertySelectorsSeparator ?? string.Empty;

            var values = working
                .SelectMany(p => p.GetValue(selector.Key, selector.Value)?
                    .Split(new[] { sep }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(v => v.Trim())
                    ?? Array.Empty<string>())
                .Where(v => !string.IsNullOrEmpty(v))
                .GroupBy(v => v)
                .Select(g => new PropertySelectorValue
                {
                    Value = g.Key,
                    Title = g.Key,
                    Count = g.Count(),
                })
                .ToList();

            PropertySelectors[selector.Key] = values;
        }

        return working;
    }

    private static List<PropertySelectorValue> BuildCategorySelectorValues(IEnumerable<IProduct> products)
    {
        return products
            .SelectMany(product => product.Categories
                .Concat(product.CategoryAncestors)
                .GroupBy(category => category.Id)
                .Select(group => group.First()))
            .GroupBy(category => category.Id)
            .Select(group =>
            {
                var category = group.First();

                return new PropertySelectorValue
                {
                    Id = category.Id,
                    Value = category.Id.ToString(),
                    Title = category.Title,
                    Count = group.Count(),
                };
            })
            .OrderBy(x => x.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private IEnumerable<IProduct> StepFiltersVisibleAll(IEnumerable<IProduct> working, ProductQuery query)
    {
        if (!query.AllFiltersVisible)
            return working;

        var products = working as List<IProduct> ?? working.ToList();
        Filters = new ComputedOnce<MetafieldGrouped>(() => products.Filters());
        return products;
    }

    private IEnumerable<IProduct> StepApplyMetaAndPropertyFilters(IEnumerable<IProduct> working, ProductQuery query)
    {
        if (query.MetaFilters?.Any() == true || query.PropertyFilters?.Any() == true)
            return working.Filter(query);

        return working;
    }

    private async Task<IEnumerable<IProduct>> StepApplySearchAsync(IEnumerable<IProduct> working, ProductQuery query, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(query.SearchQuery))
            return working;

        ct.ThrowIfCancellationRequested();

        using var scope = Configuration.Resolver.CreateScope();
        var searchService = scope.ServiceProvider.GetService<ICatalogSearchService>();

        if (searchService == null)
        {
            SearchUnavailable = true;
            return Enumerable.Empty<IProduct>();
        }

        var request = new SearchRequest
        {
            SearchQuery = query.SearchQuery,
            NodeTypeAlias = ["ekmProduct", "ekmCategory", "ekmVariant"],
            SearchFields = query.SearchFields,
        };
        IEnumerable<int> ids;
        if (searchService is IProductMatchSearch grouped)
        {
            var matches = await grouped.GetProductMatchesAsync(request, ct).ConfigureAwait(false);
            if (matches == null)
            {
                SearchUnavailable = true;
                return Enumerable.Empty<IProduct>();
            }
            ids = matches;
        }
        else
        {
            var result = await searchService.ProductQueryAsync(request, ct).ConfigureAwait(false);
            if (result.Total <= 0) return Enumerable.Empty<IProduct>();
            ids = result.Ids;
        }

        var idSet = ids is HashSet<int> hs ? hs : new HashSet<int>(ids);
        return working.Where(p => idSet.Contains(p.Id));
    }

    private IEnumerable<IProduct> StepFiltersVisibleNotAll(IEnumerable<IProduct> working, ProductQuery query)
    {
        if (query.AllFiltersVisible)
            return working;

        // The facets and the result both read this set. Materialize it so the meta, property and
        // search filters above run once instead of again when the facets are enumerated.
        var products = working as List<IProduct> ?? working.ToList();
        Filters = new ComputedOnce<MetafieldGrouped>(() => products.Filters());
        return products;
    }

    private async Task<IEnumerable<IProduct>> StepApplyFilterServiceAndEventsAsync(
        IEnumerable<IProduct> working,
        ProductQuery query,
        IProductFilterService? filterService,
        ICategory? category,
        string? storeAlias,
        Func<IEnumerable<IProduct>, CancellationToken, ValueTask<IEnumerable<IProduct>>> raiseBeforeReturnProducts,
        CancellationToken ct)
    {
        if (filterService != null && query.RaiseEvents)
            working = await ApplyFilterServiceAsync(filterService, working, query, category, storeAlias, ct);

        if (query.RaiseEvents)
            working = await raiseBeforeReturnProducts(working, ct);

        return working;
    }

    private static IEnumerable<IProduct> StepApplyQueryPredicate(IEnumerable<IProduct> working, ProductQuery query)
        => query.Filter != null ? working.Where(query.Filter) : working;

    private static IEnumerable<IProduct> StepFilterOutZeroPrice(IEnumerable<IProduct> working, ProductQuery query)
    {
        if (!query.FilterOutZeroPriceProducts)
            return working;

        return working.Where(p =>
        {
            var pv = p.PrimaryVariant;
            var price = pv?.Price ?? p.Price;
            return price?.Value > 0;
        });
    }

    private void ApplyPaging(List<IProduct> finalList, ProductQuery query)
    {
        if (query.PageSize.HasValue && query.Page.HasValue)
        {
            var pageSize = query.PageSize.Value;
            var page = query.Page.Value;

            PageSize = pageSize;
            Page = page;

            PageCount = (finalList.Count + pageSize - 1) / pageSize;

            Products = finalList
                .Skip((page - 1) * pageSize)
                .Take(pageSize);
        }
        else
        {
            Products = finalList;
        }
    }

    // =========================
    // Cancellation-propagated adapters
    // =========================

    private static async ValueTask<IEnumerable<IProduct>> ApplyFilterServiceAsync(
        IProductFilterService filterService,
        IEnumerable<IProduct> products,
        ProductQuery? query,
        ICategory? category,
        string? storeAlias,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var filtered = storeAlias is null
            ? await filterService.ApplyFiltersAsync(products, query, category, ct)
            : await filterService.ApplyFiltersAsync(products, query, category, storeAlias, ct);

        ct.ThrowIfCancellationRequested();
        return filtered;
    }

    // Unlike ProductQuery.Page, SearchRequest.Page is a zero-based offset. Keep that
    // contract and return the corresponding one-based page number with the filtered total.
    internal void ApplySearchPaging(SearchRequest request)
    {
        var offset = Math.Max(0, request.Page ?? 0);
        var size = request.PageSize is > 0 ? request.PageSize.Value : 500;
        PageSize = size;
        Page = (int)Math.Min(int.MaxValue, 1L + offset / size);
        PageCount = (int)((TotalProductCount + (long)size - 1) / size);
        var page = Products.Skip(offset).Take(size).ToList();
        Products = page;
        ProductCount = page.Count;
    }

    // =========================
    // OrderBy
    // =========================
    private IEnumerable<IProduct> OrderBy(IEnumerable<IProduct> products, OrderBy orderBy)
    {
        if (orderBy == Utilities.OrderBy.TitleAsc)
            return products.OrderBy(x => x.Title);

        if (orderBy == Utilities.OrderBy.TitleDesc)
            return products.OrderByDescending(x => x.Title);

        if (orderBy == Utilities.OrderBy.PriceAsc)
        {
            return products.OrderBy(p =>
            {
                var pv = p.PrimaryVariant;
                return (pv?.Price?.Value ?? p.OriginalPrice?.Value) ?? 0m;
            });
        }

        if (orderBy == Utilities.OrderBy.PriceDesc)
        {
            return products.OrderByDescending(p =>
            {
                var pv = p.PrimaryVariant;
                return (pv?.Price?.Value ?? p.OriginalPrice?.Value) ?? 0m;
            });
        }

        if (orderBy == Utilities.OrderBy.DateAsc)
            return products.OrderBy(x => x.CreateDate);

        if (orderBy == Utilities.OrderBy.DateDesc)
            return products.OrderByDescending(x => x.CreateDate);

        if (orderBy == Utilities.OrderBy.UmbracoSortOrderAsc)
            return products.OrderBy(x => x.SortOrder);

        if (orderBy == Utilities.OrderBy.UmbracoSortOrderDesc)
            return products.OrderByDescending(x => x.SortOrder);

        if (orderBy == Utilities.OrderBy.SkuAsc)
            return products.OrderBy(x => x.SKU);

        if (orderBy == Utilities.OrderBy.SkuDesc)
            return products.OrderByDescending(x => x.SKU);

        if (orderBy == Utilities.OrderBy.Score)
        {
            return products.OrderByDescending(x =>
            {
                var scoreValue = x.GetValue("score");
                if (string.IsNullOrEmpty(scoreValue))
                    return double.MinValue;

                return double.TryParse(scoreValue, out var score) ? score : double.MinValue;
            });
        }

        return products.OrderBy(x => x.SortOrder);
    }
}

/// <summary>
/// Facets stay deferred, as callers that only read the products should not pay for them, but
/// are calculated a single time however often they are enumerated.
/// </summary>
internal sealed class ComputedOnce<T>(Func<IEnumerable<T>> compute) : IEnumerable<T>
{
    private readonly Lazy<List<T>> _items = new(() => compute().ToList());

    public IEnumerator<T> GetEnumerator() => _items.Value.GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

public class PropertySelectorValue
{
    public int? Id { get; set; }
    public string Value { get; set; } = string.Empty;
    public string? Title { get; set; }
    public int Count { get; set; }
}
