using Ekom.API;
using Ekom.Cache;
using Ekom.Events;
using Ekom.Interfaces;
using Ekom.Models;
using Ekom.Models.Umbraco;
using Ekom.Services;
using Ekom.Tests.Objects;
using Ekom.Utilities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using Xunit;

namespace Ekom.Tests.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class NativeDiscountPriceCollection
{
    public const string Name = "Native discount price";
}

[Collection(NativeDiscountPriceCollection.Name)]
public class NativeDiscountPriceTests
{
    [Fact]
    public void GetPriceValues_LegacyShortAndPartialCallsRemainSupported()
    {
        using var fixture = new Fixture();
        const string raw = "[{\"Currency\":\"en-US\",\"Price\":100}]";
        var currencies = fixture.Store.Currencies;
        var currency = fixture.Store.Currency;

        List<IPrice>[] results =
        [
            StringExtension.GetPriceValues(raw, currencies, 0, true),
            raw.GetPriceValues(currencies, 0, true, currency),
            raw.GetPriceValues(currencies, 0, true, currency, "Web"),
            raw.GetPriceValues(currencies, 0, true, currency, "Web", "-1,100,200"),
            raw.GetPriceValues(currencies, 0, true, currency, "Web", "-1,100,200", []),
            raw.GetPriceValues(currencies, 0, true, storeAlias: "Web", path: "-1,100,200"),
        ];

        foreach (var prices in results)
        {
            var price = Assert.Single(prices);
            Assert.Same(currency, price.Currency);
            Assert.Equal(100m, price.AfterDiscount.Value);
            Assert.False(price.HasDiscount);
        }
    }

    [Theory]
    [InlineData("80")]
    [InlineData("[{\"Currency\":\"en-US\",\"Price\":80},{\"Currency\":\"en-GB\",\"Price\":70}]")]
    public async Task ProductDiscount_ExplicitCurrencyUsesConfiguredDefaultForScalarBase(string target)
    {
        using var fixture = new Fixture(useSecondCurrency: true);
        var product = fixture.Product("100", target);
        var usd = fixture.Store.Currencies[0];
        var gbp = fixture.Store.Currency;

        var sync = product.ProductDiscount(null, usd);
        var asyncDiscount = await product.ProductDiscountAsync(null, CancellationToken.None, usd);

        Assert.NotNull(sync);
        Assert.Equal(20m, sync.Amount);
        Assert.Equal(sync.Amount, asyncDiscount?.Amount);
        Assert.Null(product.ProductDiscount(null, gbp));
        Assert.Null(await product.ProductDiscountAsync(null, CancellationToken.None, gbp));
    }

    [Fact]
    public async Task Variant_ExplicitCurrencyUsesConfiguredDefaultForScalarBaseAndParentFallback()
    {
        using var fixture = new Fixture(useSecondCurrency: true);
        var product = fixture.Product("[{\"Currency\":\"en-US\",\"Price\":100},{\"Currency\":\"en-GB\",\"Price\":200}]",
            "[{\"Currency\":\"en-US\",\"Price\":80},{\"Currency\":\"en-GB\",\"Price\":150}]");
        var variant = new TestVariant(Content("120",
            "[{\"Currency\":\"en-US\",\"Price\":90},{\"Currency\":\"en-GB\",\"Price\":50}]",
            "-1,100,200,300,400"), fixture.Store, product);
        var usd = fixture.Store.Currencies[0];
        var gbp = fixture.Store.Currency;

        Assert.Equal(30m, variant.ProductDiscount("120", usd)?.Amount);
        Assert.Equal(30m, (await variant.ProductDiscountAsync("120", CancellationToken.None, usd))?.Amount);
        Assert.Equal(50m, variant.ProductDiscount("200", gbp)?.Amount);
        Assert.Equal(50m, (await variant.ProductDiscountAsync("200", CancellationToken.None, gbp))?.Amount);
    }

    [Fact]
    public void ScalarBuilders_PreserveExplicitFallbackCurrency()
    {
        using var fixture = new Fixture(useSecondCurrency: true);
        var currency = fixture.Store.Currency;
        var built = PriceBuilder.BuildPricesSync("100", fixture.Store.Currencies, 0, true,
            currency, "Web", "-1,100,200", []);
        var extended = "100".GetPriceValues(fixture.Store.Currencies, 0, true, currency);

        foreach (var prices in new[] { built, extended })
        {
            var price = Assert.Single(prices);
            Assert.Same(currency, price.Currency);
            Assert.Equal(100m, price.AfterDiscount.Value);
        }
    }

    [Theory]
    [InlineData("80", "Web", "en-US", 80)]
    [InlineData("80,5", "Web", "en-US", 80.5)]
    [InlineData("80", "Web", "en-GB", 100)]
    [InlineData("[{\"Currency\":\"en-GB\",\"Price\":70},{\"currency\":\"EN-us\",\"price\":\"80\"}]", "Web", "en-US", 80)]
    [InlineData("[{\"Currency\":\"en-GB\",\"Price\":70}]", "Web", "en-US", 100)]
    [InlineData("{\"values\":{\"web\":[{\"Currency\":\"en-US\",\"Price\":80}],\"Other\":[{\"Currency\":\"en-US\",\"Price\":60}]}}", "Web", "en-US", 80)]
    [InlineData("{\"Web\":80,\"Other\":60}", "Other", "en-US", 60)]
    [InlineData("{\"Other\":60}", "Web", "en-US", 100)]
    [InlineData("", "Web", "en-US", 100)]
    [InlineData("not a price", "Web", "en-US", 100)]
    [InlineData("[{", "Web", "en-US", 100)]
    [InlineData("[{\"Currency\":\"en-US\",\"Price\":{}}]", "Web", "en-US", 100)]
    [InlineData("0", "Web", "en-US", 100)]
    [InlineData("-10", "Web", "en-US", 100)]
    [InlineData("100", "Web", "en-US", 100)]
    [InlineData("120", "Web", "en-US", 100)]
    public void BuildPrices_AppliesOnlyValidTargetForMatchingStoreAndCurrency(
        string target, string storeAlias, string currency, decimal expected)
    {
        using var fixture = new Fixture();
        string raw = $"[{{\"Currency\":\"{currency}\",\"Price\":100}}]";

        var prices = PriceBuilder.BuildPricesSync(raw, fixture.Store.Currencies, 0, true,
            fixture.Store.Currency, storeAlias, "-1,100,200", [], target);
        var price = Assert.Single(prices, x => x.Currency.CurrencyValue == currency);

        Assert.Equal(100m, price.OriginalValue);
        Assert.Equal(expected, price.AfterDiscount.Value);
        Assert.Equal(expected < 100, price.HasDiscount);
        if (expected < 100)
        {
            Assert.Equal(DiscountType.Fixed, price.Discount.Type);
            Assert.Equal(100 - expected, price.Discount.Amount);
        }
        else
        {
            Assert.Null(price.Discount);
        }
    }

