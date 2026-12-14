using Ekom.Algolia.Models.Events;
using Ekom.Algolia.Services;
using Ekom.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Globalization;
using System.Net;
using System.Text.Json;
using Xunit;

namespace Ekom.Tests.Tests;

public class AlgoliaInsightsClientTests
{
    [Theory]
    [InlineData("Added To Cart", "addToCart")]
    [InlineData("Started Checkout", null)]
    [InlineData("Purchased", "purchase")]
    public async Task Sends_Ecommerce_Conversion_Object_Data_As_Array(string eventName, string? eventSubtype)
    {
        using var handler = new CapturingHandler();
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://insights.algolia.io/1/")
        };
        var client = new AlgoliaInsightsClient(httpClient, NullLogger<AlgoliaInsightsClient>.Instance);
        var evt = new AlgoliaInsightsEvent
        {
            EventType = "conversion",
            EventSubtype = eventSubtype,
            EventName = eventName,
            Index = "products",
            UserToken = "user-token",
            ObjectIds = ["product-1"],
            Currency = "USD",
            ObjectData =
            [
                new Dictionary<string, object?>
                {
                    ["queryID"] = "query-id",
                    ["price"] = 10m,
                    ["discount"] = 2m,
                    ["quantity"] = 3m
                }
            ]
        };

        await client.SendEventsAsync([evt]);

        using var document = JsonDocument.Parse(handler.RequestBody);
        var objectData = document.RootElement
            .GetProperty("events")[0]
            .GetProperty("objectData");

        Assert.Equal(JsonValueKind.Array, objectData.ValueKind);
        Assert.Equal("query-id", objectData[0].GetProperty("queryID").GetString());
        Assert.Equal(10m, objectData[0].GetProperty("price").GetDecimal());
        Assert.Equal(2m, objectData[0].GetProperty("discount").GetDecimal());
        Assert.Equal(3m, objectData[0].GetProperty("quantity").GetDecimal());
        var sentEvent = document.RootElement.GetProperty("events")[0];
        Assert.Equal("conversion", sentEvent.GetProperty("eventType").GetString());
        Assert.Equal("USD", sentEvent.GetProperty("currency").GetString());
        Assert.False(sentEvent.TryGetProperty("queryID", out _));
        if (eventSubtype == null)
            Assert.False(sentEvent.TryGetProperty("eventSubtype", out _));
        else
            Assert.Equal(eventSubtype, sentEvent.GetProperty("eventSubtype").GetString());
    }

    [Fact]
    public async Task Sends_Query_Id_When_Present()
    {
        using var handler = new CapturingHandler();
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://insights.algolia.io/1/")
        };
        var client = new AlgoliaInsightsClient(httpClient, NullLogger<AlgoliaInsightsClient>.Instance);
        var evt = new AlgoliaInsightsEvent
        {
            EventType = "conversion",
            EventName = "Purchased",
            Index = "products",
            UserToken = "user-token",
            QueryId = "query-id",
            ObjectIds = ["product-1"]
        };

        await client.SendEventsAsync([evt]);

        using var document = JsonDocument.Parse(handler.RequestBody);
        var sentEvent = document.RootElement.GetProperty("events")[0];
        Assert.Equal("query-id", sentEvent.GetProperty("queryID").GetString());
    }

    [Fact]
    public void Creates_Ecommerce_Object_Data_With_Per_Unit_Price_And_Discount()
    {
        var objectData = CreateData("en-US", 59.97m, 3.99m, 3m);

        Assert.Equal("query-id", objectData["queryID"]);
        Assert.Equal(19.99m, objectData["price"]);
        Assert.Equal(1.33m, objectData["discount"]);
        Assert.Equal(3m, objectData["quantity"]);
    }

    [Theory]
    [InlineData("en-US", "1000", "200", 3, "333.33", "66.67")]
    [InlineData("is-IS", "1234.6000000000000000", "100.5000000000000000", 1, "1235", "101")]
    [InlineData("en-US", "1000.0000000000000000", "200.0000000000000000", 1, "1000", "200")]
    [InlineData("ar-KW", "1", "0.2", 3, "0.333", "0.067")]
    [InlineData("en-US", "25", "10000000000000000", 1, "25", null)]
    [InlineData("en-US", "1.005", "0.004", 1, "1.01", null)]
    [InlineData("en-US", "12345678901234.56", "1", 1, "12345678901234.6", "1")]
    [InlineData("en-US", "9999999999999999", "0", 1, "9999999999999999", null)]
    [InlineData("en-US", "10000000000000000", "1", 1, null, null)]
    public async Task Sends_Valid_Unit_Amounts_Without_Losing_Attribution(
        string culture, string total, string discount, int quantity, string? expectedPrice, string? expectedDiscount)
    {
        var data = CreateData(culture, decimal.Parse(total, CultureInfo.InvariantCulture),
            decimal.Parse(discount, CultureInfo.InvariantCulture), quantity);
        using var handler = new CapturingHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://insights.algolia.io/1/") };
        var client = new AlgoliaInsightsClient(http, NullLogger<AlgoliaInsightsClient>.Instance);
        await client.SendEventsAsync([new AlgoliaInsightsEvent
        {
            EventType = "conversion",
            EventName = "Purchased",
            EventSubtype = "purchase",
            Index = "products",
            UserToken = "user-token",
            ObjectIds = ["product-1"],
            Currency = new RegionInfo(culture).ISOCurrencySymbol,
            ObjectData = [data],
        }]);

        using var document = JsonDocument.Parse(handler.RequestBody);
        var item = document.RootElement.GetProperty("events")[0].GetProperty("objectData")[0];
        Assert.Equal("query-id", item.GetProperty("queryID").GetString());
        Assert.Equal(quantity, item.GetProperty("quantity").GetDecimal());
        Assert.Equal(expectedPrice, item.TryGetProperty("price", out var price) ? price.GetRawText() : null);
        Assert.Equal(expectedDiscount, item.TryGetProperty("discount", out var saving) ? saving.GetRawText() : null);
    }

    private static IReadOnlyDictionary<string, object?> CreateData(string culture, decimal total, decimal discount, decimal quantity)
    {
        var orderLineKey = Guid.NewGuid();
        var tracking = new OrderTracking();
        tracking.Algolia.AddLine(orderLineKey, "query-id");

        var orderInfo = new Mock<IOrderInfo>();
        orderInfo.SetupGet(order => order.Tracking).Returns(tracking);
        var currency = new CurrencyModel { CurrencyValue = culture };
        orderInfo.SetupGet(order => order.StoreInfo).Returns(new StoreInfo(
            Guid.NewGuid(), currency, [currency], culture, "main", true, 0, false));

        var discountAmount = new Mock<ICalculatedPrice>();
        discountAmount.SetupGet(amount => amount.Value).Returns(discount);

        var amount = new Mock<IPrice>();
        amount.SetupGet(price => price.Value).Returns(total);
        amount.SetupGet(price => price.DiscountAmount).Returns(discountAmount.Object);

        var orderLine = new Mock<IOrderLine>();
        orderLine.SetupGet(line => line.Key).Returns(orderLineKey);
        orderLine.SetupGet(line => line.Quantity).Returns(quantity);
        orderLine.SetupGet(line => line.Amount).Returns(amount.Object);

        return AlgoliaEventService.CreateObjectData(orderInfo.Object, orderLine.Object);
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}
