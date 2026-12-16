using Ekom.Models;
using Ekom.Tests.Objects;
using Ekom.Utilities;
using Xunit;

namespace Ekom.Tests.Tests;

/// <summary>
/// VatRoundingScope.PerLineVat on a single line: the net is rounded to 2 decimals (half away from zero),
/// then the VAT (net x rate) once to whole ISK. The numbers are the issue 14 test vectors (Vnn).
/// </summary>
public class PerLineVatRoundingTests
{
    private static readonly CurrencyModel Isk = new() { CurrencyValue = "is-IS", CurrencyFormat = "C0" };
    private static readonly CurrencyModel Usd = new() { CurrencyValue = "en-US", CurrencyFormat = "C" };

    // vector, price (the list price when fixedDiscount is set, else the unit price), fixedDiscount, VAT rate,
    // quantity, discounted quantity, then the expected net, VAT and gross.
    public static TheoryData<string, decimal, decimal?, decimal, decimal, decimal?, decimal, decimal, decimal> Lines => new()
    {
        { "V01", 155m, 46.50m, 0.11m, 72m, null, 7812.00m, 859m, 8671.00m },
        { "V02 line 2", 194.60m, null, 0.11m, 30m, null, 5838.00m, 642m, 6480.00m },
        { "V05", 340m, 145.35m, 0.11m, 253.96m, null, 49433.31m, 5438m, 54871.31m },
        { "V10", 581.25m, null, 0.11m, 6.5m, null, 3778.13m, 416m, 4194.13m },
        { "V12", 2295m, 1035.045m, 0.11m, 3m, null, 3779.87m, 416m, 4195.87m },
        { "V13", 2610m, null, 0.11m, 5m, null, 13050.00m, 1436m, 14486.00m },
        { "V19", 412.50m, null, 0.24m, 2.5m, null, 1031.25m, 248m, 1279.25m },
        { "V20", 1000.50m, null, 0m, 3m, null, 3001.50m, 0m, 3001.50m },
        { "V24", 2614.50m, null, 0.11m, 1m, null, 2614.50m, 288m, 2902.50m },
        { "V34", 383.993856m, null, 0.11m, 600m, null, 230396.31m, 25344m, 255740.31m },
        { "V45", 100.40m, null, 0.11m, 1m, null, 100.40m, 11m, 111.40m },
        { "V36", 155m, 46.50m, 0.11m, 72m, 36m, 9486.00m, 1043m, 10529.00m },
        { "V37", 340m, 145.35m, 0.11m, 2.5m, 1.25m, 668.31m, 74m, 742.31m },
        { "V38", 200m, 20.25m, 0.11m, 4m, 10m, 719.00m, 79m, 798.00m },
        { "V39 line 1", 100m, 150m, 0.11m, 3m, null, 0m, 0m, 0m },
    };

    public static IEnumerable<object?[]> LineInputs => Lines.Select(row => row[..6]);

    [Theory]
    [MemberData(nameof(Lines))]
    public void PerLineVat_RoundsLineNetToTwoDecimalsAndVatOncePerLine(
        string vector,
        decimal price,
        decimal? fixedDiscount,
        decimal rate,
        decimal quantity,
        decimal? discountedQuantity,
        decimal net,
        decimal vat,
        decimal gross)
    {
        _ = vector; // names the row in the test output
        using var configurationScope = Settings("PerLineVat");

        var line = Line(Isk, vatIncluded: false, price, fixedDiscount, rate, quantity, discountedQuantity);

        Assert.Equal(net, line.WithoutVat.Value);
        Assert.Equal(vat, line.Vat.Value);
        Assert.Equal(gross, line.WithVat.Value);
    }

    [Fact]
    public void PerTotal_RoundsTheGrossSoTheVatKeepsAurar()
    {
        // V45 under PerTotal: why PerLineVat exists, and PerTotal itself is unchanged.
        using var configurationScope = Settings("PerTotal");

        var line = Line(Isk, vatIncluded: false, 100.40m, null, 0.11m, 1m, null);

        Assert.Equal(100.40m, line.WithoutVat.Value);
        Assert.Equal(10.60m, line.Vat.Value);
        Assert.Equal(111m, line.WithVat.Value);
    }

