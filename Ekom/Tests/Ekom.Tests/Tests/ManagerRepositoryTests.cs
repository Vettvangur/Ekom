using Ekom;
using Ekom.Models;
using Ekom.Models.Manager;
using Ekom.Models.Payments;
using Ekom.Models.Shipments;
using Ekom.Repositories;
using Ekom.Services;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Xunit;

namespace Ekom.Tests.Tests;

public class ManagerRepositoryTests
{
    [Theory]
    [InlineData("AllOrders", 3)]
    [InlineData("", 3)]
    [InlineData("states:;;", 3)]
    [InlineData("states:;Pending;", 3)]
    [InlineData("states:Draft;;", 3)]
    [InlineData("states:Draft,Open;;", 5)]
    [InlineData("states:Cancelled;;", 2)]
    [InlineData("states:Cancelled;Pending;", 2)]
    [InlineData("states:Open,Closed,Cancelled;;", 5)]
    [InlineData("states:Draft,Open,Closed,Cancelled;;", 8)]
    [InlineData("states:Open;;Unfulfilled,Picking,Picked,Packed,PartiallyFulfilled", 2)]
    [InlineData("states:Open;Pending,Authorized,PartiallyPaid,Failed;", 2)]
    public async Task DraftsAndCancelledOrdersAreOptInForListsTotalsExportsAndCharts(string filter, int expected)
    {
        using var f = new OrderDatabase();
        foreach (var state in new[] {
            ("Incomplete", (string?)null), ("3", null), ("Pending", "Draft"),
            // Cancelled both ways: by the legacy status alone, and by the order state over an older legacy status.
            ("Pending", null), ("Closed", null), ("Cancelled", null), ("ReadyForDispatch", "Cancelled"), ("Incomplete", "Open") })
        {
            var id = f.Add(null, Guid.Empty, 10m);
            f.SetState(id, state.Item1, state.Item2);
        }
        var result = await f.Repository.SearchOrdersAsync(f.Date, f.Date, "", "main", filter,
            "", "", "", "", "", "", "", "", "1", "2", currency: "USD");
        Assert.Equal(expected, result.Count);
        Assert.Equal(2, result.Orders.Count());
        Assert.Equal((expected + 1) / 2, result.TotalPages);
        var export = await f.Repository.GetOrdersForExportAsync(f.Date, f.Date, "", "main", filter,
            "", "", "", "", "", "", "", "", false, currency: "USD");
        Assert.Equal(expected, export.Count);
        Assert.Equal(expected * 10m, export.Sum(order => order.TotalAmount));
        Assert.All(result.Orders, order => Assert.Contains(export, exported => exported.UniqueId == order.UniqueId));
        Assert.Equal(string.Format(CultureInfo.GetCultureInfo("en-US"), "{0:C}", expected * 10m), result.GrandTotal);
        var chart = Assert.Single(await f.Repository.GetChartAggregatesAsync(f.Date, f.Date, "main", filter, currency: "USD"));
        Assert.Equal(expected, chart.Orders);
        Assert.Equal(expected * 10m, chart.Revenue);
    }

    [Theory]
    [InlineData("AllOrders", 2, 40, 20)]
    [InlineData("", 2, 40, 20)]
    [InlineData("states:;Pending;", 2, 40, 20)]
    [InlineData("states:Cancelled;;", 2, 3000, 1500)]
    [InlineData("states:Open,Closed,Cancelled;;", 4, 3040, 760)]
    [InlineData("states:Draft,Open,Closed,Cancelled;;", 4, 3040, 760)]
    public async Task CancelledOrdersCountTowardsTheAmountsOnlyWhenAskedFor(string filter, int count, int total, int average)
    {
        using var f = new OrderDatabase();
        // Cancelled both ways: by the order state, and by the legacy status of an order that predates the states.
        foreach (var order in new[] {
            (10m, "Pending", (string?)null), (30m, "Closed", null), (1000m, "ReadyForDispatch", "Cancelled"), (2000m, "Cancelled", null) })
        {
            f.SetState(f.Add(null, Guid.Empty, order.Item1), order.Item2, order.Item3);
        }
        var usd = CultureInfo.GetCultureInfo("en-US");

        var result = await f.Repository.SearchOrdersAsync(f.Date, f.Date, "", "main", filter,
            "", "", "", "", "", "", "", "", "1", "20", currency: "USD");

        Assert.Equal(count, result.Count);
        Assert.Equal(count, result.Orders.Count());
        Assert.Equal(string.Format(usd, "{0:C}", total), result.GrandTotal);
        Assert.Equal(string.Format(usd, "{0:C}", average), result.AverageAmount);
        var export = await f.Repository.GetOrdersForExportAsync(f.Date, f.Date, "", "main", filter,
            "", "", "", "", "", "", "", "", false, currency: "USD");
        Assert.Equal(total, export.Sum(order => order.TotalAmount));
        var chart = Assert.Single(await f.Repository.GetChartAggregatesAsync(f.Date, f.Date, "main", filter, currency: "USD"));
        Assert.Equal(count, chart.Orders);
        Assert.Equal(total, chart.Revenue);
        // A view has a key, so the list without a status is counted as "All orders".
        var counts = await f.Repository.GetOrderViewCountsAsync(f.Date, f.Date, "", "main", new[] { filter.Length == 0 ? "AllOrders" : filter },
            "", "", "", "", "", "", "", "", currency: "USD");
        Assert.Equal(count, counts.Sum(view => view.Count));
        var sold = await f.Repository.MostSoldProductsPaged(f.Date, f.Date, "main", filter, 1, 20, currency: "USD");
        Assert.Equal(count * 2m, sold.Products.Sum(product => product.ProductCount));
    }

    [Fact]
    public async Task PaymentFiltersSeparateUnmigratedIncompleteAndWaitingForPayment()
    {
        using var f = new OrderDatabase();
        foreach (var legacy in new[] { "Incomplete", "3", "WaitingForPayment", "9" })
        {
            var id = f.Add(null, Guid.Empty, 10m);
            f.SetState(id, legacy, null, null);
        }
        foreach (var payment in new[] { "NotStarted", "Pending" })
        {
            var result = await f.Repository.SearchOrdersAsync(f.Date, f.Date, "", "main", $"states:Draft;{payment};",
                "", "", "", "", "", "", "", "", "1", "10", currency: "USD");
            Assert.Equal(2, result.Count);
            Assert.All(result.Orders, order => Assert.Equal(payment, order.Status.PaymentStatus.ToString()));
        }
    }