    [Theory]
    [InlineData(DiscountType.Fixed, 10, false, 80)]
    [InlineData(DiscountType.Fixed, 30, false, 70)]
    [InlineData(DiscountType.Percentage, 0.1, false, 80)]
    [InlineData(DiscountType.Percentage, 0.3, false, 70)]
    [InlineData(DiscountType.Percentage, 0.1, true, 90)]
    public async Task ProductDiscount_EventSeesAndCanRemoveNativeCandidateBeforeBestSelection(
        DiscountType customerType, decimal customerAmount, bool removeNative, decimal expected)
    {
        using var fixture = new Fixture();
        var product = fixture.Product("100", "80");
        var customer = new Mock<IProductDiscount>();
        customer.SetupGet(x => x.Key).Returns(Guid.NewGuid());
        customer.SetupGet(x => x.Type).Returns(customerType);
        customer.SetupGet(x => x.Amount).Returns(customerAmount);
        customer.SetupGet(x => x.Constraints).Returns((IConstraints)null!);
        int calls = 0;
        Guid nativeKey = Guid.Empty;
        fixture.Events.AfterApplicableDiscountsAsync += (_, args) =>
        {
            calls++;
            Assert.Equal(product.Path, args.Path);
            Assert.Equal("Web", args.StoreAlias);
            Assert.Equal(100m, args.Price);
            var native = Assert.Single(args.ApplicableDiscounts);
            Assert.Equal(DiscountType.Fixed, native.Type);
            Assert.Equal(20m, native.Amount);
            nativeKey = native.Key;
            if (removeNative) args.ApplicableDiscounts.Remove(native);
            args.ApplicableDiscounts.Add(customer.Object);
            return Task.CompletedTask;
        };

        var price = Assert.Single(product.Prices);
        var asyncDiscount = await product.ProductDiscountAsync(null, CancellationToken.None, fixture.Store.Currency);

        Assert.Equal(2, calls);
        Assert.Equal(expected, price.AfterDiscount.Value);
        Assert.NotNull(asyncDiscount);
        var expectedKey = expected == 80 ? nativeKey : customer.Object.Key;
        Assert.Equal(expectedKey, price.Discount.Key);
        Assert.Equal(expectedKey, asyncDiscount.Key);
    }

    [Theory]
    [InlineData(true, 120, 96, 80, 16, 96)]
    [InlineData(false, 100, 80, 80, 16, 96)]
    public void Product_PreservesOriginalPriceAndAppliesTargetInStoreVatBasis(
        bool vatIncluded, decimal original, decimal target, decimal net, decimal vat, decimal gross)
    {
        using var fixture = new Fixture(vatIncluded, 0.2m);
        var product = fixture.Product(original.ToString(System.Globalization.CultureInfo.InvariantCulture),
            target.ToString(System.Globalization.CultureInfo.InvariantCulture));

        var price = Assert.Single(product.Prices);

        Assert.Equal(original, product.OriginalPrice.OriginalValue);
        Assert.False(product.OriginalPrice.HasDiscount);
        Assert.Equal(original, price.OriginalValue);
        Assert.Equal(original, price.BeforeDiscount.Value);
        Assert.Equal(target, price.AfterDiscount.Value);
        Assert.Equal(net, price.WithoutVat.Value);
        Assert.Equal(vat, price.Vat.Value);
        Assert.Equal(gross, price.WithVat.Value);
    }

    [Theory]
    [InlineData("", "50", 100, 80)]
    [InlineData("0", "50", 100, 80)]
    [InlineData("120", "90", 120, 90)]
    [InlineData("120", "", 120, 120)]
    public async Task Variant_InheritsParentTargetOnlyWhenBasePriceIsInherited(
        string ownPrice, string ownTarget, decimal original, decimal expected)
    {
        using var fixture = new Fixture();
        var product = fixture.Product("100", "80");
        var variant = new TestVariant(Content(ownPrice, ownTarget, "-1,100,200,300,400"), fixture.Store, product);

        var price = Assert.Single(variant.Prices);
        var discount = await variant.ProductDiscountAsync(original.ToString(System.Globalization.CultureInfo.InvariantCulture),
            CancellationToken.None, fixture.Store.Currency);

        Assert.Equal(original, price.OriginalValue);
        Assert.Equal(expected, price.AfterDiscount.Value);
        Assert.Equal(expected < original, price.HasDiscount);
        Assert.Equal(price.Discount?.Amount, discount?.Amount);
    }

