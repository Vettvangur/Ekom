using Ekom.Services;
using Ekom.Utilities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Ekom.Models;

/// <inheritdoc />
public class OrderInfo : IOrderInfo
{
    public StoreInfo StoreInfo { get; private set; }

    private OrderData _orderData;
    internal OrderData OrderDataClone() => _orderData.Clone() as OrderData;

    internal void ApplyPersistedStatus(OrderData data)
    {
        if (UniqueId != data.UniqueId)
        {
            throw new InvalidOperationException("Cannot apply a different order's status.");
        }

        Orders.OrderStateRules.Copy(_orderData, data);
    }

    internal void ApplyPersistedSnapshot(OrderInfo source, OrderData data)
    {
        if (UniqueId != source.UniqueId || UniqueId != data.UniqueId)
        {
            throw new InvalidOperationException("Cannot apply a different order's snapshot.");
        }

        var lines = source.orderLines.Select(line => new OrderLine(line, this)).ToList();
        _orderData = (OrderData)data.Clone();
        StoreInfo = source.StoreInfo;
        Culture = source.Culture;
        orderLines = lines;
        Discount = source.Discount;
        Coupon = source.Coupon;
        Giftcards = source.Giftcards.ToList();
        ShippingProvider = source.ShippingProvider;
        ShippingProviderInvalidation = source.ShippingProviderInvalidation;
        PaymentProvider = source.PaymentProvider;
        CustomerInformation = source.CustomerInformation;
        Consent = source.Consent;
        Tracking = source.Tracking;
        CustomData = new Dictionary<string, string>(source.CustomData, StringComparer.OrdinalIgnoreCase);
        ReservationIds = source.ReservationIds.ToList();
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="orderData"></param>
    /// <param name="store"></param>
    public OrderInfo(OrderData orderData, IStore store)
        : this(orderData)
    {
        StoreInfo = new StoreInfo(store);
    }

    public OrderInfo(OrderData orderData)
        : this(orderData, string.IsNullOrEmpty(orderData.OrderInfo) ? null : JObject.Parse(orderData.OrderInfo))
    {
    }

    /// <summary>
    /// For callers that have already parsed <see cref="OrderData.OrderInfo"/>, so it is not parsed again.
    /// The parsed object is only read.
    /// </summary>
    internal OrderInfo(OrderData orderData, JObject? orderInfoJObject)
    {
        _orderData = orderData;

        if (orderInfoJObject != null)
        {
            if (orderInfoJObject[nameof(Culture)] != null)
            {
                Culture = orderInfoJObject[nameof(Culture)].ToString();
            }

            StoreInfo = CreateStoreInfoFromJson(orderInfoJObject);
            orderLines = CreateOrderLinesFromJson(orderInfoJObject);
            ShippingProvider = CreateShippingProviderFromJson(orderInfoJObject);
            ShippingProviderInvalidation = orderInfoJObject[nameof(ShippingProviderInvalidation)]?.ToObject<ShippingProviderInvalidation>();
            PaymentProvider = CreatePaymentProviderFromJson(orderInfoJObject);
            CustomerInformation = CreateCustomerInformationFromJson(orderInfoJObject);
            Consent = CreateConsentFromJson(orderInfoJObject);
            Tracking = CreateTrackingFromJson(orderInfoJObject);
            CustomData = new Dictionary<string, string>(
                orderInfoJObject[nameof(CustomData)]?.ToObject<Dictionary<string, string>>() ?? new(),
                StringComparer.OrdinalIgnoreCase);
            Giftcards = orderInfoJObject[nameof(Giftcards)]?.ToObject<List<Giftcard>>() ?? new List<Giftcard>();
            Discount = CreateOrderedDiscountFromJson(orderInfoJObject[nameof(Discount)]);
            Coupon = orderInfoJObject[nameof(Coupon)]?.ToObject<string>();
            var reservations = orderInfoJObject[nameof(ReservationIds)] as JArray
                ?? orderInfoJObject[nameof(HangfireJobs)] as JArray;
            _hangfireJobs = reservations?.ToObject<List<string>>() ?? new List<string>();
        }
    }

    /// <inheritdoc />
    public OrderedDiscount Discount { get; internal set; }
    /// <inheritdoc />
    public string Coupon { get; internal set; }
    public List<Giftcard> Giftcards { get; set; } = new List<Giftcard>();

    /// <inheritdoc />
    public Guid UniqueId
    {
        get
        {
            return _orderData.UniqueId;
        }
    }
    public int ReferenceId
    {
        get
        {
            return _orderData.ReferenceId;
        }
    }
    public string OrderNumber
    {
        get
        {
            return _orderData.OrderNumber;
        }
    }
    private string _culture;
    public string Culture
    {
        get
        {
            var contextCulture = GetContextCulture();
            if (string.IsNullOrWhiteSpace(_culture) && !string.IsNullOrWhiteSpace(contextCulture))
            {
                _culture = contextCulture;
            }

            if (string.IsNullOrWhiteSpace(_culture))
            {
                _culture = StoreInfo.Culture;
            }

            return _culture;
        }
        set
        {
            _culture = value;
        }
    }

    private static string? GetContextCulture()
    {
        var httpContext = Configuration.Resolver?.GetService<IHttpContextAccessor>()?.HttpContext;
        if (httpContext == null)
        {
            return null;
        }

        return httpContext.Features.Get<IRequestCultureFeature>()?.RequestCulture.Culture.Name
            ?? CultureInfo.CurrentCulture.Name;
    }

    /// <summary>
    /// Force changes to come through order api
    /// </summary>
    internal List<OrderLine> orderLines = new List<OrderLine>();

    /// <inheritdoc />
    public IReadOnlyCollection<IOrderLine> OrderLines
        => orderLines.Cast<IOrderLine>().ToList();

    public OrderedShippingProvider? ShippingProvider { get; set; }
    public ShippingProviderInvalidation? ShippingProviderInvalidation { get; internal set; }
    public OrderedPaymentProvider? PaymentProvider { get; set; }

    /// <inheritdoc />
    public decimal TotalQuantity
    {
        get
        {
            return orderLines.Count > 0
                ? orderLines.Where(x => x.Settings != null ? x.Settings.CountToTotal : true).Sum(x => x.Quantity)
                : 0;
        }
    }

    public CustomerInfo CustomerInformation { get; set; } = new CustomerInfo();
    public OrderConsent? Consent { get; set; }
    public OrderTracking? Tracking { get; set; }

    /// <summary>Order-level metadata with case-insensitive keys.</summary>
    public Dictionary<string, string> CustomData { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

    IReadOnlyDictionary<string, string> IOrderInfo.CustomData => CustomData;

    /// <inheritdoc />
    public ICalculatedPrice OrderLineTotal
    {
        get
        {
            using var calculationScope = OrderPricingCalculationScope.Enter(this);
            decimal amount = OrderLines.Sum(line => line.Amount.Value);

            return new CalculatedPrice(amount, StoreInfo.Currency);
        }
    }

    public ICalculatedPrice OrderLineTotalWithOutVat
    {
        get
        {
            using var calculationScope = OrderPricingCalculationScope.Enter(this);
            decimal amount = OrderLines.Sum(line => line.Amount.WithoutVat.Value);

            return new CalculatedPrice(amount, StoreInfo.Currency);
        }
    }


    private Price LinePriceWithOrderDiscount(
        IOrderLine line,
        IReadOnlyDictionary<Guid, decimal> allocations)
    {
        OrderedDiscount? discount = line.Product.DisableDiscounts ? null : Discount;
        decimal? discountedQuantity = null;
        if (discount != null)
        {
            if (allocations.TryGetValue(line.Key, out var allocatedQuantity) && allocatedQuantity > 0)
            {
                discountedQuantity = allocatedQuantity;
            }
            else
            {
                discount = null;
            }
        }

        return new Price(
            (line.Variant?.Price ?? line.Product.Price).OriginalValue,
            StoreInfo.Currency,
            line.Vat,
            StoreInfo.VatIncludedInPrice,
            discount,
            line.Quantity,
            discountedQuantity: discountedQuantity
        );
    }

    // Exclusive candidates are compared without product discounts. This must never
    // replace the resolved line prices used for public totals and payment.
    internal decimal GetChargedAmountForDiscountComparison()
    {
        if (Discount?.Stackable != false)
        {
            return GetPayableAmount();
        }

        using var calculationScope = OrderPricingCalculationScope.Enter(this);
        var allocations = calculationScope.Allocations;
        decimal amount = 0;
        foreach (var line in orderLines)
        {
            amount += LinePriceWithOrderDiscount(line, allocations).Value;
        }

        if (ShippingProvider != null) amount += ShippingProvider.Price.Value;
        if (PaymentProvider != null) amount += PaymentProvider.Price.Value;

        return Math.Max(0, amount - GetApplicableGiftcardAmount());
    }

    /// <inheritdoc />
    public IPrice SubTotal
    {
        get
        {
            using var calculationScope = OrderPricingCalculationScope.Enter(this);
            var amount = OrderLines.Sum(x => x.Amount.BeforeDiscount.Value);

            return new Price(amount, StoreInfo.Currency, StoreInfo.Vat, StoreInfo.VatIncludedInPrice);
        }
    }

    /// <inheritdoc />
    public ICalculatedPrice Vat
    {
        get
        {
            using var calculationScope = OrderPricingCalculationScope.Enter(this);
            var lines = OrderLines;
            var subTotalWithOutVat = lines.Sum(x => x.Amount.WithoutVat.Value);
            var subTotalWithVat = lines.Sum(x => x.Amount.WithVat.Value);

            var vatAmount = (subTotalWithVat - subTotalWithOutVat);

            if (StoreInfo.ApplyVatOnShipping)
            {
                vatAmount += (ShippingProvider?.Price.Vat.Value ?? 0);
            }

            var vat = new CalculatedPrice(vatAmount, StoreInfo.Currency);

            return vat;
        }
    }

    /// <inheritdoc />
    public ICalculatedPrice ChargedVat
    {
        get
        {
            using var calculationScope = OrderPricingCalculationScope.Enter(this);

            // Every part of the total, so that GrandTotalWithOutVat + ChargedVat is always GrandTotal.
            // Vat, above, leaves out the payment fee, and shipping unless ApplyVatOnShipping is set.
            return new CalculatedPrice(GrandTotal.Value - GrandTotalWithOutVat.Value, StoreInfo.Currency);
        }
    }


    /// <inheritdoc />
    public ICalculatedPrice GrandTotal
    {
        get
        {
            using var calculationScope = OrderPricingCalculationScope.Enter(this);
            var allocations = calculationScope.Allocations;
            decimal amount = 0;
            foreach (var line in orderLines)
            {
                amount += line.CalculateAmount(allocations).Value;
            }

            if (ShippingProvider != null) amount += ShippingProvider.Price.Value;
            if (PaymentProvider != null) amount += PaymentProvider.Price.Value;

            return new CalculatedPrice(amount, StoreInfo.Currency);
        }
    }

    /// <summary>
    /// Discounted order value excluding VAT, including shipping and payment fees,
    /// before gift-card payment.
    /// </summary>
    public ICalculatedPrice GrandTotalWithOutVat
    {
        get
        {
            using var calculationScope = OrderPricingCalculationScope.Enter(this);
            var allocations = calculationScope.Allocations;
            decimal amount = 0;
            foreach (var line in orderLines)
            {
                amount += line.CalculateAmount(allocations).WithoutVat.Value;
            }

            if (ShippingProvider != null) amount += ShippingProvider.Price.WithoutVat.Value;
            if (PaymentProvider != null) amount += PaymentProvider.Price.WithoutVat.Value;

            return new CalculatedPrice(amount, StoreInfo.Currency);
        }
    }

    /// <inheritdoc />
    public ICalculatedPrice DiscountAmount
    {
        get
        {
            using var calculationScope = OrderPricingCalculationScope.Enter(this);
            var discountAmount = OrderLines.Sum(x => x.Amount.BeforeDiscount.Value - x.Amount.AfterDiscount.Value);

            return new CalculatedPrice(
                discountAmount,
                StoreInfo.Currency);
        }
    }

    /// <inheritdoc />
    public ICalculatedPrice DiscountAmountWithVat
    {
        get
        {
            using var calculationScope = OrderPricingCalculationScope.Enter(this);
            var discountAmount = OrderLines.Sum(x => x.Amount.BeforeDiscountWithVat.Value - x.Amount.WithVat.Value);

            return new CalculatedPrice(
                discountAmount,
                StoreInfo.Currency);
        }
    }

    public ICalculatedPrice DiscountAmountWithOutVat
    {
        get
        {
            using var calculationScope = OrderPricingCalculationScope.Enter(this);
            var discountAmount = OrderLines.Sum(x => x.Amount.BeforeDiscountWithOutVat.Value - x.Amount.AfterDiscountWithOutVat.Value);

            return new CalculatedPrice(
                discountAmount,
                StoreInfo.Currency);
        }
    }

    /// <inheritdoc />
    public ICalculatedPrice ProductDiscountAmount
    {
        get
        {
            decimal amount = OrderLines
                .Where(line => !line.Product.DisableDiscounts)
                .Sum(line => line.Product.Price.DiscountAmount.Value);

            return new CalculatedPrice(amount, StoreInfo.Currency);
        }
    }

    private decimal GetApplicableGiftcardAmount()
    {
        return Giftcards
            .Where(IsGiftcardApplicable)
            .Sum(giftcard => giftcard.Amount);
    }

    private static bool IsGiftcardApplicable(Giftcard giftcard)
    {
        return giftcard.Amount > 0
            && (giftcard.Claimed
                || !giftcard.ValidUntil.HasValue
                || giftcard.ValidUntil.Value.ToUniversalTime() > DateTime.UtcNow);
    }

    /// <inheritdoc />
    public ICalculatedPrice ProductDiscountAmountWithVat
    {
        get
        {
            decimal amount = OrderLines
                .Where(line => !line.Product.DisableDiscounts)
                .Sum(line => line.Product.Price.BeforeDiscountWithVat.Value - line.Product.Price.WithVat.Value);

            return new CalculatedPrice(amount, StoreInfo.Currency);
        }
    }

    public ICalculatedPrice ProductDiscountAmountWithOutVat
    {
        get
        {
            decimal amount = OrderLines
                .Where(line => !line.Product.DisableDiscounts)
                .Sum(line => line.Product.Price.BeforeDiscountWithOutVat.Value - line.Product.Price.AfterDiscountWithOutVat.Value);

            return new CalculatedPrice(amount, StoreInfo.Currency);
        }
    }

    /// <inheritdoc />
    public ICalculatedPrice ChargedAmount
    {
        get
        {
            using var calculationScope = OrderPricingCalculationScope.Enter(this);
            return new CalculatedPrice(RoundPayableAmount(GetPayableAmount()), StoreInfo.Currency);
        }
    }

    /// <inheritdoc />
    [Newtonsoft.Json.JsonProperty(NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ICalculatedPrice? ChargedAmountRounding
    {
        get
        {
            if (!TryGetChargedAmountRounding(out _))
            {
                return null;
            }

            using var calculationScope = OrderPricingCalculationScope.Enter(this);
            var payable = GetPayableAmount();
            return new CalculatedPrice(RoundPayableAmount(payable) - payable, StoreInfo.Currency);
        }
    }

    // GrandTotal minus applicable gift cards, never below zero: ChargedAmount before rounding.
    private decimal GetPayableAmount()
        => Math.Max(0, GrandTotal.Value - GetApplicableGiftcardAmount());

    // ISK first, so stores in other currencies never read the setting.
    private bool TryGetChargedAmountRounding(out Rounding rounding)
    {
        rounding = Rounding.None;
        if (!Calculator.IsIsk(StoreInfo.Currency.ISOCurrencySymbol))
        {
            return false;
        }

        // Without Ekom's services (tools, tests) use the default, None, so totals that need no
        // configuration can still be read, as before the setting existed.
        rounding = Configuration.Resolver?.GetService<Configuration>()?.ChargedAmountRounding ?? Rounding.None;
        return rounding != Rounding.None;
    }

    // Returns the identical decimal (same scale) when rounding is off or the amount is already whole.
    private decimal RoundPayableAmount(decimal payable)
        => TryGetChargedAmountRounding(out var rounding) && payable != decimal.Truncate(payable)
            ? Calculator.EkomRounding(payable, rounding)
            : payable;

    /// <inheritdoc />
    public DateTime CreateDate
    {
        get
        {
            return _orderData.CreateDate;
        }
    }
    /// <inheritdoc />
    public DateTime UpdateDate
    {
        get
        {
            return _orderData.UpdateDate;
        }
    }
    /// <inheritdoc />
    public DateTime? PaidDate
    {
        get
        {
            return _orderData.PaidDate;
        }
    }

    /// <inheritdoc />
    public OrderStatus OrderStatus => _orderData.OrderStatus;

    /// <summary>Independent, read-only statuses projected from the legacy record.</summary>
    public Orders.OrderStatusSnapshot Status => _orderData.Status;

    private List<string> _reservationIds = new();
    private IReadOnlyCollection<string>? _reservationIdsView;
    internal List<string> _hangfireJobs
    {
        get => _reservationIds;
        set
        {
            _reservationIds = value ?? new List<string>();
            _reservationIdsView = null;
        }
    }
    public IReadOnlyCollection<string> ReservationIds
    {
        get => _reservationIdsView ??= _reservationIds.AsReadOnly();
        internal set => _hangfireJobs = value.ToList();
    }
    /// <summary>Compatibility alias; both JSON names represent the same collection.</summary>
    public IReadOnlyCollection<string> HangfireJobs
    {
        get => ReservationIds;
        internal set => ReservationIds = value;
    }

    public IEnumerable<IProduct> RelatedProducts(int count = 4)
    {
        List<IProduct> relatedProducts = new List<IProduct>();

        IEnumerable<OrderedProduct> products = orderLines.Select(x => x.Product);

        foreach (OrderedProduct? product in products)
        {
            IEnumerable<IProduct> related = product.RelatedProducts();

            relatedProducts.AddRange(related);
        }

        return relatedProducts.Take(count);
    }


    #region JSON Parsing
    private List<OrderLine> CreateOrderLinesFromJson(JObject orderInfoJObject)
    {
        List<OrderLine> orderLines = new List<OrderLine>();

        JArray? orderLinesArray = (JArray)orderInfoJObject[nameof(OrderLines)];

        foreach (JToken line in orderLinesArray)
        {
            Guid lineId = (Guid)line[nameof(OrderLine.Key)];
            var quantity = (decimal)line[nameof(OrderLine.Quantity)];
            OrderLineSettings? settings = line[nameof(OrderLine.Settings)]?.ToObject<OrderLineSettings>();
            string productJson = line[nameof(OrderLine.Product)].ToString();
            OrderedDiscount? discount = CreateOrderedDiscountFromJson(line[nameof(OrderLine.Discount)]);
            OrderLineInfo? orderLineInfo = line[nameof(OrderLine.OrderLineInfo)]?.ToObject<OrderLineInfo>();
            OrderLine orderLine = new OrderLine(
                lineId,
                quantity,
                productJson,
                this,
                orderLineInfo,
                discount,
                settings);

            orderLines.Add(orderLine);
        }

        return orderLines;
    }

    private static OrderedDiscount? CreateOrderedDiscountFromJson(JToken? discountToken)
    {
        if (discountToken == null || discountToken.Type == JTokenType.Null)
        {
            return null;
        }

        JToken? amountToken = discountToken.Type == JTokenType.Object
            ? discountToken[nameof(OrderedDiscount.Amount)]
            : null;
        if (amountToken?.Type == JTokenType.Object
            && TryGetDecimalAmount(amountToken, out decimal amount))
        {
            JObject discountObject = (JObject)discountToken.DeepClone();
            discountObject[nameof(OrderedDiscount.Amount)] = amount;

            discountToken = discountObject;
        }

        try
        {
            return discountToken.ToObject<OrderedDiscount>();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryGetDecimalAmount(JToken amountToken, out decimal amount)
    {
        foreach (string propertyName in new[] { "Value", "Amount", "value", "amount" })
        {
            if (TryReadDecimal(amountToken[propertyName], out amount))
            {
                return true;
            }
        }

        amount = 0;
        return false;
    }

    private static bool TryReadDecimal(JToken? token, out decimal amount)
    {
        if (token?.Type == JTokenType.Integer || token?.Type == JTokenType.Float)
        {
            amount = token.Value<decimal>();
            return true;
        }

        if (token?.Type == JTokenType.String
            && decimal.TryParse(token.Value<string>(), NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
        {
            return true;
        }

        amount = 0;
        return false;
    }

    private OrderedShippingProvider? CreateShippingProviderFromJson(JObject orderInfoJObject)
    {
        var shippingProviderObject = ReadOrderJsonObject(orderInfoJObject[nameof(ShippingProvider)], isProvider: true);
        return shippingProviderObject == null ? null : new OrderedShippingProvider(shippingProviderObject, StoreInfo);
    }

    private OrderedPaymentProvider? CreatePaymentProviderFromJson(JObject orderInfoJObject)
    {
        var paymentProviderObject = ReadOrderJsonObject(orderInfoJObject[nameof(PaymentProvider)], isProvider: true);
        return paymentProviderObject == null ? null : new OrderedPaymentProvider(paymentProviderObject, StoreInfo);
    }

    private StoreInfo? CreateStoreInfoFromJson(JObject orderInfoJObject)
    {
        var storeInfoObject = ReadOrderJsonObject(orderInfoJObject[nameof(StoreInfo)]);
        return storeInfoObject == null ? null : new StoreInfo(storeInfoObject);
    }

    private static JObject? ReadOrderJsonObject(JToken? token, bool isProvider = false)
    {
        if (token is JObject jsonObject
            && (!isProvider || jsonObject[nameof(OrderedPaymentProvider.Prices)] is JArray)
            && JsonConvert.DefaultSettings == null
            && EkomJsonDotNet.Serializer.Converters.Count == 0
            && EkomJsonDotNet.Serializer.ContractResolver.GetType() == typeof(DefaultContractResolver)
            && EkomJsonDotNet.Serializer.TraceWriter == null)
        {
            // Keep an isolated, detached fragment (including root-relative reader paths),
            // without allocating its JSON text and parsing the same object again.
            return (JObject)jsonObject.DeepClone();
        }

        // Legacy singular prices use the public Ekom serializer, whose cached
        // contracts can also have custom converters. Keep their text boundary,
        // along with JSON-in-string values and configured serializer fallbacks.
        string? json = token?.ToString();
        return string.IsNullOrEmpty(json) ? null : JObject.Parse(json);
    }

    private CustomerInfo? CreateCustomerInformationFromJson(JObject orderInfoJObject)
    {
        if (orderInfoJObject[nameof(CustomerInformation)] != null)
        {
            string customerInfoJson = orderInfoJObject[nameof(CustomerInformation)].ToString();

            if (!string.IsNullOrEmpty(customerInfoJson))
            {
                CustomerInfo? customerInfo = JsonConvert.DeserializeObject<CustomerInfo>(customerInfoJson);

                return customerInfo;
            }
        }

        return null;
    }

    private OrderTracking? CreateTrackingFromJson(JObject orderInfoJObject)
    {
        if (orderInfoJObject[nameof(Tracking)] == null)
        {
            return null;
        }

        string trackingJson = orderInfoJObject[nameof(Tracking)]!.ToString();
        if (string.IsNullOrEmpty(trackingJson))
        {
            return null;
        }

        return JsonConvert.DeserializeObject<OrderTracking>(trackingJson);
    }

    private OrderConsent? CreateConsentFromJson(JObject orderInfoJObject)
    {
        if (orderInfoJObject[nameof(Consent)] == null)
        {
            return null;
        }

        string consentJson = orderInfoJObject[nameof(Consent)]!.ToString();
        if (string.IsNullOrEmpty(consentJson))
        {
            return null;
        }

        return JsonConvert.DeserializeObject<OrderConsent>(consentJson);
    }

    public void UpdateOrderlines(List<OrderLine> orderlines)
    {
        this.orderLines = orderlines;
    }

    //private OrderLineInfo CreateOrderLineInformationFromJson(JObject orderInfoJObject)
    //{
    //    if (orderInfoJObject["OrderLineInfo"] != null)
    //    {
    //        var orderLineInfoJson = orderInfoJObject["OrderLineInfo"].ToString();

    //        if (!string.IsNullOrEmpty(orderLineInfoJson))
    //        {
    //            var orderLineInfo = JsonConvert.DeserializeObject<OrderLineInfo>(orderLineInfoJson);

    //            return orderLineInfo;
    //        }
    //    }

    //    return null;
    //}

    #endregion
}
