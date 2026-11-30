using Ekom.Cache;
using Ekom.Services;
using Ekom.Utilities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using System.Globalization;
using System.Xml.Serialization;

namespace Ekom.Models;

/// <summary>
/// Ekom Store, used to f.x. have seperate products and entities per store.
/// </summary>
public class Store : NodeEntity, IStore
{
    /// <summary>
    /// Usually a two letter code, f.x. EU/IS/DK
    /// </summary>
    public virtual string Alias => Properties["nodeName"];


    [System.Text.Json.Serialization.JsonIgnore]
    [Newtonsoft.Json.JsonIgnore]
    [XmlIgnore]
    public virtual UmbracoContent? StoreRootNode { get; set; }
    public virtual int StoreRootNodeId
    {
        get
        {
            if (StoreRootNode != null)
            {
                return StoreRootNode.Id;
            }
            return 0;
        }
    }
    public virtual IEnumerable<UmbracoDomain> Domains { get; } = new List<UmbracoDomain>();
    public virtual bool VatIncludedInPrice => Properties["vatIncludedInPrice"].ConvertToBool();
    public virtual string OrderNumberTemplate => GetValue("orderNumberTemplate");
    public virtual string OrderNumberPrefix => GetValue("orderNumberPrefix");
    public virtual string UrlPrefix(string culture)
    {
        var value = GetValue("urlPrefix", culture);
        if (string.IsNullOrWhiteSpace(value))
            return value;

        // Ensure it starts with "/" and does NOT end with "/"
        if (!value.StartsWith("/"))
            value = "/" + value;

        if (value.Length > 1 && value.EndsWith("/"))
            value = value.TrimEnd('/');

        return value;
        
    }

    public virtual string Url { get; }


    public virtual CultureInfoDto Culture
    {
        get
        {
            HttpContext? httpContext = Configuration.Resolver.GetService<IHttpContextAccessor>()?.HttpContext;

            CultureInfo? culture = httpContext?.Request.HttpContext.Features.Get<IRequestCultureFeature>()?.RequestCulture.Culture;

            if (culture != null)
            {
                var c = Cultures.FirstOrDefault(x => x.Name == culture.Name);

                if (c != null)
                {
                    return c;
                }
            }

            return Cultures.FirstOrDefault() ?? new CultureInfoDto() {  Name = "en-US" };
        }
    }