    [Fact]
    public void Variant_InheritsMissingCurrencyWithoutOverwritingOwnCurrencyTarget()
    {
        using var fixture = new Fixture();
        var product = fixture.Product("[{\"Currency\":\"en-US\",\"Price\":100},{\"Currency\":\"en-GB\",\"Price\":200}]",
            "[{\"Currency\":\"en-US\",\"Price\":80},{\"Currency\":\"en-GB\",\"Price\":150}]");
        var variant = new TestVariant(Content("[{\"Currency\":\"en-US\",\"Price\":120}]",
            "[{\"Currency\":\"en-US\",\"Price\":90},{\"Currency\":\"en-GB\",\"Price\":50}]",
            "-1,100,200,300,400"), fixture.Store, product);

        var prices = variant.Prices;

        Assert.Equal(90m, Assert.Single(prices, x => x.Currency.CurrencyValue == "en-US").AfterDiscount.Value);
        var inherited = Assert.Single(prices, x => x.Currency.CurrencyValue == "en-GB");
        Assert.Equal(200m, inherited.OriginalValue);
        Assert.Equal(150m, inherited.AfterDiscount.Value);
    }

    [Fact]
    public async Task DisableDiscounts_SuppressesProductAndVariantDiscounts()
    {
        using var fixture = new Fixture();
        var product = fixture.Product("100", "80", disableDiscounts: true);
        var variant = new TestVariant(
            Content("120", "90", "-1,100,200,300,400"),
            fixture.Store,
            product);

        Assert.True(product.DisableDiscounts);
        Assert.False(Assert.Single(product.Prices).HasDiscount);
        Assert.Null(product.ProductDiscount());
        Assert.Null(await product.ProductDiscountAsync());
        Assert.False(Assert.Single(variant.Prices).HasDiscount);
        Assert.Null(variant.ProductDiscount("120"));
        Assert.Null(await variant.ProductDiscountAsync("120"));
    }

    [Fact]
    public void Prices_CacheTracksOwnAndInheritedTargetChanges()
    {
        using var fixture = new Fixture();
        var product = fixture.Product("100", "80");
        var inherited = new TestVariant(Content("0", "50", "-1,100,200,300,400"), fixture.Store, product);
        var owned = new TestVariant(Content("120", "90", "-1,100,200,300,401"), fixture.Store, product);
        var productPrices = product.Prices;
        var inheritedPrices = inherited.Prices;
        var ownedPrices = owned.Prices;
        Assert.Same(productPrices, product.Prices);
        Assert.Same(inheritedPrices, inherited.Prices);
        Assert.Same(ownedPrices, owned.Prices);
        Assert.Equal(80m, Assert.Single(inheritedPrices).AfterDiscount.Value);

        product.SetTarget("70");
        owned.SetTarget("85");

        Assert.NotSame(productPrices, product.Prices);
        Assert.NotSame(inheritedPrices, inherited.Prices);
        Assert.NotSame(ownedPrices, owned.Prices);
        Assert.Equal(70m, Assert.Single(product.Prices).AfterDiscount.Value);
        Assert.Equal(70m, Assert.Single(inherited.Prices).AfterDiscount.Value);
        Assert.Equal(85m, Assert.Single(owned.Prices).AfterDiscount.Value);
        Assert.Equal(80m, Assert.Single(productPrices).AfterDiscount.Value);
    }

    [Theory]
    [InlineData(DiscountType.Percentage, 0.2, 96, 360)]
    [InlineData(DiscountType.Fixed, 24, 456, 0)]
    [InlineData(DiscountType.Percentage, 0.2, 500, 0)]
    public void GrandTotal_QuantityDiscountRemainsBeforeGiftcardPayment(
        DiscountType discountType, decimal discountAmount, decimal giftcardAmount, decimal expectedCharged)
    {
        using var fixture = new Fixture(vatIncluded: true, vat: 0.2m);
        Mock.Get(fixture.Store).SetupGet(x => x.Culture).Returns(new CultureInfoDto { Name = "en-US" });
        var order = new OrderInfo(new OrderData(), fixture.Store)
        {
            Discount = new OrderedDiscount(
                Guid.NewGuid(),
                "Quantity discount",
                false,
                discountAmount,
                discountType,
                ["200"],
                [],
                new Constraints(),
                false,
                false,
                OrderDiscountQuantityMode.Repeating,
                ["200"],
                3,
                1),
        };
        var cheapLine = new OrderLine(fixture.Product("120", ""), 2m, Guid.NewGuid(), order, []);
        var expensiveLine = new OrderLine(fixture.Product("240", ""), 1m, Guid.NewGuid(), order, []);
        order.UpdateOrderlines([cheapLine, expensiveLine]);

        var allocations = OrderDiscountQuantityAllocator.Allocate(order, order.Discount);

        Assert.Equal(1m, allocations[cheapLine.Key]);
        Assert.False(allocations.ContainsKey(expensiveLine.Key));
        Assert.Equal(216m, cheapLine.Amount.Value);
        Assert.Equal(240m, expensiveLine.Amount.Value);
        Assert.Equal(456m, order.GrandTotal.Value);
        Assert.Equal(380m, order.GrandTotalWithOutVat.Value);

        order.Giftcards = [new Giftcard { Amount = giftcardAmount, Code = "quantity-discount-giftcard" }];

        Assert.Equal(expectedCharged, order.ChargedAmount.Value);
        Assert.Equal(456m, order.GrandTotal.Value);
        Assert.Equal(380m, order.GrandTotalWithOutVat.Value);
    }