    [Theory]
    [MemberData(nameof(LineInputs))]
    public void PerLineVat_CalculatesAsPerTotal_WhenPricesIncludeVatOrCurrencyIsNotIsk(
        string vector,
        decimal price,
        decimal? fixedDiscount,
        decimal rate,
        decimal quantity,
        decimal? discountedQuantity)
    {
        _ = vector; // names the row in the test output

        foreach (var (currency, vatIncluded) in new[] { (Isk, true), (Usd, false) })
        {
            var perTotal = Totals("PerTotal", currency, vatIncluded, price, fixedDiscount, rate, quantity, discountedQuantity);
            var perLineVat = Totals("PerLineVat", currency, vatIncluded, price, fixedDiscount, rate, quantity, discountedQuantity);

            Assert.Equal(perTotal, perLineVat);
        }
    }

    [Fact]
    public void RoundLineNet_RoundsIskOnceToTwoDecimalsHalfAwayFromZero()
    {
        // EkomRounding first rounds to 5 decimals, which would turn 1.00499995 into 1.01.
        Assert.Equal(1.00m, Calculator.RoundLineNet(1.00499995m, "ISK"));
        Assert.Equal(3779.87m, Calculator.RoundLineNet(3779.865m, "ISK"));
        Assert.Equal(-3779.87m, Calculator.RoundLineNet(-3779.865m, "ISK"));
        Assert.Equal(3779.865m, Calculator.RoundLineNet(3779.865m, "USD"));
    }

    [Fact]
    public void VatFromNet_RoundsIskVatToWholeIsk()
    {
        using var configurationScope = new ConfigurationScope(("Ekom:VatCalcRounding", "AwayFromZero"));

        Assert.Equal(11m, Calculator.VatFromNet(100.40m, 0.11m, "ISK"));
    }

    [Theory]
    [InlineData("AwayFromZero", 545)]
    [InlineData("RoundToEven", 544)]
    public void PerLineVat_VatCalcRoundingGovernsOnlyTheVat(string vatCalcRounding, int expectedVat)
    {
        // V14: 15 x 330 = 4950.00 net, VAT 544.5.
        using var configurationScope = new ConfigurationScope(
            ("Ekom:VatRoundingScope", "PerLineVat"),
            ("Ekom:VatCalcRounding", vatCalcRounding));

        var line = Line(Isk, vatIncluded: false, 330m, null, 0.11m, 15m, null);

        Assert.Equal(4950.00m, line.WithoutVat.Value);
        Assert.Equal((decimal)expectedVat, line.Vat.Value);
    }

    private static ConfigurationScope Settings(string vatRoundingScope)
        => new(
            ("Ekom:VatRoundingScope", vatRoundingScope),
            ("Ekom:VatCalcRounding", "AwayFromZero"),
            ("Ekom:ChargedAmountRounding", "RoundUp"));

    private static (decimal Net, decimal Vat, decimal Gross) Totals(
        string vatRoundingScope,
        CurrencyModel currency,
        bool vatIncluded,
        decimal price,
        decimal? fixedDiscount,
        decimal rate,
        decimal quantity,
        decimal? discountedQuantity)
    {
        using var configurationScope = Settings(vatRoundingScope);
        var line = Line(currency, vatIncluded, price, fixedDiscount, rate, quantity, discountedQuantity);

        return (line.WithoutVat.Value, line.Vat.Value, line.WithVat.Value);
    }

    private static Price Line(
        CurrencyModel currency,
        bool vatIncluded,
        decimal price,
        decimal? fixedDiscount,
        decimal rate,
        decimal quantity,
        decimal? discountedQuantity)
        => new(
            price,
            currency,
            rate,
            vatIncluded,
            fixedDiscount is { } amount ? BestPrice(amount) : null,
            quantity,
            discountedQuantity);

    // A customer price as an ERP integration sends it: the list price with a fixed discount and no constraints.
    private static OrderedDiscount BestPrice(decimal amount)
        => new(Guid.NewGuid(), "Best Price", false, amount, DiscountType.Fixed, [], [], null, false, true);
}