    public virtual List<CultureInfoDto> Cultures
    {
        get
        {
            var cultures = GetConfiguredCultureNames();
            if (cultures.Count == 0)
            {
                cultures = Domains.Select(domain => domain.LanguageIsoCode)
                    .Where(culture => !string.IsNullOrWhiteSpace(culture))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            if (cultures.Count == 0 && Properties.TryGetValue("culture", out var legacyCulture)
                && !string.IsNullOrWhiteSpace(legacyCulture))
            {
                var info = new CultureInfo(legacyCulture);
                return new List<CultureInfoDto>
                {
                    CultureInfoDto.From(info.TwoLetterISOLanguageName == "is" ? Configuration.IsCultureInfo : info),
                };
            }

            return cultures.Select(culture => CultureInfoDto.From(new CultureInfo(culture))).ToList();
        }
    }

    private List<string> GetConfiguredCultureNames()
    {
        if (!Properties.TryGetValue("cultures", out var cultures) || string.IsNullOrWhiteSpace(cultures))
        {
            return new List<string>();
        }

        return cultures.Split(["\r\n", "\n", "\r"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(culture => new CultureInfo(culture).Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public virtual CurrencyModel Currency
    {
        get
        {
            return GetCurrentCurrency();
        }
    }

    public virtual bool UserBasket
    {
        get
        {
            return Properties.ContainsKey("userBasket") ? Properties.GetValue("userBasket").IsBoolean() : Configuration.Instance.UserBasket;
        }
    }

    public virtual bool ShareBasketBetweenStores
    {
        get
        {
            return Properties.ContainsKey("shareBasketBetweenStores") ? Properties.GetValue("shareBasketBetweenStores").IsBoolean() : Configuration.Instance.ShareBasketBetweenStores;
        }
    }

    public virtual bool ApplyVatOnShipping
    {
        get
        {
            return Properties.ContainsKey("applyVatOnShipping") ? Properties.GetValue("applyVatOnShipping").IsBoolean() : Configuration.Instance.ApplyVatOnShipping;
        }
    }

    public CurrencyModel GetCurrentCurrency()
    {
        return CookieHelper.GetCurrencyCookieValue(Currencies, Alias);
    }

    private sealed record ParsedCurrencies(string Json, List<CurrencyModel> Currencies);

    // Every price read asks for the store currency, parse the currency value once instead of per read.
    private ParsedCurrencies? _parsedCurrencies;

    /// <summary>
    /// The store currencies. The list is shared between reads, treat it as read only.
    /// </summary>
    public virtual List<CurrencyModel> Currencies => GetCurrencies();

    private List<CurrencyModel> GetCurrencies()
    {
        // Retrieve the currency property value once
        Properties.TryGetValue("currency", out string? currencyJson);

        if (string.IsNullOrEmpty(currencyJson))
        {
            // Falls back to the request culture, which differs between requests.
            return CreateDefaultCurrencyList(currencyJson);
        }

        ParsedCurrencies? parsed = _parsedCurrencies;
        if (parsed != null && string.Equals(parsed.Json, currencyJson, StringComparison.Ordinal))
        {
            return parsed.Currencies;
        }

        // Check if the value is JSON array format
        List<CurrencyModel> currencies = currencyJson.Contains("[", StringComparison.InvariantCultureIgnoreCase)
            ? TryDeserializeCurrencyList(currencyJson)
            // Default single currency scenario
            : CreateDefaultCurrencyList(currencyJson);

        _parsedCurrencies = new ParsedCurrencies(currencyJson, currencies);

        return currencies;
    }

    private List<CurrencyModel> TryDeserializeCurrencyList(string json)
    {
        try
        {
            List<CurrencyModel>? deserializedList = JsonConvert.DeserializeObject<List<CurrencyModel>>(json);
            if (deserializedList != null)
            {
                return deserializedList;
            }
        }
        catch (JsonException ex)
        {
            throw new JsonException("Failed to deserialize currency JSON: " + ex.Message);
        }

        return new List<CurrencyModel>();
    }

    private List<CurrencyModel> CreateDefaultCurrencyList(string currency)
    {
        // Use the currency value if available, otherwise default to Culture
        string currencyValue = !string.IsNullOrEmpty(currency) ? currency : Culture.Name;

        return new List<CurrencyModel>
        {
            new CurrencyModel
            {
                CurrencyValue = currencyValue,
                CurrencyFormat = "C"
            }
        };
    }

    /// <summary>
    /// Umbraco input: 28.5 <para></para>
    /// Stored VAT value: 0.285<para></para>
    /// Effective VAT value: 28.5%<para></para>
    /// </summary>
    public virtual decimal Vat
    {
        get
        {
            var value = Properties.GetPropertyValue("vat");

            return VatParser.TryParsePercentageRate(value, out var vat)
                ? vat
                : 0;
        }
    }

    /// <summary>
    /// Used by Ekom extensions
    /// </summary>
    internal protected Store() : base() { }
    /// <summary>
    /// Construct Store
    /// </summary>
    /// <param name="item"></param>
    internal protected Store(UmbracoContent item) : base(item)
    {
        using var scope = Configuration.Resolver.GetRequiredService<IServiceScopeFactory>().CreateScope();
        var nodeService = scope.ServiceProvider.GetRequiredService<INodeService>();
        var storeDomainCache = scope.ServiceProvider.GetRequiredService<IStoreDomainCache>();
        var umbracoService = scope.ServiceProvider.GetRequiredService<Services.IUmbracoService>();

        if (item.Properties.HasPropertyValue("storeRootNode"))
        {
            string storeRootNodeUdi = item.GetValue("storeRootNode");

            Url = nodeService?.GetUrl(storeRootNodeUdi) ?? "";
            StoreRootNode = nodeService?.NodeById(storeRootNodeUdi);

            if (StoreRootNode == null)
            {
                throw new InvalidOperationException("Store root node could not be found for store: " + Alias + " storeRootNodeUdi: " + storeRootNodeUdi);
            }
            if (string.IsNullOrEmpty(Url))
            {
                throw new InvalidOperationException("Store root node URL could not be resolved for store: " + Alias + " storeRootNodeUdi: " + storeRootNodeUdi);
            }
        }

        var configuredCultures = GetConfiguredCultureNames();
        var rootDomains = storeDomainCache.Cache.Values
            .Where(domain => domain.RootContentId == StoreRootNodeId)
            .ToList();
        var defaultLanguageCode = umbracoService.DefaultLanguage();
        var domains = new List<UmbracoDomain>();

        if (configuredCultures.Count == 0)
        {
            // Existing stores without Cultures retain the root node's configured languages.
            domains.AddRange(rootDomains);
            if (domains.Count == 0 && StoreRootNode != null)
            {
                configuredCultures.Add(defaultLanguageCode);
            }
        }

        foreach (var culture in configuredCultures)
        {
            var matchingDomains = rootDomains
                .Where(domain => string.Equals(domain.LanguageIsoCode, culture, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (matchingDomains.Count > 0)
            {
                domains.AddRange(matchingDomains);
            }
            else if (StoreRootNode != null)
            {
                // Supply URL context for a selected culture without a configured hostname.
                var rootPath = nodeService.GetUrl(item.GetValue("storeRootNode"), culture);
                if (string.IsNullOrWhiteSpace(rootPath) || rootPath == "#")
                {
                    rootPath = Url;
                }

                domains.Add(new UmbracoDomain(new Dictionary<string, string>
                {
                    ["DomainName"] = DomainHelper.GetDomainPrefix(rootPath).EnsureStartsAndEndsWithChar('/'),
                    ["LanguageIsoCode"] = culture,
                    ["RootContentId"] = StoreRootNodeId.ToString(CultureInfo.InvariantCulture),
                }));
            }
        }

        Domains = domains
            .OrderBy(domain => !string.Equals(domain.LanguageIsoCode, defaultLanguageCode, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