    [Theory]
    [InlineData(false, false, 0.2, 7497.5)]
    [InlineData(true, false, 0.2, 7497.5)]
    [InlineData(false, false, 0.6, 5998)]
    [InlineData(true, false, 0.6, 5998)]
    [InlineData(false, false, 0.5, 7497.5)]
    [InlineData(false, true, 0.2, 5998)]
    [InlineData(true, true, 0.2, 5998)]
    public void GrandTotal_UsesSelectedCustomerPriceDiscountBeforeAndAfterReload(
        bool variant, bool stackable, decimal orderPercentage, decimal expected)
    {
        using var fixture = new Fixture();
        Mock.Get(fixture.Store).SetupGet(x => x.Culture).Returns(new CultureInfoDto { Name = "en-US" });
        var order = new OrderInfo(new OrderData { OrderStatus = OrderStatus.Incomplete }, fixture.Store)
        {
            Discount = PercentageDiscount(orderPercentage, stackable),
        };
        var product = fixture.Product("14995", "");
        var staffDiscount = PercentageDiscount(0.5m);
        var staffPrice = new Price(14995m, fixture.Store.Currency, 0, true, staffDiscount);
        var dynamicRequest = new OrderDynamicRequest
        {
            Prices = variant ? null : [staffPrice],
            VariantPrices = variant ? [staffPrice] : null,
        };
        var variantGroup = new Mock<IVariantGroup>();
        variantGroup.SetupGet(x => x.Properties).Returns(new Dictionary<string, string>());
        var selectedVariant = new Mock<IVariant>();
        selectedVariant.SetupGet(x => x.Properties).Returns(new Dictionary<string, string>
        {
            ["id"] = "400",
            ["__Key"] = Guid.NewGuid().ToString(),
            ["__Path"] = "-1,100,200,300,400",
        });
        selectedVariant.SetupGet(x => x.Prices).Returns([new Price(14995m, fixture.Store.Currency, 0, true)]);
        selectedVariant.SetupGet(x => x.VariantGroup).Returns(variantGroup.Object);
        var line = new OrderLine(product, 1, Guid.NewGuid(), order, [], variant ? selectedVariant.Object : null, dynamicRequest);
        order.UpdateOrderlines([line]);

        // Read payable totals first: they must not depend on a cart having read Amount earlier.
        Assert.Equal(expected, order.ChargedAmount.Value);
        Assert.Equal(expected, order.GrandTotal.Value);
        Assert.Equal(expected, order.GrandTotalWithOutVat.Value);
        Assert.Equal(expected, line.Amount.Value);
        Assert.Equal(expected, order.OrderLineTotal.Value);
        Assert.Equal(
            stackable ? expected : 14995m * (1 - orderPercentage),
            order.GetChargedAmountForDiscountComparison());
        Assert.Equal(expected, order.ChargedAmount.Value);

        var reloaded = new OrderInfo(new OrderData
        {
            OrderInfo = JsonConvert.SerializeObject(order, EkomJsonDotNet.Settings),
        });

        Assert.Equal(expected, reloaded.ChargedAmount.Value);
        Assert.Equal(expected, reloaded.GrandTotal.Value);
        Assert.Equal(expected, reloaded.GrandTotalWithOutVat.Value);
        Assert.Equal(expected, Assert.Single(reloaded.OrderLines).Amount.Value);
    }

    [Fact]
    public void ChargedAmount_PreservesStaffDiscountWithWholeKronaRounding()
    {
        using var fixture = new Fixture();
        var currency = new CurrencyModel { CurrencyValue = "is-IS", CurrencyFormat = "C0" };
        Mock.Get(fixture.Store).SetupGet(x => x.Currency).Returns(currency);
        Mock.Get(fixture.Store).SetupGet(x => x.Currencies).Returns([currency]);
        Mock.Get(fixture.Store).SetupGet(x => x.Culture).Returns(new CultureInfoDto { Name = "is-IS" });
        var order = new OrderInfo(new OrderData(), fixture.Store)
        {
            Discount = PercentageDiscount(0.2m),
        };
        var line = new OrderLine(fixture.Product("14995", ""), 1, Guid.NewGuid(), order, [],
            orderDynamic: new OrderDynamicRequest
            {
                Prices = [new Price(14995m, currency, 0, true, PercentageDiscount(0.5m))],
            });
        order.UpdateOrderlines([line]);

        Assert.Equal(7498m, order.ChargedAmount.Value);
        Assert.Equal(7498m, line.Amount.Value);
        Assert.Equal(7498m, order.GrandTotalWithOutVat.Value);
    }

    [Theory]
    [InlineData(true, 120)]
    [InlineData(false, 100)]
    public void GrandTotal_PreservesBetterProductDiscountWithVatFeesAndGiftcards(
        bool vatIncluded, decimal original)
    {
        using var fixture = new Fixture(vatIncluded, 0.2m);
        Mock.Get(fixture.Store).SetupGet(x => x.Culture).Returns(new CultureInfoDto { Name = "en-US" });
        var order = new OrderInfo(new OrderData(), fixture.Store)
        {
            Discount = PercentageDiscount(0.2m),
        };
        var product = fixture.Product(original.ToString(System.Globalization.CultureInfo.InvariantCulture), "");
        var line = new OrderLine(product, 2, Guid.NewGuid(), order, [], orderDynamic: new OrderDynamicRequest
        {
            Prices = [new Price(original, fixture.Store.Currency, 0.2m, vatIncluded, PercentageDiscount(0.5m))],
        });
        order.UpdateOrderlines([line]);
        var fee = new JObject
        {
            ["Id"] = 1,
            ["Key"] = Guid.NewGuid(),
            ["Title"] = "Fee",
            ["Price"] = JToken.FromObject(
                new Price(vatIncluded ? 12m : 10m, fixture.Store.Currency, 0.2m, vatIncluded)),
        };
        order.ShippingProvider = new OrderedShippingProvider(fee, order.StoreInfo);
        order.PaymentProvider = new OrderedPaymentProvider(fee, order.StoreInfo);
        order.Giftcards = [new Giftcard { Amount = 25m, Code = "staff-giftcard" }];

        Assert.Equal(144m, order.GrandTotal.Value);
        Assert.Equal(120m, order.GrandTotalWithOutVat.Value);
        Assert.Equal(119m, order.ChargedAmount.Value);
        Assert.Equal(120m, order.OrderLineTotal.Value);
        Assert.Equal(100m, order.OrderLineTotalWithOutVat.Value);
        Assert.Equal(20m, order.Vat.Value);

        // The VAT of the whole total, with the shipping and payment fees.
        Assert.Equal(24m, order.ChargedVat.Value);
        Assert.Equal(order.GrandTotal.Value, order.GrandTotalWithOutVat.Value + order.ChargedVat.Value);

        // Each set of totals adds up, whether or not the store's prices include VAT.
        Assert.Equal(120m, order.DiscountAmountWithVat.Value);
        Assert.Equal(100m, order.DiscountAmountWithOutVat.Value);
        Assert.Equal(order.OrderLineTotal.Value, order.SubTotal.WithVat.Value - order.DiscountAmountWithVat.Value);
        Assert.Equal(order.OrderLineTotalWithOutVat.Value, order.SubTotal.WithoutVat.Value - order.DiscountAmountWithOutVat.Value);
        // DiscountAmount is unchanged: it follows the store's VAT setting.
        Assert.Equal(vatIncluded ? 120m : 100m, order.DiscountAmount.Value);
    }

