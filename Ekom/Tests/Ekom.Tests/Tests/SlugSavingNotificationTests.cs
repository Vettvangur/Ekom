#if NET10_0
using Ekom.Cache;
using Ekom.Models;
using Ekom.Umb;
using Moq;
using System.Collections.Concurrent;
using System.Text.Json;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Xunit;

namespace Ekom.Tests.Tests;

public class SlugSavingNotificationTests
{
    [Theory]
    [InlineData("ekmProduct", "Language", "en-US", "is-IS")]
    [InlineData("ekmProduct", "Store", "IS", "FI")]
    [InlineData("ekmCategory", "Language", "en-US", "is-IS")]
    public async Task SaveCreatesWrappedSlugsAndResetsToggle(string alias, string type, string first, string second)
    {
        var fixture = new Fixture(alias, type, first, second);
        await fixture.SaveAsync();

        using var json = JsonDocument.Parse(Assert.IsType<string>(fixture.SavedSlug));
        Assert.Equal(type, json.RootElement.GetProperty("type").GetString());
        Assert.Equal(fixture.DataTypeKey, json.RootElement.GetProperty("dtdGuid").GetGuid());
        Assert.Equal("first-product", json.RootElement.GetProperty("values").GetProperty(first).GetString());
        Assert.Equal("second-product", json.RootElement.GetProperty("values").GetProperty(second).GetString());
        fixture.Content.Verify(x => x.SetValue("updateSlug", false, null, null), Times.Once);
        // The saved false toggle makes the action one-shot on the next save.
        fixture.Content.Setup(x => x.GetValue<bool>("updateSlug", null, null, false)).Returns(false);
        fixture.Content.Invocations.Clear();
        await fixture.SaveAsync();
        Assert.DoesNotContain(fixture.Content.Invocations, call => call.Method.Name == "SetValue");
    }

    [Theory]
    [InlineData(false, false, "ekmProduct")]
    [InlineData(true, true, "ekmProduct")]
    [InlineData(true, false, "ekmProductVariant")]
    public async Task InactiveCancelledOrUnrelatedSaveDoesNotChangeProperties(bool enabled, bool cancelled, string alias)
    {
        var fixture = new Fixture(alias);
        fixture.Content.Setup(x => x.GetValue<bool>("updateSlug", null, null, false)).Returns(enabled);
        await fixture.SaveAsync(cancelled);
        Assert.DoesNotContain(fixture.Content.Invocations, call => call.Method.Name == "SetValue");
    }

    [Fact]
    public async Task ExistingCustomSlugIsNormalizedAndRetained()
    {
        var fixture = new Fixture();
        fixture.SlugProperty.Setup(x => x.GetValue(null, null, false))
            .Returns("{\"type\":\"Language\",\"values\":{\"en-US\":\"Custom Address\"}}");
        await fixture.SaveAsync();
        using var json = JsonDocument.Parse(Assert.IsType<string>(fixture.SavedSlug));
        Assert.Equal("custom-address", json.RootElement.GetProperty("values").GetProperty("en-US").GetString());
    }

    private sealed class Fixture
    {
        public Mock<IContent> Content { get; } = new();
        public Mock<IProperty> SlugProperty { get; } = new();
        public Guid DataTypeKey { get; } = Guid.NewGuid();
        public string? SavedSlug { get; private set; }
        private readonly SlugSavingNotificationHandler _handler;

        public Fixture(string alias = "ekmProduct", string type = "Language", string first = "en-US", string second = "is-IS")
        {
            Content.SetupGet(x => x.ContentType).Returns(Mock.Of<ISimpleContentType>(x => x.Alias == alias));
            Content.Setup(x => x.HasProperty("updateSlug")).Returns(true);
            Content.Setup(x => x.HasProperty("slug")).Returns(true);
            Content.Setup(x => x.GetValue<bool>("updateSlug", null, null, false)).Returns(true);
            Content.Setup(x => x.GetValue<string>("title", null, null, false)).Returns(JsonSerializer.Serialize(new
            {
                type,
                values = new Dictionary<string, string> { [first] = "First Product", [second] = "Second Product" },
            }));
            SlugProperty.SetupGet(x => x.Alias).Returns("slug");
            SlugProperty.SetupGet(x => x.PropertyType).Returns(Mock.Of<IPropertyType>(x => x.DataTypeId == 123));
            Content.SetupGet(x => x.Properties).Returns(new PropertyCollection([SlugProperty.Object]));
            Content.Setup(x => x.SetValue("slug", It.IsAny<object>(), null, null))
                .Callback<string, object, string, string>((_, value, _, _) => SavedSlug = value.ToString());
            var dataTypes = new Mock<IDataTypeService>();
            dataTypes.Setup(x => x.GetDataType(123)).Returns(Mock.Of<IDataType>(x => x.Key == DataTypeKey));
            var helper = new Mock<IShortStringHelper>();
            helper.Setup(x => x.CleanStringForUrlSegment(It.IsAny<string>()))
                .Returns((string value) => value.ToLowerInvariant().Replace(' ', '-'));
            helper.Setup(x => x.CleanStringForUrlSegment(It.IsAny<string>(), It.IsAny<string>()))
                .Returns((string value, string _) => value.ToLowerInvariant().Replace(' ', '-'));
            var products = new Mock<IPerStoreIndexedCache<IProduct>>();
            products.SetupGet(x => x.Cache).Returns(new ConcurrentDictionary<string, ConcurrentDictionary<Guid, IProduct>>());
            _handler = new SlugSavingNotificationHandler(helper.Object, dataTypes.Object, products.Object);
        }

        public Task SaveAsync(bool cancelled = false)
        {
            var notification = new ContentSavingNotification([Content.Object], new EventMessages());
            if (cancelled) notification.CancelOperation(new EventMessage("Test", "Cancelled", EventMessageType.Error));
            return _handler.HandleAsync(notification, CancellationToken.None);
        }
    }
}
#endif