    [Fact]
    public async Task ViewCountsMatchSearchingEachViewSeparately()
    {
        using var f = new OrderDatabase();
        foreach (var state in new[] {
            ("Incomplete", (string?)null), ("3", null), ("Pending", "Draft"),
            ("Pending", null), ("Closed", null), ("Cancelled", null), ("ReadyForDispatch", "Cancelled"), ("Incomplete", "Open"), ("ReadyForDispatch", null) })
        {
            var id = f.Add(null, Guid.Empty, 10m);
            f.SetState(id, state.Item1, state.Item2);
        }
        string[] views =
        {
            "AllOrders", "NeedsReview", "states:Open;;Unfulfilled,Picking,Picked,Packed,PartiallyFulfilled",
            "states:Open;Pending,Authorized,PartiallyPaid,Failed;", "states:Open;;", "states:Closed;;",
            "states:Cancelled;;", "states:Draft;;", "states:Draft,Open,Closed,Cancelled;;",
            "CompletedOrders", "Pending", "ReadyForDispatch",
        };

        var counts = await f.Repository.GetOrderViewCountsAsync(f.Date, f.Date, "", "main",
            views.Append("AllOrders").Append("Pending' OR 1 = 1 --").ToArray(), "", "", "", "", "", "", "", "", currency: "USD");

        Assert.Equal(views, counts.Select(count => count.View));
        foreach (var count in counts)
        {
            var search = await f.Repository.SearchOrdersAsync(f.Date, f.Date, "", "main", count.View,
                "", "", "", "", "", "", "", "", "1", "1", currency: "USD");
            Assert.Equal(search.Count, count.Count);
            // Asking for the views with the search returns the same counts and leaves its totals unchanged.
            var folded = await f.Repository.SearchOrdersAsync(f.Date, f.Date, "", "main", count.View,
                "", "", "", "", "", "", "", "", "1", "1", currency: "USD", views: views);
            Assert.Equal(counts.Select(x => (x.View, x.Count)), folded.ViewCounts!.Select(x => (x.View, x.Count)));
            Assert.Equal((search.Count, search.GrandTotal, search.AverageAmount), (folded.Count, folded.GrandTotal, folded.AverageAmount));
            Assert.Null(search.ViewCounts);
        }
        Assert.Contains(counts, count => count.Count > 0);
        // Drafts and cancelled orders are counted by their own views and by the filter's "All", and not by "All orders".
        int Count(string view) => counts.Single(count => count.View == view).Count;
        Assert.True(Count("states:Draft;;") > 0);
        Assert.Equal(2, Count("states:Cancelled;;"));
        Assert.Equal(Count("states:Open;;") + Count("states:Closed;;"), Count("AllOrders"));
        Assert.Equal(Count("AllOrders") + Count("states:Draft;;") + Count("states:Cancelled;;"), Count("states:Draft,Open,Closed,Cancelled;;"));
        Assert.Empty(await f.Repository.GetOrderViewCountsAsync(f.Date, f.Date, "", "main", Array.Empty<string>(), "", "", "", "", "", "", "", ""));
        Assert.All(await f.Repository.GetOrderViewCountsAsync(f.Date.AddYears(1), f.Date.AddYears(1), "", "main", views, "", "", "", "", "", "", "", ""),
            count => Assert.Equal(0, count.Count));
    }

    [Fact]
    public async Task StatusCountsAreTheOrdersEachPaymentAndFulfillmentFilterWouldList()
    {
        using var f = new OrderDatabase();
        var reviewed = new List<Guid>();
        foreach (var order in new[] {
            ("Pending", (string?)"Open", (string?)"Paid", (string?)"Unfulfilled", false), ("Pending", "Open", "Paid", "Picking", true),
            ("Pending", "Open", "Authorized", "Unfulfilled", false), ("Closed", "Closed", "Paid", "Fulfilled", false),
            ("Incomplete", "Draft", "NotStarted", "Unfulfilled", true),
            // Predates the states: its legacy status makes it an open, paid and unfulfilled order.
            ("ReadyForDispatch", null, null, null, false) })
        {
            var id = f.Add(null, Guid.Empty, 10m);
            f.SetState(id, order.Item1, order.Item2, order.Item3, order.Item4);
            if (order.Item5) { f.AddReview(id); reviewed.Add(id); }
        }
        Task<OrderListData> Search(string status, bool counts = true) => f.Repository.SearchOrdersAsync(new OrderSearchQuery
        {
            Start = f.Date, End = f.Date, Store = "main", Currency = "USD", OrderStatus = status, StatusCounts = counts, PageSize = 20,
        });
        static Dictionary<string, int> Listed(IReadOnlyList<OrderStatusCount>? counts) => counts!.Where(x => x.Count > 0).ToDictionary(x => x.Status, x => x.Count);

        var open = await Search("states:Open;;");
        Assert.Equal(4, open.Count);
        Assert.Equal(new Dictionary<string, int> { ["Authorized"] = 1, ["Paid"] = 3 }, Listed(open.PaymentCounts));
        Assert.Equal(new Dictionary<string, int> { ["Unfulfilled"] = 3, ["Picking"] = 1 }, Listed(open.FulfillmentCounts));
        // Every status is counted, also the ones no order has.
        Assert.Equal(Enum.GetNames<Ekom.Models.Orders.PaymentStatus>(), open.PaymentCounts!.Select(x => x.Status));
        Assert.Equal(Enum.GetNames<Ekom.Models.Orders.FulfillmentStatus>(), open.FulfillmentCounts!.Select(x => x.Status));

        // A column's own selection does not narrow its counts; the other column's does.
        var paid = await Search("states:Open;Paid;");
        Assert.Equal(3, paid.Count);
        Assert.Equal(Listed(open.PaymentCounts), Listed(paid.PaymentCounts));
        Assert.Equal(new Dictionary<string, int> { ["Unfulfilled"] = 2, ["Picking"] = 1 }, Listed(paid.FulfillmentCounts));

        // Each count is what selecting that status alone in its column lists, in every view and in a search of all statuses.
        foreach (string order in new[] { "states:Open", "states:Open,Closed", "states:Draft,Open,Closed,Cancelled", "NeedsReview" })
        {
            foreach (var (payment, fulfillment) in new[] { ("", ""), ("Paid", ""), ("", "Unfulfilled,Picking"), ("Paid,Authorized", "Picking") })
            {
                var result = await Search($"{order};{payment};{fulfillment}");
                foreach (var count in result.PaymentCounts!) Assert.Equal((await Search($"{order};{count.Status};{fulfillment}", false)).Count, count.Count);
                foreach (var count in result.FulfillmentCounts!) Assert.Equal((await Search($"{order};{payment};{count.Status}", false)).Count, count.Count);
            }
        }

        // The orders that need review, whatever their status, narrowed like any other view.
        var review = await Search("NeedsReview");
        Assert.Equal(reviewed.Order(), review.Orders.Select(x => x.UniqueId).Order());
        Assert.Equal(new Dictionary<string, int> { ["Paid"] = 1, ["NotStarted"] = 1 }, Listed(review.PaymentCounts));
        Assert.Equal(reviewed[0], Assert.Single((await Search("NeedsReview;Paid;")).Orders).UniqueId);
        Assert.Equal(0, (await Search("NeedsReview;Paid;Fulfilled")).Count);
        Assert.Equal(0, (await Search("NeedsReview;Paid' OR 1 = 1 --;")).Count);
        Assert.Equal(reviewed[0], Assert.Single(await f.Repository.GetOrdersForExportAsync(f.Date, f.Date, "", "main", "NeedsReview;Paid;",
            "", "", "", "", "", "", "", "", false, currency: "USD")).UniqueId);
        var views = await f.Repository.GetOrderViewCountsAsync(f.Date, f.Date, "", "main", new[] { "NeedsReview", "NeedsReview;Paid;" },
            "", "", "", "", "", "", "", "", currency: "USD");
        Assert.Equal(new[] { 2, 1 }, views.Select(x => x.Count));

        // Counted only when asked for, and only for a filter on the three statuses.
        Assert.Null((await Search("states:Open;;", false)).PaymentCounts);
        Assert.Null((await Search("ReadyForDispatch")).PaymentCounts);
        Assert.Null((await Search("ReadyForDispatch")).FulfillmentCounts);
    }