    [Theory]
    [InlineData(OrderDiscountQuantityMode.None, 530)]
    [InlineData(OrderDiscountQuantityMode.Repeating, 610)]
    public void GrandTotal_CombinesStaffAndOrderDiscountsWithoutStackingOnTheSameLine(
        OrderDiscountQuantityMode mode, decimal expected)
    {
        using var fixture = new Fixture();
        Mock.Get(fixture.Store).SetupGet(x => x.Culture).Returns(new CultureInfoDto { Name = "en-US" });
        var order = new OrderInfo(new OrderData(), fixture.Store)
        {
            Discount = new OrderedDiscount(Guid.NewGuid(), "Order discount", false, 0.2m,
                DiscountType.Percentage, ["200"], [], new Constraints(), false, true,
                mode, ["200"], 3, 1),
        };
        var staffLine = new OrderLine(fixture.Product("100", "50"), 1, Guid.NewGuid(), order, []);
        var ordinaryLine = new OrderLine(fixture.Product("200", ""), 3, Guid.NewGuid(), order, []);
        order.UpdateOrderlines([staffLine, ordinaryLine]);

        Assert.Equal(expected, order.ChargedAmount.Value);
        Assert.Equal(50m, staffLine.Amount.Value);
        Assert.Equal(expected - 50m, ordinaryLine.Amount.Value);
        Assert.Equal(expected, order.GrandTotalWithOutVat.Value);
        Assert.Equal(order.OrderLineTotal.Value, order.GrandTotal.Value);
    }

    [Fact]
    public void GrandTotal_ReusesQuantityAllocationWithinCalculationButNotAfterBasketChanges()
    {
        var nodes = new Mock<INodeService>();
        nodes.Setup(x => x.NodeById("100", false)).Returns(new UmbracoContent { Path = "1,100" });
        using var fixture = new Fixture(nodeService: nodes.Object);
        Mock.Get(fixture.Store).SetupGet(x => x.Culture).Returns(new CultureInfoDto { Name = "en-US" });
        var order = new OrderInfo(new OrderData(), fixture.Store) { Discount = PercentageDiscount(0.2m) };
        var product = fixture.Product("100", "50");
        product.SetCategories("100");
        var lines = Enumerable.Range(0, 10)
            .Select(_ => new OrderLine(product, 1, Guid.NewGuid(), order, []))
            .ToList();
        order.UpdateOrderlines(lines);

        using (OrderPricingCalculationScope.Enter(order))
        {
            Assert.Equal(500m, order.GrandTotal.Value);
            Assert.Equal(500m, order.GrandTotalWithOutVat.Value);
            Assert.Equal(500m, order.ChargedAmount.Value);
            nodes.Verify(x => x.NodeById("100", false), Times.Once);
        }

        lines[0].Quantity = 2;

        Assert.Equal(550m, order.ChargedAmount.Value);
        nodes.Verify(x => x.NodeById("100", false), Times.Exactly(2));
    }

    // --- VatRoundingScope.PerLineVat with Ekom:ChargedAmountRounding (issue 14 test vectors, Vnn) ---

    // vector, GrandTotal, ChargedAmount, ChargedAmountRounding, ChargedVat
    public static TheoryData<string, decimal, decimal, decimal, decimal> PerLineVatOrderTotals => new()
    {
        { "V40", 14871.00m, 14871m, 0m, 2059m },
        { "V02", 15151.00m, 15151m, 0m, 1501m },
        { "V03", 11014.50m, 11015m, 0.50m, 1092m },
        { "V27", 7700.18m, 7701m, 0.82m, 763m },
        { "V41", 13900.18m, 13901m, 0.82m, 1963m },
        { "V42", 234.60m, 235m, 0.40m, 24m },
        { "V54", 30416.50m, 30417m, 0.50m, 4441m },
        { "V55", 7929.05m, 7930m, 0.95m, 1371m },
        { "V39", 111.01m, 112m, 0.99m, 11m },
    };

    [Theory]
    [MemberData(nameof(PerLineVatOrderTotals))]
    public void PerLineVat_RoundsOnlyTheAmountToPay(
        string vector,
        decimal grandTotal,
        decimal chargedAmount,
        decimal chargedAmountRounding,
        decimal chargedVat)
    {
        using var fixture = PerLineVatFixture();
        var order = VectorOrder(fixture, vector);

        Assert.Equal(grandTotal, order.GrandTotal.Value);
        Assert.Equal(chargedAmount, order.ChargedAmount.Value);
        // 0, not null, when the setting is on and the amount is already whole.
        Assert.NotNull(order.ChargedAmountRounding);
        Assert.Equal(chargedAmountRounding, order.ChargedAmountRounding.Value);
        Assert.Equal(chargedVat, order.ChargedVat.Value);
        // The rounding sits outside GrandTotal and VAT (these vectors have no gift cards).
        Assert.Equal(
            order.ChargedAmount.Value - order.ChargedAmountRounding.Value,
            order.GrandTotalWithOutVat.Value + order.ChargedVat.Value);
    }

