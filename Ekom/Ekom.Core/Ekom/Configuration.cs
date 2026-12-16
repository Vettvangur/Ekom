using Ekom.Cache;
using Ekom.Models;
using Ekom.Utilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
namespace Ekom;

/// <summary>
/// Controls configuration of Ekom
/// </summary>
public class Configuration
{
    internal CacheRebuildCoordinator CacheRebuild { get; } = new();

    readonly IConfiguration _configuration;
    private List<CharCollection> _charCollectionsCache;
    public Configuration(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    /// <summary>The installed Ekom package version, without source-control metadata.</summary>
    public string EkomVersion => typeof(Configuration).Assembly
        .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
        .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
        .FirstOrDefault()?.InformationalVersion.Split('+')[0]
        ?? typeof(Configuration).Assembly.GetName().Version?.ToString() ?? string.Empty;

    public static IServiceProvider Resolver { get; set; }

    /// <summary>
    /// This IServiceProvider is a root scope provider,
    /// that means any services and their dependencies can only be singletons/transients.
    /// If any services resolved with this root scope provider require scoped lifetime services,
    /// get yourself an HttpContext (with an accessor) and RequestServices.GetService them.
    /// </summary>
    public static Configuration Instance => Resolver.GetService<Configuration>();

    /// <summary>Use EkomPrice overrides instead of publishing nodes for price changes. Default: false.</summary>
    public virtual bool UseDatabasePrices => _configuration.GetValue<bool>("Ekom:UseDatabasePrices");

    /// <summary>Automatically close paid, fully fulfilled orders; a per-store value overrides the global default.</summary>
    public virtual bool AutoClosePaidAndFulfilledOrders(string storeAlias)
        => _configuration.GetValue<bool?>($"Ekom:Stores:{storeAlias}:AutoClosePaidAndFulfilledOrders")
            ?? _configuration.GetValue<bool?>("Ekom:AutoClosePaidAndFulfilledOrders") ?? true;

    internal const string Cookie_UmbracoDomain = "EkomUmbracoDomain";
    public static string ImportAliasIdentifier => "ekmIdentifier";
    /// <summary>The property the import keeps its change-detection value in.</summary>
    public static string ImportAliasComparer => "ekmComparer";
    /// <summary>The older alias of <see cref="ImportAliasComparer"/>. Used on a type that does not have the new one.</summary>
    public static string ImportAliasLegacyComparer => "comparer";
    public static string EkmRequestKey = "umbrtmche-ekmRequest";

    /// <summary>
    /// Ekom:PerStoreStock
    /// Controls which stock cache to will be used. Per store or per Product/Variant.
    /// </summary>
    public virtual bool PerStoreStock
    {
        get
        {
            string? value = _configuration["Ekom:PerStoreStock"];

            return value?.ConvertToBool() ?? false;
        }
    }

    /// <summary>
    /// Ekom:ExamineSearchIndex
    /// Overrides the default of ExternalSearcher
    /// </summary>
    public virtual string ExamineSearchIndex
    {
        get
        {
            string? value = _configuration["Ekom:ExamineSearchIndex"];

            return value ?? "ExternalIndex";
        }
    }

    /// <summary>
    /// Ekom:ExamineSearchNormalizedFields
    /// Fields that should be duplicated into normalized Examine fields for more forgiving search.
    /// </summary>
    public virtual IReadOnlyList<string> ExamineSearchNormalizedFields
    {
        get
        {
            return _configuration.GetSection("Ekom:ExamineSearchNormalizedFields").Get<string[]>()
                ?? ["nodeName", "title", "pageTitle", "sku", "searchTags", "summary", "description"];
        }
    }

    /// <summary>
    /// Ekom:Search:PublicFields
    /// Index fields that anonymous callers of the catalog HTTP API may search.
    /// Requests naming other fields have those fields ignored.
    /// </summary>
    public virtual IReadOnlyList<string> PublicSearchFields
    {
        get
        {
            return _configuration.GetSection("Ekom:Search:PublicFields").Get<string[]>()
                ?? ["nodeName", "sku", "title", "description", "searchTags", "id"];
        }
    }

    /// <summary>
    /// Ekom:Api:MaxRequestBodySize
    /// Largest request body, in bytes, accepted by the public storefront routes
    /// (order, checkout, catalog, provider, api and order-discounts). 0 disables the cap.
    /// </summary>
    public virtual long MaxPublicRequestBodySize
        => _configuration.GetValue<long?>("Ekom:Api:MaxRequestBodySize") ?? 128_000;

    /// <summary>
    /// Umbraco:CMS:RequestHandler:CharCollection
    /// Gets the Umbraco CharCollection
    /// </summary>
    public virtual List<CharCollection> CharCollections
    {
        get
        {
            if (_charCollectionsCache != null)
            {
                return _charCollectionsCache;
            }

            _charCollectionsCache = _configuration.GetSection("Umbraco:CMS:RequestHandler:UserDefinedCharCollection").Get<List<CharCollection>>() ?? new List<CharCollection>();

            return _charCollectionsCache;
        }
    }

    public class CharCollection
    {
        public string Char { get; set; }
        public string Replacement { get; set; }
    }

    /// <summary>
    /// Ekom:ShareBasket
    /// This will allow baskets to be shared between stores but we aware that it requires the same currencies to be available cross stores or it will break down.
    /// </summary>
    public virtual bool ShareBasketBetweenStores
    {
        get
        {
            string? value = _configuration["Ekom:ShareBasket"];

            return value?.ConvertToBool() ?? false;
        }
    }

    public virtual bool ApplyVatOnShipping
    {
        get
        {
            string? value = _configuration["Ekom:ApplyVatOnShipping"];

            return value?.ConvertToBool() ?? false;
        }
    }

    public HeadlessConfig? HeadlessConfig()
    {
        IConfigurationSection headlessSection = _configuration.GetSection("Ekom:Headless");

        if (!headlessSection.Exists())
        {
            return null;
        }

        var headlessConfig = headlessSection.Get<HeadlessConfig>();

        if (headlessConfig == null || !headlessConfig.ReValidateApis.Any())
        {
            return null;
        }

        return headlessConfig;
    }

    /// <summary>
    /// Ekom:AbsoluteUrls
    /// This will set all backoffice urls to absolute to work better with multi site setup
    /// </summary>
    public virtual bool AbsoluteUrls
    {
        get
        {
            string? value = _configuration["Ekom:AbsoluteUrls"];

            return value?.ConvertToBool() ?? false;
        }
    }

    public virtual OrderBy DefaultProductOrderBy
    {
        get
        {
            string? value = _configuration["Ekom:DefaultProductOrderBy"];
            if (string.IsNullOrEmpty(value))
            {
                return OrderBy.DateDesc;
            }
            if (Enum.TryParse<OrderBy>(value, out OrderBy orderBy))
            {
                return orderBy;
            }
            return OrderBy.DateDesc;
        }
    }

    /// <summary>
    /// Ekom:BasketCookieLifetime
    /// Set how many days the order cookie should live, Default 1 day
    /// </summary>
    public virtual double BasketCookieLifetime
    {
        get
        {
            string? value = _configuration["Ekom:BasketCookieLifetime"];

            double _value = 1;

            if (double.TryParse(value, out double __value))
            {
                _value = __value;
            }

            return _value;
        }
    }
    /// <summary>
    /// Ekom:GlobalCatalog
    /// If true if the catalog item is not found in current store we try to find it in all other stores.
    /// </summary>
    public virtual bool GlobalCatalog
    {
        get
        {
            return _configuration["Ekom:GlobalCatalog"]?.ConvertToBool() ?? false;
        }
    }

    /// <summary>
    /// Ekom:CustomImage
    /// Overrides the default of images
    /// </summary>
    public virtual string CustomImage
    {
        get
        {
            string? value = _configuration["Ekom:CustomImage"];

            return value ?? "images";
        }
    }

    /// <summary>
    /// Ekom:Manager:OrderStatusFireEventsByDefault
    /// Default for manager status-change events. Null preserves the existing
    /// list (true) and detail (false) defaults.
    /// </summary>
    public virtual bool? ManagerOrderStatusFireEventsByDefault =>
        _configuration.GetValue<bool?>("Ekom:Manager:OrderStatusFireEventsByDefault");

    /// <summary>
    /// Ekom:Manager:SectionAccessGroup Access Groups
    /// Section Group alias acess rules, comma sepereated
    /// </summary>
    public virtual string[] ManangerAccessGroup
    {
        get
        {
            var groups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string? value = _configuration["Ekom:Manager:SectionAccessGroup"];

            if (!string.IsNullOrEmpty(value))
            {
                foreach (string group in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    groups.Add(group);
                }
            }

            foreach (IConfigurationSection storeSection in _configuration.GetSection("Ekom:Manager:StoreGroupPermissions").GetChildren())
            {
                foreach (IConfigurationSection groupSection in storeSection.GetChildren())
                {
                    string? group = groupSection.Value;

                    if (!string.IsNullOrWhiteSpace(group))
                    {
                        groups.Add(group.Trim());
                    }
                }
            }

            if (groups.Count > 0)
            {
                return groups.ToArray();
            }

            //Backward compatibility

            value = _configuration["Ekom:SectionAccessRules"];

            if (!string.IsNullOrEmpty(value))
            {
                return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            }

            return [];
        }
    }

    /// <summary>
    /// Ekom:CategoryRootLevel
    /// Umbraco level value. Minimum level value for categories in umbraco hierarchy.
    /// </summary>
    public virtual int CategoryRootLevel
    {
        get
        {
            return int.Parse(_configuration["Ekom:CategoryRootLevel"] ?? "3");
        }
    }

    /// <summary>
    /// Time we give the user to complete checkout.
    /// Give value in minutes when overriding default
    /// </summary>
    public virtual TimeSpan ReservationTimeout
        => GetReservationTimeout(null);

    public virtual bool ReservationsEnabled
        => IsReservationsEnabled(null);

    public virtual TimeSpan GetReservationTimeout(string? storeAlias)
        => TimeSpan.FromMinutes(double.Parse(GetStoreReservationSetting(storeAlias, "Timeout")
            ?? _configuration["Ekom:Reservations:Timeout"]
            ?? _configuration["Ekom:ReservationTimeout"] ?? "30", System.Globalization.CultureInfo.InvariantCulture));

    public virtual bool IsReservationsEnabled(string? storeAlias)
        => bool.TryParse(GetStoreReservationSetting(storeAlias, "Enabled")
            ?? _configuration["Ekom:Reservations:Enabled"], out var enabled) && enabled;

    private string? GetStoreReservationSetting(string? storeAlias, string setting)
        => string.IsNullOrWhiteSpace(storeAlias) ? null : _configuration[$"Ekom:Reservations:Stores:{storeAlias}:{setting}"];

    /// <summary>
    /// </summary>
    public virtual Rounding VatCalculationRounding
    {
        get
        {
            string? configVal = _configuration["Ekom:VatCalcRounding"];

            if (!Enum.TryParse(configVal, out Rounding preferredRounding))
            {
                // Default
                preferredRounding = Rounding.AwayFromZero;
            }

            return preferredRounding;
        }
    }

    public virtual VatIncludedPerUnitPolicy VatIncludedPerUnitPolicy
    {
        get
        {
            string? configVal = _configuration["Ekom:VatIncludedPerUnitPolicy"];

            if (!Enum.TryParse(configVal, out VatIncludedPerUnitPolicy preferredRounding))
            {
                // Default
                preferredRounding = VatIncludedPerUnitPolicy.PreserveStickerGross;
            }

            return preferredRounding;
        }
    }

    public virtual VatRoundingScope VatRoundingScope
    {
        get
        {
            string? configVal = _configuration["Ekom:VatRoundingScope"];

            if (!Enum.TryParse(configVal, out VatRoundingScope preferredRoundingScope))
            {
                // Default
                preferredRoundingScope = VatRoundingScope.PerUnit;
            }

            // PerLineVat is opt-in by name only. Before it existed, "2" calculated as PerTotal.
            if (preferredRoundingScope == VatRoundingScope.PerLineVat
                && !string.Equals(configVal?.Trim(), nameof(VatRoundingScope.PerLineVat), StringComparison.Ordinal))
            {
                preferredRoundingScope = VatRoundingScope.PerTotal;
            }

            return preferredRoundingScope;
        }
    }

    /// <summary>
    /// Ekom:ChargedAmountRounding. Rounds ChargedAmount to whole ISK in ISK stores. The difference is
    /// exposed as IOrderInfo.ChargedAmountRounding and is not VAT. Default None (no rounding).
    /// An unknown or undefined value is treated as None.
    /// </summary>
    public virtual Rounding ChargedAmountRounding
    {
        get
        {
            string? configVal = _configuration["Ekom:ChargedAmountRounding"];

            return Enum.TryParse(configVal, out Rounding rounding) && Enum.IsDefined(rounding)
                ? rounding
                : Rounding.None;
        }
    }

    /// <summary>
    /// Ekom:UserBasket
    /// Single basket per user, not saved in session or cookie, only on the member under "orderId".
    /// </summary>
    public virtual bool UserBasket
    {
        get
        {
            string? value = _configuration["Ekom:UserBasket"];

            return value.ConvertToBool();
        }
    }

    /// <summary>
    /// Used by MailService, defaults to umbracoSettings.config configured email
    /// </summary>
    public virtual string? EmailNotifications
        => _configuration["Ekom:EmailNotifications"];

    /// <summary>
    /// </summary>
    public virtual bool DisableStock
        => _configuration["Ekom:DisableStock"]?.ConvertToBool() ?? false;

    /// <summary>
    /// Lists in initialization order all caches and the document type alias of
    /// the object they cache.
    /// This object is lazy initialized to make sure that all types have been registered with IoC container
    /// before we attempt to resolve.
    /// 
    /// The order in this list is important as addition and removal from caches triggers updates on succeeding caches.
    /// </summary>
    internal virtual Lazy<List<ICache>> CacheList { get; } = new Lazy<List<ICache>>(()
        => new List<ICache>
        {
            { Resolver.GetService<IStoreDomainCache>() },
            { Resolver.GetService<IBaseCache<IStore>>() },
            { Resolver.GetService<IPerStoreIndexedCache<ICategory>>() },
            { Resolver.GetService<IPerStoreCache<IProductDiscount>>() },
            { Resolver.GetService<IPerStoreIndexedCache<IProduct>>() },
            { Resolver.GetService<IPerStoreIndexedCache<IVariant>>() },
            { Resolver.GetService<IPerStoreIndexedCache<IVariantGroup>>() },
            { Resolver.GetService<IBaseCache<IZone>>() },
            { Resolver.GetService<IPerStoreCache<IPaymentProvider>>() },
            { Resolver.GetService<IPerStoreCache<IShippingProvider>>() },
            { Resolver.GetService<IPerStoreCache<IDiscount>>() },
        }
    );

    /// <summary> 
    /// Returns all <see cref="ICache"/> in the sequence succeeding the given cache 
    /// </summary> 
    internal IEnumerable<ICache> Succeeding(ICache cache)
    {
        int indexOf = CacheList.Value.FindIndex(x => x == cache);

        return CacheList.Value.Skip(indexOf + 1);
    }

    internal const string DiscountStockTableName = "EkomDiscountStock";

    internal static readonly TimeSpan orderInfoCacheTime = TimeSpan.FromDays(1);

    /// <summary>
    /// Useful for Azure app services which sometimes do not include the correct currency symbol
    /// </summary>
    public static CultureInfo IsCultureInfo
    {
        get
        {
            CultureInfo ci = new CultureInfo("is-IS");
            ci.NumberFormat.CurrencySymbol = "kr";
            return ci;
        }
    }
}
