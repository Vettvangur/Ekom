using Ekom.AI.Models;
using Ekom.AI.Services;
using Ekom.Models;
using Ekom.Models.Manager;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Globalization;
using Xunit;

namespace Ekom.AI.Tests;

public sealed class EkomOrdersReadServiceTests
{
    private const string Store = "Main";
    private readonly Mock<IEkomOrdersAuthorization> _authorization = new();
    private readonly Mock<IEkomOrdersRepository> _repository = new(MockBehavior.Strict);
    private readonly EkomAIOptions _options = new() { IncludeActivityLog = true };
    private readonly FixedTime _time = new(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero));

    // Ekom's price totals read settings through its process-wide resolver.
    static EkomOrdersReadServiceTests() => Configuration.Resolver ??= new ServiceCollection()
        .AddSingleton(new Configuration(new ConfigurationBuilder().Build()))
        .BuildServiceProvider();

    public EkomOrdersReadServiceTests()
    {
        _authorization.Setup(x => x.EnsureStoreAccess(It.IsAny<string?>())).Returns((string? store) => store!.Trim());
    }

    private EkomOrdersReadService Service => new(_authorization.Object, _repository.Object, Options.Create(_options), _time);

    private static EkomOrderSearchArgs Search => new(Store, "2026-11-01", "2026-11-27");

    [Fact]
    public async Task DeniedStaffCannotReachAnyRepository()
    {
        _authorization.Setup(x => x.EnsureStoreAccess(It.IsAny<string?>())).Throws(new UnauthorizedAccessException());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Service.SearchAsync(Search));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Service.SearchAsync(new(Store, Identifier: "11921")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Service.GetAsync(new(Store, Guid.NewGuid())));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Service.ActivityAsync(new(Store, Guid.NewGuid())));

        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AccessIsCheckedBeforeArgumentsAreValidated()
    {
        _authorization.Setup(x => x.EnsureStoreAccess(It.IsAny<string?>())).Throws(new UnauthorizedAccessException());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Service.SearchAsync(new(Store, "bad", "worse", Page: 0)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Service.ActivityAsync(new(Store, Guid.NewGuid(), Page: 0)));
    }

    [Theory]
    [InlineData("Other")]
    [InlineData("")]
    public async Task ForeignOrdersAndTheirLogsAreNotExposed(string rowStore)
    {
        var id = Guid.NewGuid();
        _repository.Setup(x => x.GetAsync(id, Store, default)).ReturnsAsync(new OrderData { UniqueId = id, StoreAlias = rowStore });

        Assert.Null(await Service.GetAsync(new(Store, id)));
        Assert.Null(await Service.ActivityAsync(new(Store, id)));

        _repository.Verify(x => x.GetActivityAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ARowWithAnotherIdIsTreatedAsNotFound()
    {
        var id = Guid.NewGuid();
        _repository.Setup(x => x.GetAsync(id, Store, default)).ReturnsAsync(new OrderData { UniqueId = Guid.NewGuid(), StoreAlias = Store });

        Assert.Null(await Service.GetAsync(new(Store, id)));
        Assert.Null(await Service.ActivityAsync(new(Store, id)));
    }

    [Fact]
    public async Task MissingOrEmptyOrderIdDoesNotReadActivity()
    {
        var id = Guid.NewGuid();
        _repository.Setup(x => x.GetAsync(id, Store, default)).ReturnsAsync((OrderData?)null);

        Assert.Null(await Service.GetAsync(new(Store, id)));
        Assert.Null(await Service.ActivityAsync(new(Store, id)));
        Assert.Null(await Service.GetAsync(new(Store)));
        Assert.Null(await Service.ActivityAsync(new(Store)));

        _repository.Verify(x => x.GetAsync(id, Store, default), Times.Exactly(2));
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SearchFailsClosedIncludingCountsIfStoreScopeIsWrong()
    {
        _repository.Setup(x => x.SearchAsync(It.IsAny<OrderSearchQuery>(), default)).ReturnsAsync(new OrderListData(
            [new OrderData { StoreAlias = Store }, new OrderData { StoreAlias = "Other" }], new OrderListDataTotals { Count = 2 }));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Service.SearchAsync(Search));
    }

    [Fact]
    public async Task SearchPassesTheStoreAndFiltersToTheRepository()
    {
        OrderSearchQuery? captured = null;
        _repository.Setup(x => x.SearchAsync(It.IsAny<OrderSearchQuery>(), default))
            .Callback<OrderSearchQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(new OrderListData([], new OrderListDataTotals()));

        await Service.SearchAsync(Search with { Query = " anna ", Sku = " SKU-1 ", Status = "Closed", Page = 3, PageSize = 7 });

        Assert.NotNull(captured);
        Assert.Equal(Store, captured.Store);
        Assert.Equal(new DateTime(2026, 11, 1), captured.Start);
        Assert.Equal(new DateTime(2026, 11, 27), captured.End);
        Assert.Equal("anna", captured.Query);
        Assert.Equal("SKU-1", captured.ProductSku);
        Assert.Equal("Closed", captured.OrderStatus);
        Assert.Equal(3, captured.Page);
        Assert.Equal(7, captured.PageSize);
        Assert.Null(captured.Views);
    }

    [Fact]
    public async Task SearchProjectsOnlyApprovedFieldsAndReportsDateSemantics()
    {
        var args = Search with { Status = "Dispatched" };
        _repository.Setup(x => x.SearchAsync(It.Is<OrderSearchQuery>(q => q.OrderStatus == "Dispatched"), default)).ReturnsAsync(new OrderListData(
            [new OrderData
            {
                StoreAlias = "main", OrderNumber = "123", OrderStatusCol = "Dispatched", OrderInfo = "PRIVATE SNAPSHOT",
                CustomerName = "Anna Private", CustomerEmail = "anna@example.com", CustomerUsername = "anna-user", ShippingCountry = "IS", CustomerId = 77123,
            }],
            new OrderListDataTotals { Count = 42 }));

        var result = await Service.SearchAsync(args);
        var json = System.Text.Json.JsonSerializer.Serialize(result);

        Assert.Equal(42, result.TotalMatches);
        Assert.Equal("PaidDate", result.DateField);
        Assert.Equal("123", Assert.Single(result.Orders).Number);
        Assert.DoesNotContain("PRIVATE SNAPSHOT", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Anna Private", json, StringComparison.Ordinal);
        Assert.DoesNotContain("anna@example.com", json, StringComparison.Ordinal);
        Assert.DoesNotContain("anna-user", json, StringComparison.Ordinal);
        Assert.DoesNotContain("77123", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CustomerContactIsReturnedOnlyWhenEnabled()
    {
        _options.IncludeCustomerContact = true;
        _repository.Setup(x => x.SearchAsync(It.IsAny<OrderSearchQuery>(), default)).ReturnsAsync(new OrderListData(
            [new OrderData { StoreAlias = Store, CustomerName = "Anna", CustomerEmail = "anna@example.com" }], new OrderListDataTotals { Count = 1 }));

        var order = Assert.Single((await Service.SearchAsync(Search)).Orders);

        Assert.Equal("Anna", order.CustomerName);
        Assert.Equal("anna@example.com", order.CustomerEmail);
        Assert.Equal("CreateDate", (await Service.SearchAsync(Search)).DateField);
    }

    [Theory]
    [InlineData("2026-01-01", "2026-11-27", 1, 20)]
    [InlineData("2026-08-26", "2026-11-27", 1, 20)]
    [InlineData("2026-11-27", "2026-11-01", 1, 20)]
    [InlineData("bad", "2026-11-27", 1, 20)]
    [InlineData("2026-11-01", "27/11/2026", 1, 20)]
    [InlineData("2026-11-01", "2026-11-27", 0, 20)]
    [InlineData("2026-11-01", "2026-11-27", 10001, 20)]
    [InlineData("2026-11-01", "2026-11-27", 1, 0)]
    [InlineData("2026-11-01", "2026-11-27", 1, 51)]
    public async Task InvalidSearchNeverQueriesDatabase(string from, string to, int page, int size)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Service.SearchAsync(new(Store, from, to, Page: page, PageSize: size)));

        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InvalidStatusOrOverlongTextNeverQueriesDatabase()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Service.SearchAsync(Search with { Status = "Shipped" }));
        await Assert.ThrowsAsync<ArgumentException>(() => Service.SearchAsync(Search with { Status = "closed" }));
        await Assert.ThrowsAsync<ArgumentException>(() => Service.SearchAsync(Search with { Query = new string('x', 201) }));
        await Assert.ThrowsAsync<ArgumentException>(() => Service.SearchAsync(Search with { Sku = new string('x', 101) }));
        await Assert.ThrowsAsync<ArgumentException>(() => Service.SearchAsync(new(Store, Identifier: new string('1', 201))));

        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TheLongestAllowedRangeIs93DaysCountingBothEnds()
    {
        _repository.Setup(x => x.SearchAsync(It.IsAny<OrderSearchQuery>(), default)).ReturnsAsync(new OrderListData([], new OrderListDataTotals()));

        var result = await Service.SearchAsync(new(Store, "2026-08-28", "2026-11-28"));

        Assert.Equal("2026-08-28", result.From);
        Assert.Equal(92, DateOnly.Parse(result.To!, CultureInfo.InvariantCulture).DayNumber - DateOnly.Parse(result.From!, CultureInfo.InvariantCulture).DayNumber);
    }

    [Theory]
    [InlineData("11921")]
    [InlineData("REF-11921")]
    public async Task IdentifierSearchNeedsNoDatesAndReturnsReference(string identifier)
    {
        _repository.Setup(x => x.FindIdentifierAsync(identifier, Store, 1, 20, default)).ReturnsAsync(new OrderListData(
            [new OrderData { StoreAlias = Store, OrderNumber = "11921", ReferenceId = 11921, CreateDate = new DateTime(2020, 1, 1) }],
            new OrderListDataTotals { Count = 1 }));

        var result = await Service.SearchAsync(new(Store, Identifier: " " + identifier + " "));

        Assert.Equal(11921, Assert.Single(result.Orders).Reference);
        Assert.Equal("None", result.DateField);
        Assert.Null(result.From);
        Assert.Null(result.To);
        _repository.Verify(x => x.SearchAsync(It.IsAny<OrderSearchQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task NumericOrUuidQueryIgnoresDateWindowAndForeignMatchesFailClosed()
    {
        var id = Guid.NewGuid().ToString();
        _repository.Setup(x => x.FindIdentifierAsync("11921", Store, 1, 20, default)).ReturnsAsync(new OrderListData(
            [new OrderData { StoreAlias = "Other" }], new OrderListDataTotals { Count = 1 }));
        _repository.Setup(x => x.FindIdentifierAsync(id, Store, 1, 20, default)).ReturnsAsync(new OrderListData([], new OrderListDataTotals()));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Service.SearchAsync(new(Store, "2026-12-03", "2026-12-03", Query: "11921")));
        Assert.Empty((await Service.SearchAsync(new(Store, Query: id))).Orders);

        _repository.Verify(x => x.SearchAsync(It.IsAny<OrderSearchQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ServerProvidesDefaultDatesAndResolvesToday(bool todayOnly)
    {
        OrderSearchQuery? captured = null;
        _repository.Setup(x => x.SearchAsync(It.IsAny<OrderSearchQuery>(), default))
            .Callback<OrderSearchQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(new OrderListData([], new OrderListDataTotals()));
        var today = new DateTime(2026, 12, 10);

        var result = await Service.SearchAsync(todayOnly ? new(Store, "today", "TODAY") : new(Store));

        Assert.Equal(today, captured!.End);
        Assert.Equal(todayOnly ? today : today.AddDays(-29), captured.Start);
        Assert.Equal("2026-12-10", result.To);
        Assert.Equal(todayOnly ? "2026-12-10" : "2026-11-11", result.From);
    }

    [Fact]
    public async Task SearchNeverReturnsMoreRowsThanThePageSize()
    {
        _repository.Setup(x => x.SearchAsync(It.IsAny<OrderSearchQuery>(), default)).ReturnsAsync(new OrderListData(
            Enumerable.Range(0, 5).Select(_ => new OrderData { StoreAlias = Store }).ToArray(), new OrderListDataTotals { Count = 5 }));

        var result = await Service.SearchAsync(Search with { PageSize = 2 });

        Assert.Equal(2, result.Orders.Count);
        Assert.Equal(5, result.TotalMatches);
    }

    [Fact]
    public async Task ActivityIsPagedNewestFirstWithExplicitTruncation()
    {
        var id = Guid.NewGuid();
        _repository.Setup(x => x.GetAsync(id, Store, default)).ReturnsAsync(new OrderData { UniqueId = id, StoreAlias = "main" });
        _repository.Setup(x => x.GetActivityAsync(id, default)).ReturnsAsync(
        [
            new() { Date = new DateTime(2026, 11, 1), Message = "Old" },
            new() { Date = new DateTime(2026, 11, 2), Message = new string('x', 2100), UserName = new string('u', 300) },
        ]);

        var result = await Service.ActivityAsync(new(Store, id, PageSize: 1));

        Assert.NotNull(result);
        Assert.Equal(2, result.TotalEntries);
        var newest = Assert.Single(result.Entries);
        Assert.True(newest.MessageTruncated);
        Assert.Equal(2000, newest.Message.Length);
        Assert.Equal(200, newest.User.Length);

        var older = await Service.ActivityAsync(new(Store, id, Page: 2, PageSize: 1));

        var oldest = Assert.Single(older!.Entries);
        Assert.Equal("Old", oldest.Message);
        Assert.False(oldest.MessageTruncated);
        _authorization.Verify(x => x.EnsureStoreAccess(Store), Times.Exactly(2));
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(1, 51)]
    public async Task InvalidActivityPagingNeverQueriesDatabase(int page, int size)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Service.ActivityAsync(new(Store, Guid.NewGuid(), page, size)));

        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ActivityIsRefusedBeforeAnyReadWhenNotEnabled()
    {
        _options.IncludeActivityLog = false;

        await Assert.ThrowsAsync<EkomAIFeatureDisabledException>(() => Service.ActivityAsync(new(Store, Guid.NewGuid())));

        _repository.VerifyNoOtherCalls();
        _authorization.Verify(x => x.EnsureStoreAccess(Store), Times.Once);
    }

    [Theory]
    [InlineData("Main", true)]
    [InlineData("Other", false)]
    public async Task DetailsCheckSnapshotStoreAndDoNotExposePrivateData(string snapshotStore, bool expected)
    {
        _options.IncludeCustomerContact = true;
        var id = Guid.NewGuid();
        _repository.Setup(x => x.GetAsync(id, Store, default)).ReturnsAsync(new OrderData
        {
            UniqueId = id, StoreAlias = Store, OrderNumber = "123", OrderStatusCol = "Closed", CustomerName = "Anna",
            OrderInfo = Snapshot(snapshotStore, new JArray()),
        });

        var result = await Service.GetAsync(new(Store, id));
        var json = System.Text.Json.JsonSerializer.Serialize(result);

        Assert.Equal(expected, result is not null);
        Assert.DoesNotContain("PRIVATE", json, StringComparison.Ordinal);
        if (expected)
        {
            Assert.Equal("Anna", result!.Order.CustomerName);
            Assert.Empty(result.Lines);
            Assert.False(result.LinesTruncated);
        }
    }

    [Fact]
    public async Task DetailsWithoutASnapshotAreNotFound()
    {
        var id = Guid.NewGuid();
        _repository.Setup(x => x.GetAsync(id, Store, default)).ReturnsAsync(new OrderData { UniqueId = id, StoreAlias = Store, OrderInfo = "" });

        Assert.Null(await Service.GetAsync(new(Store, id)));
    }

    [Fact]
    public async Task DetailsReadSkuAndTitleFromTheOrderLineAndTruncateLines()
    {
        var id = Guid.NewGuid();
        var lines = new JArray(
            Line("P-1", "Chair", 2m),
            Line("P-2", "Table", 1m, variantSku: "V-2"));
        for (int i = 0; i < 100; i++)
        {
            lines.Add(Line("P-" + (i + 10), "Extra", 1m));
        }
        _repository.Setup(x => x.GetAsync(id, Store, default)).ReturnsAsync(new OrderData
        {
            UniqueId = id, StoreAlias = Store, OrderNumber = "123", OrderStatusCol = "Closed", CustomerName = "Anna Private",
            OrderInfo = Snapshot(Store, lines),
        });

        var result = await Service.GetAsync(new(Store, id));

        Assert.NotNull(result);
        Assert.Equal(102, result.TotalLines);
        Assert.Equal(100, result.Lines.Count);
        Assert.True(result.LinesTruncated);
        Assert.Equal(new EkomOrderLineSummary("P-1", "Chair", 2m, 2000m), result.Lines[0]);
        Assert.Equal("V-2", result.Lines[1].Sku);
        Assert.Equal("Table", result.Lines[1].Title);
        Assert.Null(result.Order.CustomerName);
        var json = System.Text.Json.JsonSerializer.Serialize(result);
        Assert.DoesNotContain("PRIVATE", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Anna Private", json, StringComparison.Ordinal);
    }

    private static string Snapshot(string store, JArray lines) => new JObject
    {
        ["StoreInfo"] = JObject.FromObject(new StoreInfo(Guid.NewGuid(), new CurrencyModel { CurrencyValue = "is-IS" }, [], "is-IS", store, true, 24, false)),
        ["OrderLines"] = lines,
        ["CustomData"] = new JObject { ["paymentToken"] = "PRIVATE TOKEN" },
        ["Giftcards"] = new JArray(new JObject { ["Code"] = "PRIVATE GIFTCARD" }),
        ["CustomerInformation"] = new JObject
        {
            ["Customer"] = new JObject
            {
                ["Properties"] = new JObject { ["customerAddress"] = "PRIVATE STREET 1", ["customerSsn"] = "PRIVATE-SSN" },
            },
        },
    }.ToString(Formatting.None);

    private static JObject Line(string sku, string title, decimal quantity, string? variantSku = null)
    {
        var product = new JObject
        {
            ["Properties"] = new JObject { ["id"] = "1", ["sku"] = sku, ["title"] = title },
            ["Prices"] = "[{\"Currency\":{\"CurrencyValue\":\"is-IS\"},\"OriginalValue\":1000}]",
        };

        if (variantSku != null)
        {
            product["VariantGroups"] = new JArray(new JObject
            {
                ["Properties"] = new JObject { ["id"] = "2", ["title"] = "Sizes" },
                ["Id"] = 2,
                ["Key"] = Guid.NewGuid(),
                ["Title"] = "Sizes",
                ["Variants"] = new JArray(new JObject
                {
                    ["Properties"] = new JObject { ["id"] = "3", ["sku"] = variantSku, ["title"] = "Large" },
                    ["Prices"] = "[{\"Currency\":{\"CurrencyValue\":\"is-IS\"},\"OriginalValue\":1000}]",
                }),
            });
        }

        return new JObject
        {
            ["Key"] = Guid.NewGuid(),
            ["Quantity"] = quantity,
            ["Product"] = product,
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