    [Fact]
    public void PerLineVat_PaymentFeeVatIsInChargedVatButNotInVat()
    {
        using var fixture = PerLineVatFixture();
        var order = VectorOrder(fixture, "V40");

        Assert.Equal(12812.00m, order.GrandTotalWithOutVat.Value);
        Assert.Equal(2059m, order.Vat.Value);

        order.PaymentProvider = new OrderedPaymentProvider(FeeProvider(fixture.Store.Currency, 99.90m), order.StoreInfo);

        Assert.Equal(24m, order.PaymentProvider.Price.Vat.Value);
        Assert.Equal(2083m, order.ChargedVat.Value);
        Assert.Equal(2059m, order.Vat.Value);
        Assert.Equal(14995m, order.ChargedAmount.Value);
        Assert.Equal(0.10m, order.ChargedAmountRounding?.Value);
    }

    // vector, Ekom:ChargedAmountRounding, ChargedAmount, ChargedAmountRounding
    public static TheoryData<string, string, decimal, decimal?> ChargedAmountRoundingModes => new()
    {
        // V27 is 7700.18 before rounding.
        { "V27", "None", 7700.18m, null },
        { "V27", "RoundUp", 7701m, 0.82m },
        { "V27", "AwayFromZero", 7700m, -0.18m },
        { "V27", "RoundDown", 7700m, -0.18m },
        { "V27", "RoundToEven", 7700m, -0.18m },
        // V44 is 111.49 before rounding.
        { "V44", "RoundUp", 112m, 0.51m },
        { "V44", "AwayFromZero", 111m, -0.49m },
        { "V44", "RoundDown", 111m, -0.49m },
    };

    [Theory]
    [MemberData(nameof(ChargedAmountRoundingModes))]
    public void ChargedAmountRounding_FollowsTheConfiguredMode(
        string vector,
        string mode,
        decimal chargedAmount,
        decimal? chargedAmountRounding)
    {
        using var fixture = PerLineVatFixture(mode);
        var order = VectorOrder(fixture, vector);

        Assert.Equal(chargedAmount, order.ChargedAmount.Value);
        Assert.Equal(chargedAmountRounding, order.ChargedAmountRounding?.Value);
        Assert.Equal(order.ChargedAmount.Value, order.GrandTotal.Value + (chargedAmountRounding ?? 0));
    }

    // vector, gift card amount, ChargedAmount, ChargedAmountRounding
    public static TheoryData<string, decimal, decimal, decimal> GiftcardRounding => new()
    {
        { "V27", 25m, 7676m, 0.82m },
        { "V27", 1000m, 6701m, 0.82m },
        { "V27", 8000m, 0m, 0m },
        { "V45", 50m, 62m, 0.60m },
        { "V45", 50.75m, 61m, 0.35m },
        { "V45", 200m, 0m, 0m },
    };

    [Theory]
    [MemberData(nameof(GiftcardRounding))]
    public void ChargedAmountRounding_RoundsWhatIsLeftAfterGiftcards(
        string vector,
        decimal giftcard,
        decimal chargedAmount,
        decimal chargedAmountRounding)
    {
        using var fixture = PerLineVatFixture();
        var order = VectorOrder(fixture, vector);
        var grandTotal = order.GrandTotal.Value;

        order.Giftcards = [new Giftcard { Amount = giftcard, Code = "rounding-giftcard" }];

        Assert.Equal(chargedAmount, order.ChargedAmount.Value);
        Assert.Equal(chargedAmountRounding, order.ChargedAmountRounding?.Value);
        Assert.Equal(grandTotal, order.GrandTotal.Value);
    }

    // vector, amount for discount comparison (fees included)
    public static TheoryData<string, decimal> UnroundedAmounts => new()
    {
        { "V27", 7700.18m },
        { "V41", 13900.18m },
    };

    [Theory]
    [MemberData(nameof(UnroundedAmounts))]
    public void DiscountComparisonAndProviderRanges_UseTheAmountBeforeRounding(string vector, decimal comparisonAmount)
    {
        using var fixture = PerLineVatFixture();
        var order = VectorOrder(fixture, vector);

        Assert.Equal(0.82m, order.ChargedAmountRounding?.Value);
        Assert.Equal(comparisonAmount, order.GetChargedAmountForDiscountComparison());
        // Without the 6200 delivery fee in V41.
        Assert.Equal(7700.18m, OrderService.GetProviderConstraintAmount(order));
    }