    [Fact]
    public void SqlServerSearchCollectsOnlyTheColumnsNeededForPagingAndCounts()
    {
        var repository = CreateRepository(sqlite: false);
        string sql = repository.CollectOrderMatchesSql("CreateDate >= @startDate", " AND StoreAlias = @store AND CustomerName LIKE @query");

        Assert.Contains("INTO #EkomOrderMatches FROM EkomOrders WHERE (CreateDate >= @startDate) AND StoreAlias = @store AND CustomerName LIKE @query", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("OrderInfo", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("SELECT *", sql, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TextSearchPagesDistinctMatchesAndKeepsTotalsPastTheLastPage()
    {
        using var f = new OrderDatabase();
        var first = f.Add("Sale", Guid.Empty, 10m, orderNumber: "IS-123-1");
        var second = f.Add("Sale", Guid.Empty, 30m, orderNumber: "IS-123-2");
        f.Add("Other", Guid.Empty, 70m, orderNumber: "IS-123-3");
        f.Add("Sale", Guid.Empty, 100m, orderNumber: "IS-456");
        f.AddReview(second);
        f.AddShipment(second, "IS-123", "carrier-123");

        Task<OrderListData> Search(int page, string query = "IS-123") =>
            f.Repository.SearchOrdersAsync(new OrderSearchQuery
            {
                Start = f.Date,
                End = f.Date,
                Store = "main",
                OrderStatus = "states:Draft,Open,Closed,Cancelled;;",
                Query = query,
                CouponCode = "sale",
                Views = new[] { "AllOrders", "NeedsReview" },
                StatusCounts = true,
                Page = page,
                PageSize = 1,
            });

        var newest = await Search(1);
        Assert.Equal(2, newest.Count);
        Assert.Equal(2, newest.TotalPages);
        Assert.Equal(new[] { 2, 1 }, newest.ViewCounts!.Select(x => x.Count));
        Assert.Equal(2, newest.PaymentCounts!.Single(x => x.Status == "Pending").Count);
        Assert.Equal(2, newest.FulfillmentCounts!.Single(x => x.Status == "Unfulfilled").Count);
        Assert.Equal(second, Assert.Single(newest.Orders).UniqueId);
        Assert.True(Assert.IsType<OrderListItem>(newest.Orders.Single()).NeedsReview);
        Assert.Equal(40m.ToString("C", CultureInfo.GetCultureInfo("en-US")), newest.GrandTotal);
        Assert.Equal(20m.ToString("C", CultureInfo.GetCultureInfo("en-US")), newest.AverageAmount);
        Assert.Equal(first, Assert.Single((await Search(2)).Orders).UniqueId);

        var beyond = await Search(3);
        Assert.Empty(beyond.Orders);
        Assert.Equal(2, beyond.Count);
        Assert.Empty((await Search(1, "carrier-12")).Orders);
        Assert.Equal(second, Assert.Single((await Search(1, "carrier-123")).Orders).UniqueId);

        var counts = await f.Repository.GetOrderViewCountsAsync(f.Date, f.Date, "IS-123", "main",
            new[] { "AllOrders", "NeedsReview" }, "", "", "", "", "", "", "", "", couponCode: "sale");
        Assert.Equal(new[] { 2, 1 }, counts.Select(x => x.Count));
    }

    [Fact]
    public async Task CurrencySelectionScopesOrdersExportAndCharts()
    {
        using var f = new OrderDatabase();
        f.AddChartOrders("ReadyForDispatch", dropOrderInfo: false);
        var start = new DateTime(2026, 1, 1);
        var end = start.AddMonths(1);
        var orders = await f.Repository.SearchOrdersAsync(start, end, "", "main", "AllOrders", "", "", "", "", "", "", "", "", "1", "20", currency: "USD");
        Assert.Single(orders.Orders);
        Assert.DoesNotContain("Mixed", orders.GrandTotal, StringComparison.Ordinal);
        var export = await f.Repository.GetOrdersForExportAsync(start, end, "", "main", "AllOrders", "", "", "", "", "", "", "", "", false, currency: "USD");
        Assert.Single(export);
        Assert.Equal(orders.Orders.Single().UniqueId, export.Single().UniqueId);
        var chart = await f.Repository.GetChartAggregatesAsync(start, end, "main", "AllOrders", currency: "USD");
        Assert.Equal(1, Assert.Single(chart).Orders);
        Assert.Empty(await f.Repository.GetChartAggregatesAsync(start, end, "main", "AllOrders", currency: "USD' OR 1=1 --"));
        // Without a selected currency the totals say so, whether or not the view counts ride along.
        foreach (string[]? views in new[] { null, new[] { "NeedsReview", "states:Open;;" } })
        {
            var mixed = await f.Repository.SearchOrdersAsync(start, end, "", "main", "AllOrders", "", "", "", "", "", "", "", "", "1", "20", views: views);
            Assert.True(mixed.Orders.Count() > 1);
            Assert.Equal("Mixed currencies", mixed.GrandTotal);
            var single = await f.Repository.SearchOrdersAsync(start, end, "", "main", "AllOrders", "", "", "", "", "", "", "", "", "1", "20", currency: "USD", views: views);
            Assert.DoesNotContain("Mixed", single.GrandTotal, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("AllOrders", 15)]
    [InlineData("CompletedOrders", 15)]
    [InlineData("ReadyForDispatch", 16)]
    [InlineData("Dispatched", 16)]
    public async Task ChartsUseFilterDateWithoutReadingOrderInfo(string status, int expectedDay)
    {
        using var fixture = new OrderDatabase();
        fixture.AddChartOrders(status == "Dispatched" ? status : "ReadyForDispatch");
        var date = new DateTime(2026, 1, expectedDay);
        var rows = await fixture.Repository.GetChartAggregatesAsync(date, date, "main", status);
        var row = Assert.Single(rows);
        Assert.Equal(date, row.BucketDate);
        Assert.Equal(2, row.Orders);
        Assert.Equal(300m, row.Revenue);
        Assert.Equal(2, row.CurrencyCount);
        var chart = Ekom.Controllers.EkomManagerController.BuildChartData(date.AddDays(-1), date.AddDays(1), status, rows);
        Assert.Equal(3, chart.OrdersChart.Points.Count());
        Assert.Equal(0m, chart.OrdersChart.Points.ElementAt(0).y);
        Assert.Null(chart.AvarageChart.Points.ElementAt(0).y);
        Assert.Equal(150m, chart.AvarageChart.Points.ElementAt(1).y);
        Assert.Equal(0m, chart.RevenueChart.Points.ElementAt(2).y);
        Assert.True(chart.MixedCurrencies);
    }

    [Fact]
    public void GenerateWhereClause_IncludesUniqueIdForFullGuidQuery()
    {
        var repository = CreateRepository();
        string query = Guid.NewGuid().ToString();

        string whereClause = GenerateWhereClause(repository, query);

        Assert.Contains("UniqueId = @queryUniqueId", whereClause, StringComparison.Ordinal);
    }

    [Fact]
    public void GenerateWhereClause_DoesNotIncludeUniqueIdForPartialGuidQuery()
    {
        var repository = CreateRepository();

        string whereClause = GenerateWhereClause(repository, "abc123");

        Assert.DoesNotContain("UniqueId = @queryUniqueId", whereClause, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GenerateWhereClause_UsesParameterizedOrderLevelCouponAndShippingProvider(bool sqlite)
    {
        var repository = CreateRepository(sqlite);
        string shippingProvider = Guid.NewGuid().ToString();
        const string couponCode = " SAVE%' OR 1=1 -- ";

        string whereClause = GenerateWhereClause(repository, string.Empty, couponCode, shippingProvider);

        Assert.Contains(sqlite
            ? "json_extract(OrderInfo, '$.Coupon') COLLATE Ekom_ManagerCoupon_OrdinalIgnoreCase = @couponCode"
            : "LOWER(JSON_VALUE(OrderInfo, '$.Coupon')) = LOWER(@couponCode)", whereClause, StringComparison.Ordinal);
        Assert.Contains(sqlite
            ? "json_extract(OrderInfo, '$.ShippingProvider.Key') = @shippingProvider"
            : "JSON_VALUE(OrderInfo, '$.ShippingProvider.Key') = @shippingProvider", whereClause, StringComparison.Ordinal);
        Assert.DoesNotContain(couponCode, whereClause, StringComparison.Ordinal);
        Assert.DoesNotContain(shippingProvider, whereClause, StringComparison.Ordinal);
        Assert.DoesNotContain("OrderLines", whereClause, StringComparison.Ordinal);
        Assert.DoesNotContain("LIKE", whereClause, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, null, null)]
    [InlineData(false, null, null)]
    [InlineData(true, "", "")]
    [InlineData(false, "", "")]
    [InlineData(true, " \t ", "not-a-guid")]
    [InlineData(false, " \t ", "not-a-guid")]
    public void GenerateWhereClause_IgnoresBlankCouponAndInvalidShippingProvider(bool sqlite, string? couponCode, string? shippingProvider)
    {
        string whereClause = GenerateWhereClause(CreateRepository(sqlite), string.Empty, couponCode, shippingProvider);

        Assert.DoesNotContain("@couponCode", whereClause, StringComparison.Ordinal);
        Assert.DoesNotContain("@shippingProvider", whereClause, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GenerateWhereClause_UsesParameterizedExactGiftcardCode(bool sqlite)
    {
        const string giftcardCode = " GIFT%_' OR 1=1 -- ";

        string whereClause = GenerateWhereClause(CreateRepository(sqlite), string.Empty, giftcardCode: giftcardCode);

        Assert.Contains(sqlite
            ? "EXISTS (SELECT 1 FROM json_each(OrderInfo, '$.Giftcards') AS giftcards WHERE lower(json_extract(giftcards.value, '$.Code')) = lower(@giftcardCode))"
            : "EXISTS (SELECT 1 FROM OPENJSON(OrderInfo, '$.Giftcards') WITH (Code nvarchar(max) '$.Code') AS giftcards WHERE LOWER(giftcards.Code) = LOWER(@giftcardCode))",
            whereClause, StringComparison.Ordinal);
        Assert.DoesNotContain(giftcardCode, whereClause, StringComparison.Ordinal);
        Assert.DoesNotContain("LIKE", whereClause, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, null)]
    [InlineData(true, "")]
    [InlineData(false, "")]
    [InlineData(true, " \t ")]
    [InlineData(false, " \t ")]
    public void GenerateWhereClause_IgnoresBlankGiftcardCode(bool sqlite, string? giftcardCode)
    {
        string whereClause = GenerateWhereClause(CreateRepository(sqlite), string.Empty, giftcardCode: giftcardCode);

        Assert.DoesNotContain("@giftcardCode", whereClause, StringComparison.Ordinal);
        Assert.DoesNotContain("Giftcards", whereClause, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GenerateWhereClause_CombinesNewAndExistingFilters(bool sqlite)
    {
        string whereClause = GenerateWhereClause(CreateRepository(sqlite), "customer", "SAVE", Guid.NewGuid().ToString(),
            paymentProvider: Guid.NewGuid().ToString(), productSku: "SKU", trackingSource: "newsletter", giftcardCode: "GIFT");

        Assert.Contains("@query", whereClause, StringComparison.Ordinal);
        Assert.Contains("@paymentProvider", whereClause, StringComparison.Ordinal);
        Assert.Contains("@productSku", whereClause, StringComparison.Ordinal);
        Assert.Contains("@trackingSource", whereClause, StringComparison.Ordinal);
        Assert.Contains("@couponCode", whereClause, StringComparison.Ordinal);
        Assert.Contains("@shippingProvider", whereClause, StringComparison.Ordinal);
        Assert.Contains("@giftcardCode", whereClause, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SearchAndExport_FilterGiftcardsOncePerOrderWithConsistentTotals()
    {
        using var database = new OrderDatabase();
        Guid shippingProvider = Guid.NewGuid();
        Guid paymentProvider = Guid.NewGuid();
        Guid first = database.Add("SAVE", shippingProvider, 10m, paymentProvider: paymentProvider,
            giftcardCodes: new[] { "other", "Gift123", "GIFT123" });
        Guid second = database.Add("SAVE", shippingProvider, 30m, paymentProvider: paymentProvider,
            giftcardCodes: new[] { "gift123" });
        database.Add("SAVE", shippingProvider, 100m, giftcardCodes: new[] { "Gift123-extra" });
        database.Add("SAVE", shippingProvider, 200m, giftcardCodes: Array.Empty<string>());
        database.Add("Gift123", shippingProvider, 300m);
        database.Add("SAVE", Guid.NewGuid(), 400m, giftcardCodes: new[] { "Gift123" });

        OrderListData giftcardOnly = await SearchAsync(database.Repository, null, null, giftcardCode: " gift123 ");
        Assert.Equal(3, giftcardOnly.Count);

        OrderListData results = await SearchAsync(database.Repository, " save ", shippingProvider.ToString(), "1",
            giftcardCode: " gift123 ");

        Assert.Equal(second, Assert.Single(results.Orders).UniqueId);
        Assert.Equal(2, results.Count);
        Assert.Equal(2, results.TotalPages);
        Assert.Equal(40m.ToString("C", CultureInfo.GetCultureInfo("en-US")), results.GrandTotal);
        Assert.Equal(20m.ToString("C", CultureInfo.GetCultureInfo("en-US")), results.AverageAmount);

        OrderListData combined = await SearchAsync(database.Repository, " save ", shippingProvider.ToString(), "30",
            paymentProvider.ToString(), " sku ", " EMAIL ", giftcardCode: " gift123 ");
        Assert.Equal(2, combined.Count);
        Assert.Equal(new[] { second, first }, combined.Orders.Select(x => x.UniqueId));

        foreach (bool includeOrderInfo in new[] { false, true })
        {
            List<OrderData> export = await database.Repository.GetOrdersForExportAsync(database.Date, database.Date, "", "main", "AllOrders",
                paymentProvider.ToString(), " sku ", " EMAIL ", "", "", "", "", "", includeOrderInfo,
                couponCode: " save ", shippingProvider: shippingProvider.ToString(), giftcardCode: " gift123 ");

            Assert.Equal(new[] { second, first }, export.Select(x => x.UniqueId));
            Assert.All(export, x => Assert.Equal(includeOrderInfo, !string.IsNullOrEmpty(x.OrderInfo)));
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public async Task SearchAndExport_IgnoreBlankGiftcardCode(string? giftcardCode)
    {
        using var database = new OrderDatabase();
        database.Add(null, Guid.NewGuid(), 10m, giftcardCodes: new[] { "GIFT" });
        database.Add(null, Guid.NewGuid(), 20m);
        database.Add(null, Guid.NewGuid(), 30m, giftcardCodes: Array.Empty<string>());

        OrderListData results = await SearchAsync(database.Repository, null, null, giftcardCode: giftcardCode);
        Assert.Equal(3, results.Count);
        Assert.Equal(3, results.Orders.Count());

        List<OrderData> export = await database.Repository.GetOrdersForExportAsync(database.Date, database.Date, "", "main", "AllOrders",
            "", "", "", "", "", "", "", "", false, giftcardCode: giftcardCode);
        Assert.Equal(3, export.Count);
    }

    [Theory]
    [InlineData(" gift%_' or 1=1 -- ", true)]
    [InlineData("missing", false)]
    [InlineData("gift", false)]
    public async Task SearchAndExport_MatchGiftcardCodeLiterally(string giftcardCode, bool matches)
    {
        using var database = new OrderDatabase();
        Guid literal = database.Add(null, Guid.NewGuid(), 10m, giftcardCodes: new[] { "GIFT%_' OR 1=1 --" });
        database.Add(null, Guid.NewGuid(), 20m, giftcardCodes: new[] { "GIFTanything" });
        database.Add(null, Guid.NewGuid(), 30m);

        OrderListData results = await SearchAsync(database.Repository, null, null, giftcardCode: giftcardCode);
        List<OrderData> export = await database.Repository.GetOrdersForExportAsync(database.Date, database.Date, "", "main", "AllOrders",
            "", "", "", "", "", "", "", "", false, giftcardCode: giftcardCode);

        Assert.Equal(matches ? 1 : 0, results.Count);
        if (matches)
        {
            Assert.Equal(literal, Assert.Single(results.Orders).UniqueId);
            Assert.Equal(literal, Assert.Single(export).UniqueId);
        }
        else
        {
            Assert.Empty(results.Orders);
            Assert.Empty(export);
        }
    }

    [Fact]
    public async Task SearchAndExport_FilterOrderCouponAndShippingWithConsistentTotals()
    {
        using var database = new OrderDatabase();
        Guid shippingProvider = Guid.NewGuid();
        Guid paymentProvider = Guid.NewGuid();
        Guid first = database.Add("Save10", shippingProvider, 10m, paymentProvider: paymentProvider);
        Guid second = database.Add("SAVE10", shippingProvider, 30m, paymentProvider: paymentProvider);
        database.Add(null, shippingProvider, 100m, lineCoupon: "Save10", paymentProvider: paymentProvider);
        database.Add("Save10-extra", shippingProvider, 200m, paymentProvider: paymentProvider);
        database.Add("Save10", Guid.NewGuid(), 300m, paymentProvider: paymentProvider);
        database.Add("Other", shippingProvider, 400m, paymentProvider: paymentProvider);

        string providerFilter = $" {shippingProvider.ToString().ToUpperInvariant()} ";
        OrderListData couponOnly = await SearchAsync(database.Repository, " save10 ", null);
        Assert.Equal(3, couponOnly.Count);
        OrderListData shippingOnly = await SearchAsync(database.Repository, null, providerFilter);
        Assert.Equal(5, shippingOnly.Count);

        OrderListData results = await SearchAsync(database.Repository, " save10 ", providerFilter, "1");

        Assert.Equal(second, Assert.Single(results.Orders).UniqueId);
        Assert.Equal(2, results.Count);
        Assert.Equal(2, results.TotalPages);
        Assert.Equal(40m.ToString("C", CultureInfo.GetCultureInfo("en-US")), results.GrandTotal);
        Assert.Equal(20m.ToString("C", CultureInfo.GetCultureInfo("en-US")), results.AverageAmount);

        OrderListData combined = await SearchAsync(database.Repository, " save10 ", providerFilter, "30", paymentProvider.ToString(), " sku ", " EMAIL ");
        Assert.Equal(2, combined.Count);
        Assert.Equal(new[] { second, first }, combined.Orders.Select(x => x.UniqueId));

        foreach (bool includeOrderInfo in new[] { false, true })
        {
            List<OrderData> export = await database.Repository.GetOrdersForExportAsync(database.Date, database.Date, string.Empty,
                "main", "AllOrders", paymentProvider.ToString(), " sku ", " EMAIL ", "", "", "", "", "", includeOrderInfo,
                couponCode: " save10 ", shippingProvider: providerFilter);

            Assert.Equal(new[] { second, first }, export.Select(x => x.UniqueId));
            Assert.All(export, x => Assert.Equal(includeOrderInfo, !string.IsNullOrEmpty(x.OrderInfo)));
        }
    }

    [Fact]
    public async Task SearchAndExport_IgnoreBlankFiltersAndMatchCouponLiterally()
    {
        using var database = new OrderDatabase();
        Guid provider = Guid.NewGuid();
        Guid literal = database.Add("SAVE%_'", provider, 10m);
        database.Add("SAVEanything", provider, 20m);
        database.Add(null, provider, 30m, lineCoupon: "SAVE%_'");

        OrderListData blank = await SearchAsync(database.Repository, " \t ", "invalid");
        Assert.Equal(3, blank.Count);
        Assert.Equal(3, blank.Orders.Count());

        OrderListData exact = await SearchAsync(database.Repository, " save%_' ", null);
        Assert.Equal(literal, Assert.Single(exact.Orders).UniqueId);
        Assert.Equal(1, exact.Count);

        List<OrderData> exactExport = await database.Repository.GetOrdersForExportAsync(database.Date, database.Date, "", "main", "AllOrders",
            "", "", "", "", "", "", "", "", false, couponCode: " save%_' ");
        Assert.Equal(literal, Assert.Single(exactExport).UniqueId);

        List<OrderData> export = await database.Repository.GetOrdersForExportAsync(database.Date, database.Date, "", "main", "AllOrders",
            "", "", "", "", "", "", "", "", false, couponCode: " \t ", shippingProvider: "invalid");
        Assert.Equal(3, export.Count);

        OrderListData missing = await SearchAsync(database.Repository, "missing", provider.ToString());
        Assert.Empty(missing.Orders);
        Assert.Equal(0, missing.Count);
    }

    [Fact]
    public async Task SearchAndExport_MatchUnicodeCouponCaseWithConsistentTotals()
    {
        using var database = new OrderDatabase();
        Guid provider = Guid.NewGuid();
        Guid first = database.Add("SUMAR\u00c1", provider, 10m);
        Guid second = database.Add("sumar\u00e1", provider, 30m);
        database.Add("SUMARA", provider, 100m);
        database.Add("SUMAR\u00c1-extra", provider, 200m);
        database.Add(null, provider, 300m, lineCoupon: "SUMAR\u00c1");
        database.Add("SUMAR\u00c1", Guid.NewGuid(), 400m);

        OrderListData results = await SearchAsync(database.Repository, " sumar\u00e1 ", provider.ToString(), "1");

        Assert.Equal(second, Assert.Single(results.Orders).UniqueId);
        Assert.Equal(2, results.Count);
        Assert.Equal(2, results.TotalPages);
        Assert.Equal(40m.ToString("C", CultureInfo.GetCultureInfo("en-US")), results.GrandTotal);
        Assert.Equal(20m.ToString("C", CultureInfo.GetCultureInfo("en-US")), results.AverageAmount);

        foreach (bool includeOrderInfo in new[] { false, true })
        {
            List<OrderData> export = await database.Repository.GetOrdersForExportAsync(database.Date, database.Date, "", "main", "AllOrders",
                "", "", "", "", "", "", "", "", includeOrderInfo, couponCode: " sumar\u00e1 ", shippingProvider: provider.ToString());
            Assert.Equal(new[] { second, first }, export.Select(x => x.UniqueId));
        }
    }

    [Fact]
    public async Task CouponCollation_IsRegisteredOnAsyncAndSyncReconnectsWithoutOverridingBuiltIns()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:umbracoDbDSN"] = "Data Source=:memory:;Pooling=False",
            ["ConnectionStrings:umbracoDbDSN_ProviderName"] = "Microsoft.Data.Sqlite",
        }).Build();
        var factory = new DatabaseFactory(configuration, Mock.Of<IHostEnvironment>(x => x.ContentRootPath == AppContext.BaseDirectory));
        await using var db = factory.GetDatabase();
        MethodInfo configure = typeof(ManagerRepository).GetMethod("ConfigureCouponComparison", BindingFlags.NonPublic | BindingFlags.Instance)!;
        configure.Invoke(CreateRepository(), new object[] { db, "sumar\u00e1" });
        const string sql = "SELECT @upper COLLATE Ekom_ManagerCoupon_OrdinalIgnoreCase = @lower";
        var parameters = new { upper = "SUMAR\u00c1", lower = "sumar\u00e1" };

        Assert.Equal(1, await db.ExecuteAsync<int>(sql, parameters));
        await db.CloseAsync();
        Assert.Equal(1, await db.ExecuteAsync<int>(sql, parameters));
        db.Close();
        Assert.Equal(1, db.Execute<int>(sql, parameters));
        Assert.Equal(0, db.Execute<int>("SELECT @upper COLLATE NOCASE = @lower", parameters));
        Assert.Equal("sumar\u00c1", db.Execute<string>("SELECT lower(@upper)", parameters));
    }

    [Fact]
    public async Task MostSoldProducts_SumsSavedLineAmountsWithoutMultiplyingQuantityAgain()
    {
        using var database = new OrderDatabase();
        database.Add(null, Guid.Empty, 25m);
        database.Add(null, Guid.Empty, 12.5m);

        var result = await database.Repository.MostSoldProductsPaged(
            database.Date, database.Date, "main", "AllOrders", 1, 20);

        var product = Assert.Single(result.Products);
        Assert.Equal(4m, product.ProductCount);
        Assert.Equal(37.5m, product.Total);
        Assert.Equal(1, result.Count);
    }

    [Fact]
    public async Task MostSoldProducts_GroupsProductsAndPaginatesByQuantity()
    {
        using var database = new OrderDatabase();
        // Saved amounts already reflect discounts and tax; quantity must not multiply them again.
        database.Add(null, Guid.Empty, 15m, productId: 1, quantity: 3m);
        database.Add(null, Guid.Empty, 7.5m, productId: 1, quantity: 1.5m);
        database.Add(null, Guid.Empty, 100m, productId: 2, quantity: 1m);

        var firstPage = await database.Repository.MostSoldProductsPaged(
            database.Date, database.Date, "main", "AllOrders", 1, 1);
        var secondPage = await database.Repository.MostSoldProductsPaged(
            database.Date, database.Date, "main", "AllOrders", 2, 1);
        var first = Assert.Single(firstPage.Products);
        var second = Assert.Single(secondPage.Products);
        Assert.Equal(1, first.Id);
        Assert.Equal(4.5m, first.ProductCount);
        Assert.Equal(22.5m, first.Total);
        Assert.Equal(2, second.Id);
        Assert.Equal(100m, second.Total);
        Assert.Equal(2, firstPage.Count);
        Assert.Equal(2, firstPage.TotalPages);
        Assert.Equal(2, secondPage.Page);
    }

    [Fact]
    public async Task OrderChangeMarker_ChangesWhenAnOrderIsSavedOrAReviewIsAddedOrResolved()
    {
        using var database = new OrderDatabase();
        var order = database.Add(null, Guid.Empty, 15m);
        var seen = new HashSet<string> { await database.Repository.GetOrderChangeMarkerAsync() };

        Assert.Contains(await database.Repository.GetOrderChangeMarkerAsync(), seen);

        database.Touch(order, database.Date.AddHours(13));
        Assert.True(seen.Add(await database.Repository.GetOrderChangeMarkerAsync()));

        var review = database.AddReview(order);
        Assert.True(seen.Add(await database.Repository.GetOrderChangeMarkerAsync()));

        database.ResolveReview(review);
        Assert.True(seen.Add(await database.Repository.GetOrderChangeMarkerAsync()));
        Assert.Contains(await database.Repository.GetOrderChangeMarkerAsync(), seen);
    }

    [Fact]
    public async Task MostSoldProducts_CountsProductsOnAPagePastTheEnd()
    {
        using var database = new OrderDatabase();
        database.Add(null, Guid.Empty, 15m, productId: 1);
        database.Add(null, Guid.Empty, 100m, productId: 2);

        var pastTheEnd = await database.Repository.MostSoldProductsPaged(
            database.Date, database.Date, "main", "AllOrders", 3, 1);
        var empty = await database.Repository.MostSoldProductsPaged(
            database.Date.AddYears(1), database.Date.AddYears(1), "main", "AllOrders", 1, 20);

        Assert.Empty(pastTheEnd.Products);
        Assert.Equal(2, pastTheEnd.Count);
        Assert.Empty(empty.Products);
        Assert.Equal(0, empty.Count);
    }

    [Fact]
    public async Task MostSoldProducts_NeedsReviewOnlyIncludesOrdersWithAnOpenReview()
    {
        using var database = new OrderDatabase();
        var reviewed = database.Add(null, Guid.Empty, 15m, productId: 1);
        var resolved = database.Add(null, Guid.Empty, 20m, productId: 2);
        var other = database.Add(null, Guid.Empty, 100m, productId: 3);
        foreach (var id in new[] { reviewed, resolved, other })
            database.SetState(id, "ReadyForDispatch", "Open");
        database.AddReview(reviewed);
        database.AddReview(resolved, resolved: true);

        var result = await database.Repository.MostSoldProductsPaged(
            database.Date, database.Date, "main", "NeedsReview", 1, 20);

        Assert.Equal(1, Assert.Single(result.Products).Id);
        Assert.Equal(1, result.Count);
    }

    private static Task<OrderListData> SearchAsync(ManagerRepository repository, string? couponCode, string? shippingProvider,
        string pageSize = "30", string paymentProvider = "", string productSku = "", string trackingSource = "", string? giftcardCode = null)
        => repository.SearchOrdersAsync(OrderDatabase.OrderDate, OrderDatabase.OrderDate, "", "main", "AllOrders", paymentProvider,
            productSku, trackingSource, "", "", "", "", "", "1", pageSize, couponCode, shippingProvider, giftcardCode);

    private static string GenerateWhereClause(ManagerRepository repository, string query, string? couponCode = null,
        string? shippingProvider = null, string paymentProvider = "", string productSku = "", string trackingSource = "", string? giftcardCode = null)
    {
        MethodInfo method = typeof(ManagerRepository).GetMethod(
            "GenerateWhereClause",
            BindingFlags.NonPublic | BindingFlags.Instance)!;

        return (string)method.Invoke(repository, new object?[]
        {
            string.Empty,
            query,
            string.Empty,
            paymentProvider,
            productSku,
            trackingSource,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            couponCode,
            shippingProvider,
            giftcardCode,
        })!;
    }

    private static ManagerRepository CreateRepository(bool sqlite = true)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:umbracoDbDSN"] = "Data Source=:memory:",
                ["ConnectionStrings:umbracoDbDSN_ProviderName"] = sqlite ? "Microsoft.Data.Sqlite" : "Microsoft.Data.SqlClient",
            })
            .Build();

        return new ManagerRepository(
            NullLogger<ManagerRepository>.Instance,
            new Configuration(configuration),
            new DatabaseFactory(configuration, Mock.Of<IHostEnvironment>(x => x.ContentRootPath == AppContext.BaseDirectory)),
            Mock.Of<IStoreService>());
    }

    private sealed class OrderDatabase : IDisposable
    {
        public static readonly DateTime OrderDate = new(2026, 1, 15);
        private readonly SqliteConnection _connection;
        private readonly DatabaseFactory _factory;

        public OrderDatabase()
        {
            string connectionString = $"Data Source=manager-filters-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Pooling=False";
            _connection = new SqliteConnection(connectionString);
            _connection.Open();
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:umbracoDbDSN"] = connectionString,
                ["ConnectionStrings:umbracoDbDSN_ProviderName"] = "Microsoft.Data.Sqlite",
            }).Build();
            _factory = new DatabaseFactory(configuration, Mock.Of<IHostEnvironment>(x => x.ContentRootPath == AppContext.BaseDirectory));
            var store = Mock.Of<IStore>(x => x.Currency == new CurrencyModel { CurrencyValue = "en-US" });
            var stores = new Mock<IStoreService>();
            stores.Setup(x => x.GetStoreByAlias("main")).Returns(store);
            Repository = new ManagerRepository(NullLogger<ManagerRepository>.Instance, new Configuration(configuration), _factory, stores.Object);
            using var db = _factory.GetDatabase();
            db.CreateTable<OrderData>();
            db.CreateTable<OrderReview>();
            db.CreateTable<OrderPayment>();
            db.CreateTable<OrderPaymentTransaction>();
            db.CreateTable<OrderShipment>();
        }

        public ManagerRepository Repository { get; }
        public DateTime Date => OrderDate;

        public Guid Add(string? coupon, Guid shippingProvider, decimal amount, string? lineCoupon = null, Guid? paymentProvider = null,
            string[]? giftcardCodes = null, int productId = 1, decimal quantity = 2m, string? orderNumber = null)
        {
            Guid id = Guid.NewGuid();
            using var db = _factory.GetDatabase();
            db.Insert(new OrderData
            {
                UniqueId = id,
                OrderNumber = orderNumber ?? string.Empty,
                OrderStatusCol = "Pending",
                StoreAlias = "main",
                Currency = "en-US",
                CreateDate = OrderDate.AddHours(12),
                TotalAmount = amount,
                OrderInfo = JsonSerializer.Serialize(new
                {
                    Coupon = coupon,
                    Giftcards = giftcardCodes?.Select(code => new { Code = code }).ToArray(),
                    ShippingProvider = new { Key = shippingProvider },
                    PaymentProvider = new { Key = paymentProvider },
                    Tracking = new { Source = "email" },
                    OrderLines = new[] { new { Coupon = lineCoupon, Product = new { Id = productId, SKU = "SKU", Title = "Product" }, Quantity = quantity, Amount = new { Value = amount } } },
                }),
            });
            return id;
        }

        public void AddShipment(Guid orderId, string trackingNumber, string carrierShipmentId)
        {
            using var db = _factory.GetDatabase();
            db.Insert(new OrderShipment
            {
                ShipmentId = Guid.NewGuid(),
                OrderUniqueId = orderId,
                TrackingNumber = trackingNumber,
                CarrierShipmentId = carrierShipmentId,
            });
        }

        public Guid AddReview(Guid orderId, bool resolved = false)
        {
            var id = Guid.NewGuid();
            using var db = _factory.GetDatabase();
            db.Insert(new OrderReview
            {
                Id = id,
                OrderId = orderId,
                CreatedUtc = OrderDate,
                ResolvedUtc = resolved ? OrderDate.AddHours(1) : null,
            });
            return id;
        }

        public void ResolveReview(Guid id)
        {
            using var db = _factory.GetDatabase();
            db.GetTable<OrderReview>().Where(x => x.Id == id).Set(x => x.ResolvedUtc, OrderDate.AddHours(2)).Update();
        }

        public void Touch(Guid orderId, DateTime updateDate)
        {
            using var db = _factory.GetDatabase();
            db.OrderData.Where(x => x.UniqueId == orderId).Set(x => x.UpdateDate, updateDate).Update();
        }

        public void SetState(Guid id, string legacy, string? state, string? payment = "Pending", string? fulfillment = "Unfulfilled")
        {
            using var db = _factory.GetDatabase();
            db.Execute("UPDATE EkomOrders SET OrderStatusCol = @legacy, OrderStateCol = @state, PaymentStateCol = @payment, FulfillmentStateCol = @fulfillment WHERE UniqueId = @id", new { id, legacy, state, payment, fulfillment });
        }

        public void AddChartOrders(string status, bool dropOrderInfo = true)
        {
            using var db = _factory.GetDatabase();
            foreach (var currency in new[] { "en-US", "is-IS" })
            {
                db.Insert(new OrderData { UniqueId = Guid.NewGuid(), StoreAlias = "main", OrderStatusCol = status,
                    Currency = currency, CreateDate = OrderDate.AddHours(12), PaidDate = OrderDate.AddDays(1).AddHours(12), TotalAmount = 150m });
            }
            db.Insert(new OrderData { UniqueId = Guid.NewGuid(), StoreAlias = "other", OrderStatusCol = status,
                Currency = "en-US", CreateDate = OrderDate, PaidDate = OrderDate.AddDays(1), TotalAmount = 999m });
            if (dropOrderInfo) db.Execute("ALTER TABLE EkomOrders DROP COLUMN OrderInfo");
        }

        public void Dispose() => _connection.Dispose();
    }
}
