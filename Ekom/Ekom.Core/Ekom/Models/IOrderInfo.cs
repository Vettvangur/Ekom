using Ekom.Utilities;

namespace Ekom.Models;

/// <summary>
/// Order/Cart
/// </summary>
public interface IOrderInfo
{
    /// <summary>
    /// Force changes to come through order api, 
    /// api can then make checks to ensure that a discount is only ever applied to either cart or items, never both.
    /// </summary>
    OrderedDiscount Discount { get; }
    /// <summary>
    /// 
    /// </summary>
    string Coupon { get; }

    List<Giftcard> Giftcards { get; set; }

    /// <summary>
    /// Gets the uniqueId.
    /// </summary>
    /// <value>
    /// The uniqueId.
    /// </value>
    Guid UniqueId { get; }

    /// <summary>
    /// Gets the Culture.
    /// </summary>
    /// <value>
    /// The culture
    /// </value>
    string Culture { get; set; }

    /// <summary>
    /// Gets the quantity.
    /// </summary>
    /// <value>
    /// The quantity.
    /// </value>
    decimal TotalQuantity { get; }

    /// <summary>
    /// Gets the store info.
    /// </summary>
    /// <value>
    /// The store info.
    /// </value>
    StoreInfo StoreInfo { get; }

    /// <summary>
    /// 
    /// </summary>
    IReadOnlyCollection<IOrderLine> OrderLines { get; }

    /// <summary>
    /// The total order value after discounts, including VAT, shipping and payment
    /// fees, before gift-card payment. Use ChargedAmount for the remaining amount payable.
    /// </summary>
    ICalculatedPrice GrandTotal { get; }
    /// <summary>
    /// The remaining amount payable after discounts and applicable gift-card amounts,
    /// including VAT, shipping and payment fees, never below zero.
    /// Rounded with <c>Ekom:ChargedAmountRounding</c> in ISK stores; see <see cref="ChargedAmountRounding"/>.
    /// </summary>
    ICalculatedPrice ChargedAmount { get; }
    /// <summary>
    /// How much ChargedAmount was rounded by Ekom:ChargedAmountRounding (rounded minus unrounded).
    /// Null when the setting is None or the store currency is not ISK; 0 when the amount was already whole.
    /// Not VAT: ChargedVat and Vat do not include it.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    ICalculatedPrice? ChargedAmountRounding => null;
    /// <summary>
    /// The subtotal of all order lines **excluding VAT and before any discounts**.
    /// </summary>
    IPrice SubTotal { get; }
    /// <summary>
    /// OrderLines with OrderDiscount excluded
    /// </summary>
    ICalculatedPrice OrderLineTotal { get; }
    /// <summary>
    /// OrderLines with OrderDiscount excluded and exludes vat
    /// </summary>
    ICalculatedPrice OrderLineTotalWithOutVat { get; }
    /// <summary>
    /// Total amount of value added tax in order lines.
    /// This counts up all vat whether it's included in item prices or not.
    /// </summary>
    ICalculatedPrice Vat { get; }
    /// <summary>
    /// Total amount of value added tax in the order: order lines, shipping and the payment fee.
    /// It is the difference between <see cref="GrandTotal"/> and the same total without VAT.
    /// </summary>
    ICalculatedPrice ChargedVat { get; }
    /// <summary>
    /// Total monetary value of discount in order, as the store shows prices: with VAT when the store's
    /// prices include VAT, without VAT when they do not. For a fixed meaning use
    /// <see cref="DiscountAmountWithVat"/> or <see cref="DiscountAmountWithOutVat"/>.
    /// </summary>
    ICalculatedPrice DiscountAmount { get; }
    /// <summary>
    /// Total monetary value of discount with vat in order.
    /// <c>SubTotal.WithVat</c> minus this is <see cref="OrderLineTotal"/>.
    /// </summary>
    ICalculatedPrice DiscountAmountWithVat { get; }
    /// <summary>
    /// Total monetary value of discount without vat in order
    /// </summary>
    ICalculatedPrice DiscountAmountWithOutVat { get; }
    /// <summary>
    /// Total monetary value of product discount in order, as the store shows prices: with VAT when the
    /// store's prices include VAT, without VAT when they do not.
    /// </summary>
    ICalculatedPrice ProductDiscountAmount { get; }
    /// <summary>
    /// Total monetary value of product discount with vat in order
    /// </summary>
    ICalculatedPrice ProductDiscountAmountWithVat { get; }
    /// <summary>
    /// Total monetary value of product discount without vat in order
    /// </summary>
    ICalculatedPrice ProductDiscountAmountWithOutVat { get; }

    /// <summary>
    /// Compatibility alias for stock reservation IDs linked to this order.
    /// </summary>
    IReadOnlyCollection<string> HangfireJobs { get; }
    /// <summary>Stock reservation IDs. Defaults to the legacy property for existing implementations.</summary>
    IReadOnlyCollection<string> ReservationIds => HangfireJobs;
    string OrderNumber { get; }

    /// <summary>
    /// 
    /// </summary>
    OrderStatus OrderStatus { get; }

    int ReferenceId { get; }

    CustomerInfo CustomerInformation { get; set; }

    /// <summary>
    /// 
    /// </summary>
    OrderedPaymentProvider? PaymentProvider { get; set; }

    /// <summary>
    /// 
    /// </summary>
    OrderedShippingProvider? ShippingProvider { get; set; }
    ShippingProviderInvalidation? ShippingProviderInvalidation => null;

    /// <summary>
    /// 
    /// </summary>
    DateTime CreateDate { get; }

    /// <summary>
    /// Date order was paid
    /// </summary>
    DateTime? PaidDate { get; }

    /// <summary>
    /// 
    /// </summary>
    DateTime UpdateDate { get; }

    OrderConsent? Consent { get; set; }

    OrderTracking? Tracking { get; set; }

    /// <summary>Order-level metadata. Existing implementations default to an empty collection.</summary>
    IReadOnlyDictionary<string, string> CustomData => System.Collections.ObjectModel.ReadOnlyDictionary<string, string>.Empty;

    /// <summary>
    /// 
    /// </summary>
    IEnumerable<IProduct> RelatedProducts(int count = 4);
}