    [Fact]
    public void ChargedAmountRounding_IsRecalculatedAfterReload()
    {
        using var fixture = PerLineVatFixture();
        var order = VectorOrder(fixture, "V27");
        var json = JsonConvert.SerializeObject(order, EkomJsonDotNet.Settings);

        var reloaded = new OrderInfo(new OrderData { OrderInfo = json });

        Assert.Contains("\"ChargedAmountRounding\"", json, StringComparison.Ordinal);
        Assert.Equal(7701m, reloaded.ChargedAmount.Value);
        Assert.Equal(0.82m, reloaded.ChargedAmountRounding?.Value);
        Assert.Equal(7700.18m, reloaded.GrandTotal.Value);
        Assert.Equal(6937.18m, Assert.Single(reloaded.OrderLines).Amount.WithoutVat.Value);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DefaultSettings_KeepChargedAmountAndOrderJsonUnchanged(bool isk)
    {
        // No Ekom:ChargedAmountRounding key and the default PerUnit scope.
        using var fixture = new Fixture(vatIncluded: false, vat: 0.24m);
        SetStore(fixture, isk);
        var order = VectorOrder(fixture, isk ? "V01" : "V27");

        AssertChargedAmountNotRounded(order);
    }

    [Fact]
    public void ChargedAmountRounding_IsIgnoredOutsideIsk()
    {
        using var fixture = PerLineVatFixture(isk: false);
        var order = VectorOrder(fixture, "V27");

        Assert.NotEqual(decimal.Truncate(order.GrandTotal.Value), order.GrandTotal.Value);
        AssertChargedAmountNotRounded(order);
    }

    [Fact]
    public void ChargedAmountRounding_IsOmittedBySystemTextJsonWhenNull()
    {
        // System.Text.Json serializes an order typed as IOrderInfo through the interface, so the
        // interface member needs its own attribute for the property to stay out when it is null.
        foreach (var type in new[] { typeof(IOrderInfo), typeof(OrderInfo) })
        {
            var attribute = (System.Text.Json.Serialization.JsonIgnoreAttribute?)Attribute.GetCustomAttribute(
                type.GetProperty(nameof(IOrderInfo.ChargedAmountRounding))!,
                typeof(System.Text.Json.Serialization.JsonIgnoreAttribute));

            Assert.NotNull(attribute);
            Assert.Equal(System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull, attribute.Condition);
        }
    }

    private static void AssertChargedAmountNotRounded(OrderInfo order)
    {
        Assert.Null(order.ChargedAmountRounding);
        // The same value and the same decimal scale as before the setting existed.
        Assert.Equal(decimal.GetBits(order.GrandTotal.Value), decimal.GetBits(order.ChargedAmount.Value));
        Assert.DoesNotContain(
            "\"ChargedAmountRounding\"",
            JsonConvert.SerializeObject(order, EkomJsonDotNet.Settings),
            StringComparison.Ordinal);
    }

    // A line as an ERP integration sends it: Price is the list price when FixedDiscount is set, else the unit price.
    private sealed record VectorLine(decimal Price, decimal? FixedDiscount, decimal Quantity, decimal Rate);

    private static readonly Dictionary<string, (bool Fee, VectorLine[] Lines)> Vectors = new()
    {
        ["V01"] = (false, new VectorLine[] { new(155m, 46.50m, 72m, 0.11m) }),
        ["V02"] = (false, new VectorLine[] { new(155m, 46.50m, 72m, 0.11m), new(278m, 83.40m, 30m, 0.11m) }),
        ["V03"] = (false, new VectorLine[]
        {
            new(5229m, 2614.50m, 1m, 0.11m),
            new(936m, 280.80m, 5m, 0.11m),
            new(112m, null, 36m, 0.11m),
        }),
        ["V27"] = (false, new VectorLine[] { new(334m, 110.22m, 31m, 0.11m) }),
        ["V39"] = (false, new VectorLine[] { new(100m, 150m, 3m, 0.11m), new(100.01m, null, 1m, 0.11m) }),
        ["V40"] = (true, new VectorLine[] { new(155m, 46.50m, 72m, 0.11m) }),
        ["V41"] = (true, new VectorLine[] { new(334m, 110.22m, 31m, 0.11m) }),
        ["V42"] = (false, new VectorLine[] { new(105.30m, null, 1m, 0.11m), new(35.10m, null, 3m, 0.11m) }),
        ["V44"] = (false, new VectorLine[] { new(100.49m, null, 1m, 0.11m) }),
        ["V45"] = (false, new VectorLine[] { new(100.40m, null, 1m, 0.11m) }),
        ["V54"] = (true, new VectorLine[]
        {
            new(281m, 98.35m, 32m, 0.11m),
            new(1128m, 394.80m, 8m, 0.11m),
            new(801m, 280.35m, 4m, 0.11m),
            new(8450m, 1267.50m, 1m, 0.24m),
        }),
        ["V55"] = (true, new VectorLine[] { new(1833m, 274.95m, 1m, 0.11m) }),
    };

    // An ISK store without VAT in its prices, store VAT 24 % (the delivery fee's rate) and VAT on shipping.
    private static Fixture PerLineVatFixture(string chargedAmountRounding = "RoundUp", bool isk = true)
    {
        var fixture = new Fixture(vatIncluded: false, vat: 0.24m, overrides: new Dictionary<string, string?>
        {
            ["Ekom:VatRoundingScope"] = "PerLineVat",
            ["Ekom:VatCalcRounding"] = "AwayFromZero",
            ["Ekom:ChargedAmountRounding"] = chargedAmountRounding,
        });
        SetStore(fixture, isk);
        return fixture;
    }

    // Before new OrderInfo: StoreInfo copies the store.
    private static void SetStore(Fixture fixture, bool isk)
    {
        var store = Mock.Get(fixture.Store);
        if (isk)
        {
            var currency = new CurrencyModel { CurrencyValue = "is-IS", CurrencyFormat = "C0" };
            store.SetupGet(x => x.Currency).Returns(currency);
            store.SetupGet(x => x.Currencies).Returns([currency]);
        }

        store.SetupGet(x => x.Culture).Returns(new CultureInfoDto { Name = isk ? "is-IS" : "en-US" });
        store.SetupGet(x => x.ApplyVatOnShipping).Returns(true);
    }

    private static OrderInfo VectorOrder(Fixture fixture, string vector)
    {
        var (fee, lines) = Vectors[vector];
        var currency = fixture.Store.Currency;
        var order = new OrderInfo(new OrderData { OrderStatus = OrderStatus.Incomplete }, fixture.Store);
        order.UpdateOrderlines(lines
            .Select(line => new OrderLine(
                fixture.Product(
                    line.Price.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "",
                    vat: (line.Rate * 100m).ToString(System.Globalization.CultureInfo.InvariantCulture)),
                line.Quantity,
                Guid.NewGuid(),
                order,
                [],
                orderDynamic: new OrderDynamicRequest
                {
                    Prices = [new Price(line.Price, currency, line.Rate, false, line.FixedDiscount is { } amount ? BestPrice(amount) : null)],
                }))
            .ToList());

        if (fee)
        {
            order.ShippingProvider = new OrderedShippingProvider(FeeProvider(currency, 5000m), order.StoreInfo);
            Assert.Equal(1200m, order.ShippingProvider.Price.Vat.Value);
        }

        return order;
    }

    // A shipping or payment fee at 24 %.
    private static JObject FeeProvider(CurrencyModel currency, decimal net) => new()
    {
        ["Id"] = 1,
        ["Key"] = Guid.NewGuid(),
        ["Title"] = "Fee",
        ["Price"] = JToken.FromObject(new Price(net, currency, 0.24m, false)),
    };

    // A customer price: the list price with a fixed discount and no constraints.
    private static OrderedDiscount BestPrice(decimal amount)
        => new(Guid.NewGuid(), "Best Price", false, amount, DiscountType.Fixed, [], [], null, false, true);

    private static OrderedDiscount PercentageDiscount(decimal amount, bool stackable = false)
        => new(Guid.NewGuid(), "Customer discount", stackable, amount, DiscountType.Percentage,
            [], [], new Constraints(), false, true);

    private static UmbracoContent Content(
        string price,
        string target,
        string path = "-1,100,200",
        bool disableDiscounts = false,
        string? vat = null)
    {
        var properties = new Dictionary<string, string>
        {
            ["id"] = path.Split(',')[^1],
            ["__Key"] = Guid.NewGuid().ToString(),
            ["parentID"] = "100",
            ["parentKey"] = Guid.NewGuid().ToString(),
            ["level"] = "3",
            ["nodeName"] = "Regression product",
            ["__Path"] = path,
            ["__NodeTypeAlias"] = "ekmProduct",
            ["sortOrder"] = "0",
            ["createDate"] = "2024-01-01T00:00:00Z",
            ["updateDate"] = "2024-01-01T00:00:00Z",
            ["sku"] = "native-price-test",
            ["price"] = price,
            ["ekmDiscountPrice"] = target,
            ["disableDiscounts"] = disableDiscounts.ToString(),
        };
        if (vat != null)
        {
            // A percentage, for example "11".
            properties["vat"] = vat;
        }

        return new(new Dictionary<string, string>(), properties);
    }

    private sealed class TestVariant(UmbracoContent content, IStore store, IProduct product) : Variant(content, store)
    {
        public override IProduct? Product => product;
        public void SetTarget(string target) => _properties["ekmDiscountPrice"] = target;
    }

    private sealed class TestProduct(UmbracoContent content, IStore store) : Product(content, store)
    {
        public void SetTarget(string target) => _properties["ekmDiscountPrice"] = target;
        public void SetCategories(string categories) => _properties["categories"] = categories;
    }

    private sealed class Fixture : IDisposable
    {
        private readonly ConfigurationScope _configuration;
        private readonly MemoryCache _memory = new(new MemoryCacheOptions());
        public DiscountEvents Events { get; } = new();
        public IStore Store { get; }

        public Fixture(
            bool vatIncluded = true,
            decimal vat = 0,
            bool useSecondCurrency = false,
            INodeService? nodeService = null,
            IDictionary<string, string?>? overrides = null)
        {
            var usd = new CurrencyModel { CurrencyValue = "en-US", CurrencyFormat = "C" };
            var gbp = new CurrencyModel { CurrencyValue = "en-GB", CurrencyFormat = "C" };
            var store = new Mock<IStore>();
            store.SetupGet(x => x.Alias).Returns("Web");
            store.SetupGet(x => x.Currency).Returns(useSecondCurrency ? gbp : usd);
            store.SetupGet(x => x.Currencies).Returns([usd, gbp]);
            store.SetupGet(x => x.Vat).Returns(vat);
            store.SetupGet(x => x.VatIncludedInPrice).Returns(vatIncluded);
            Store = store.Object;
            var discounts = new Mock<IPerStoreCache<IProductDiscount>>();
            discounts.SetupGet(x => x.Cache).Returns(new ConcurrentDictionary<string, ConcurrentDictionary<Guid, IProductDiscount>>());
            var stores = new Mock<IStoreService>();
            stores.Setup(x => x.GetStoreByAlias("Web")).Returns(Store);
            stores.Setup(x => x.GetStoreFromCache()).Returns(Store);
            _configuration = new ConfigurationScope(overrides: overrides, addServices: services =>
            {
                services.AddSingleton<IMemoryCache>(_memory);
                services.AddSingleton(new ProductDiscountService(discounts.Object, Events));
                services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
                services.AddSingleton<IStoreService>(stores.Object);
                services.AddSingleton(new Ekom.API.Store(stores.Object, Mock.Of<ICacheRefreshService>()));
                if (nodeService != null) services.AddSingleton(nodeService);
                services.AddTransient(sp => new Catalog(Mock.Of<ILogger<Catalog>>(),
                    sp.GetRequiredService<Configuration>(), sp.GetRequiredService<IServiceScopeFactory>(),
                    Mock.Of<IPerStoreIndexedCache<IProduct>>(), Mock.Of<IPerStoreIndexedCache<ICategory>>(),
                    discounts.Object, Mock.Of<IPerStoreIndexedCache<IVariant>>(),
                    Mock.Of<IPerStoreIndexedCache<IVariantGroup>>(), stores.Object,
                    sp.GetRequiredService<IHttpContextAccessor>(), Mock.Of<IProductFilterService>()));
            });
        }

        public TestProduct Product(string price, string target, bool disableDiscounts = false, string? vat = null)
            => new(Content(price, target, disableDiscounts: disableDiscounts, vat: vat), Store);

        public void Dispose()
        {
            _configuration.Dispose();
            _memory.Dispose();
        }
    }
}
