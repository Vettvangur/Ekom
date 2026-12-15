using Ekom.Models.Comparers;
using System.Globalization;
using Xunit;

namespace Ekom.Tests.Tests;

public class SemiNumericComparerTests
{
    [Theory]
    [InlineData("is-IS")]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    [InlineData("")]
    public void OrdersNumbersByValueInEveryCulture(string culture)
    {
        string[] values = ["10", "Large", "2", "1.5", "0,5", "-1"];

        var sorted = WithCulture(culture, () => values.OrderBy(x => x, new SemiNumericComparer()).ToArray());

        Assert.Equal(["-1", "0,5", "1.5", "2", "10", "Large"], sorted);
    }

    [Theory]
    [InlineData("is-IS")]
    [InlineData("en-US")]
    [InlineData("")]
    public void TreatsCommaAndPointAsTheSameDecimalSeparator(string culture)
    {
        var result = WithCulture(culture, () => new SemiNumericComparer().Compare("2,5", "2.5"));

        Assert.Equal(0, result);
    }

    [Theory]
    [InlineData("1,000.5")]
    [InlineData("1.000,5")]
    [InlineData("1e3")]
    [InlineData("XL")]
    [InlineData("")]
    [InlineData(null)]
    public void DoesNotReadAmbiguousOrNonNumericValuesAsNumbers(string? value)
    {
        Assert.False(SemiNumericComparer.TryParseDecimal(value, out _));
    }

    [Fact]
    public void OrdersTextAfterNumbersIgnoringCase()
    {
        string[] values = ["b", "A", "3", "C"];

        var sorted = WithCulture("en-US", () => values.OrderBy(x => x, new SemiNumericComparer()).ToArray());

        Assert.Equal(["3", "A", "b", "C"], sorted);
    }

    private static T WithCulture<T>(string culture, Func<T> action)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            return action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
