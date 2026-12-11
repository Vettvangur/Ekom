using Ekom.DataEditors;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Infrastructure.Search.PropertyValueHandlers;
using Xunit;

namespace Ekom.U19.Tests;

public sealed class PropertySearchTests
{
    private readonly EkomPropertySearchValueHandler _handler = new(
        new HtmlIndexValueParser(NullLogger<HtmlIndexValueParser>.Instance));

    [Fact]
    public void IndexesLanguageTextWithoutConfigurationMetadata()
    {
        var texts = _handler.ReadTexts("""
            {"type":"Language","dtdGuid":"do-not-index","values":{"en-US":"Blue dress","is-IS":"Icelandic title"}}
            """);
        Assert.Equal(["Blue dress", "Icelandic title"], texts);
    }

    [Fact]
    public void IndexesStoreRichTextWithoutMarkupOrBlocksMetadata()
    {
        var texts = _handler.ReadTexts("""
            {"type":"Store","values":{"Store":{"markup":"<p>Blue &amp; white</p>","blocks":{"layout":"do-not-index"}}}}
            """);
        Assert.Equal(["Blue & white"], texts);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{broken")]
    [InlineData("{\"values\":{\"Store\":\"<p></p>\"}}")]
    [InlineData("{\"values\":{\"Store\":false,\"Other\":123}}")]
    public void EmptyInvalidAndNonTextValuesAreNotIndexed(string? raw) => Assert.Empty(_handler.ReadTexts(raw));

    [Fact]
    public void ReadsRequestedPublishedVariant()
    {
        var property = new Mock<IProperty>();
        property.SetupGet(x => x.Alias).Returns("title");
        property.Setup(x => x.GetValue("en-US", null, true)).Returns("{\"values\":{\"en-US\":\"Published title\"}}");

        var field = Assert.Single(_handler.GetIndexFields(property.Object, "en-US", null, true, Mock.Of<IContentBase>()));

        Assert.Equal("title", field.FieldName);
        Assert.Equal("en-US", field.Culture);
        Assert.Equal(["Published title"], field.Value.Texts);
    }
}
