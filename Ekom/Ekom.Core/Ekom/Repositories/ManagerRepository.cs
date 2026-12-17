using Ekom.Models;
using Ekom.Models.Manager;
using Ekom.Services;
using Ekom.Utilities;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.Interceptors;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using System.Data.Common;
using System.Text;

namespace Ekom.Repositories;
public class ManagerRepository
{
    readonly ILogger _logger;
    readonly Configuration _config;
    readonly DatabaseFactory _databaseFactory;
    readonly IStoreService _storeService;

    /// <summary>
    /// ctor
    /// </summary>
    public ManagerRepository(
        ILogger<ManagerRepository> logger,
        Configuration config,
        DatabaseFactory databaseFactory,
        IStoreService storeService)
    {
        _logger = logger;
        _config = config;
        _databaseFactory = databaseFactory;
        _storeService = storeService;
    }

    public async Task<List<string>> GetRecordedCurrenciesAsync(string store)
    {
        await using DbContext db = _databaseFactory.GetDatabase();
        return await db.QueryToListAsync<string>("SELECT DISTINCT Currency FROM EkomOrders WHERE StoreAlias = @store AND Currency IS NOT NULL", new { store }).ConfigureAwait(false);
    }

    /// <summary>
    /// A value that changes whenever an order is saved or an order review is added or resolved.
    /// Polling compares it with the value it last saw and skips its queries while it is the same.
    /// </summary>
    public async Task<string> GetOrderChangeMarkerAsync(CancellationToken ct = default)
    {
        await using DbContext db = _databaseFactory.GetDatabase();
        DateTime? latest = await db.OrderData.MaxAsync(x => (DateTime?)x.UpdateDate, ct).ConfigureAwait(false);
        var reviews = db.GetTable<OrderReview>();
        int reviewCount = await reviews.CountAsync(ct).ConfigureAwait(false);
        int resolvedCount = await reviews.CountAsync(x => x.ResolvedUtc != null, ct).ConfigureAwait(false);

        return FormattableString.Invariant($"{latest?.Ticks ?? 0}.{reviewCount}.{resolvedCount}");
    }

    public async Task<OrderData> GetOrderAsync(Guid orderId, CancellationToken ct = default)
    {
        await using DbContext db = _databaseFactory.GetDatabase();

        OrderData data = await db.OrderData.FirstAsync(x => x.UniqueId == orderId, token: ct).ConfigureAwait(false);

        return data;
    }

    public async Task<IOrderInfo?> GetOrderInfoAsync(Guid orderId, CancellationToken ct = default)
    {
        var culture = Thread.CurrentThread.CurrentCulture.Name;

        var order = await API.Order.Instance.GetOrderAsync(orderId, ct);

        return order;
    }

    internal async Task<OrderLockStatus> GetOrderLockStatusAsync(Guid orderId, CancellationToken ct = default)
    {
        await using DbContext db = _databaseFactory.GetDatabase();
        return await CheckoutPaymentAttemptService.ReadManagerLockStatusAsync(db, orderId, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// The order in one store, or null when there is no such order in that store.
    /// The store is part of the query, so another store's order is never read.
    /// </summary>
    public async Task<OrderData?> GetStoreOrderAsync(Guid orderId, string store, CancellationToken ct = default)
    {
        if (orderId == Guid.Empty || string.IsNullOrWhiteSpace(store))
        {
            return null;
        }

        await using DbContext db = _databaseFactory.GetDatabase();

        return await db.OrderData
            .FirstOrDefaultAsync(x => x.UniqueId == orderId && x.StoreAlias == store, ct)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the orders of one store whose order number, reference id or unique id is exactly
    /// <paramref name="identifier"/>, across all dates and statuses, newest first.
    /// The order snapshot (<see cref="OrderData.OrderInfo"/>) is not read.
    /// </summary>
    public async Task<OrderListData> FindOrdersByIdentifierAsync(string identifier, string store, int page = 1, int pageSize = 30, CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        identifier = identifier?.Trim() ?? string.Empty;

        if (identifier.Length == 0 || string.IsNullOrWhiteSpace(store))
        {
            return new OrderListData(Array.Empty<OrderData>(), new OrderListDataTotals()) { Page = page, PageSize = pageSize };
        }

        await using DbContext db = _databaseFactory.GetDatabase();

        var query = OrderIdentifierQuery(db.OrderData, identifier, store);
        int count = await query.CountAsync(ct).ConfigureAwait(false);
        var orders = await query
            .OrderByDescending(x => x.CreateDate)
            .ThenByDescending(x => x.ReferenceId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new OrderData
            {
                ReferenceId = x.ReferenceId,
                UniqueId = x.UniqueId,
                OrderNumber = x.OrderNumber,
                OrderStatusCol = x.OrderStatusCol,
                OrderStateCol = x.OrderStateCol,
                PaymentStateCol = x.PaymentStateCol,
                FulfillmentStateCol = x.FulfillmentStateCol,
                OriginalOrderStatusCol = x.OriginalOrderStatusCol,
                FulfilledQuantitiesJson = x.FulfilledQuantitiesJson,
                StatusMappingVersion = x.StatusMappingVersion,
                StatusRevision = x.StatusRevision,
                AutoCloseSuppressed = x.AutoCloseSuppressed,
                CustomerEmail = x.CustomerEmail,
                CustomerName = x.CustomerName,
                CustomerId = x.CustomerId,
                CustomerUsername = x.CustomerUsername,
                ShippingCountry = x.ShippingCountry,
                TotalAmount = x.TotalAmount,
                Currency = x.Currency,
                StoreAlias = x.StoreAlias,
                CreateDate = x.CreateDate,
                UpdateDate = x.UpdateDate,
                PaidDate = x.PaidDate,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return new OrderListData(orders, new OrderListDataTotals { Count = count })
        {
            Page = page,
            PageSize = pageSize,
        };
    }

    /// <summary>
    /// Orders of one store identified exactly by order number, reference id or unique id.
    /// </summary>
    internal static IQueryable<OrderData> OrderIdentifierQuery(IQueryable<OrderData> orders, string identifier, string store)
    {
        bool isUniqueId = Guid.TryParse(identifier, out Guid uniqueId);
        bool isReference = int.TryParse(identifier, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int reference);

        return orders.Where(x => x.StoreAlias == store
            && (x.OrderNumber == identifier || (isReference && x.ReferenceId == reference) || (isUniqueId && x.UniqueId == uniqueId)));
    }

    public Task<OrderListData> SearchOrdersAsync(DateTime start, DateTime end, string query, string store, string orderStatus, string paymentProvider, string productSku, string trackingSource, string trackingMedium, string trackingCampaign, string trackingTerm, string trackingContent, string trackingClickId, string page, string pageSize, string? couponCode = null, string? shippingProvider = null, string? giftcardCode = null, string? currency = null, bool? needsReview = null, IReadOnlyCollection<string>? views = null)
    {
        return SearchOrdersAsync(new OrderSearchQuery
        {
            Start = start,
            End = end,
            Query = query,
            Store = store,
            OrderStatus = orderStatus,
            PaymentProvider = paymentProvider,
            ProductSku = productSku,
            TrackingSource = trackingSource,
            TrackingMedium = trackingMedium,
            TrackingCampaign = trackingCampaign,
            TrackingTerm = trackingTerm,
            TrackingContent = trackingContent,
            TrackingClickId = trackingClickId,
            Page = string.IsNullOrEmpty(page) || !int.TryParse(page, out int parsedPage) ? 1 : parsedPage,
            PageSize = string.IsNullOrEmpty(pageSize) || !int.TryParse(pageSize, out int parsedPageSize) ? 30 : parsedPageSize,
            CouponCode = couponCode,
            ShippingProvider = shippingProvider,
            GiftcardCode = giftcardCode,
            Currency = currency,
            NeedsReview = needsReview,
            Views = views,
        });
    }

    /// <summary>
    /// Searches the orders of one store. The positional overload delegates here.
    /// </summary>
    public async Task<OrderListData> SearchOrdersAsync(OrderSearchQuery search, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(search);
        ct.ThrowIfCancellationRequested();

        DateTime start = search.Start;
        DateTime end = search.End;
        string query = search.Query ?? string.Empty;
        string store = search.Store ?? string.Empty;
        string orderStatus = search.OrderStatus ?? string.Empty;
        string paymentProvider = search.PaymentProvider ?? string.Empty;
        string productSku = search.ProductSku ?? string.Empty;
        string trackingSource = search.TrackingSource ?? string.Empty;
        string trackingMedium = search.TrackingMedium ?? string.Empty;
        string trackingCampaign = search.TrackingCampaign ?? string.Empty;
        string trackingTerm = search.TrackingTerm ?? string.Empty;
        string trackingContent = search.TrackingContent ?? string.Empty;
        string trackingClickId = search.TrackingClickId ?? string.Empty;
        string? couponCode = search.CouponCode;
        string? shippingProvider = search.ShippingProvider;
        string? giftcardCode = search.GiftcardCode;
        string? currency = search.Currency;
        bool? needsReview = search.NeedsReview;
        IReadOnlyCollection<string>? views = search.Views;

        int offset = (search.Page - 1) * search.PageSize;
        string? paymentProviderValue = null;
        if (!string.IsNullOrEmpty(paymentProvider) && Guid.TryParse(paymentProvider, out Guid parsedPaymentProvider))
        {
            paymentProviderValue = parsedPaymentProvider.ToString();
        }

        Guid? queryUniqueId = Guid.TryParse(query?.Trim(), out Guid parsedQueryUniqueId)
            ? parsedQueryUniqueId
            : null;

        var param = new
        {
            startDate = start.Date,
            endDate = end.Date.AddDays(1).AddTicks(-1),
            query = "%" + query + "%",
            queryExact = query?.Trim(),
            queryUniqueId,
            orderStatus,
            store,
            paymentProvider = paymentProviderValue,
            couponCode = string.IsNullOrWhiteSpace(couponCode) ? null : couponCode.Trim(),
            giftcardCode = string.IsNullOrWhiteSpace(giftcardCode) ? null : giftcardCode.Trim(),
            shippingProvider = Guid.TryParse(shippingProvider, out Guid parsedShippingProvider) ? parsedShippingProvider.ToString() : null,
            productSku = string.IsNullOrWhiteSpace(productSku) ? null : productSku.Trim(),
            trackingSource = string.IsNullOrWhiteSpace(trackingSource) ? null : trackingSource.Trim(),
            trackingMedium = string.IsNullOrWhiteSpace(trackingMedium) ? null : trackingMedium.Trim(),
            trackingCampaign = string.IsNullOrWhiteSpace(trackingCampaign) ? null : trackingCampaign.Trim(),
            trackingTerm = string.IsNullOrWhiteSpace(trackingTerm) ? null : trackingTerm.Trim(),
            trackingContent = string.IsNullOrWhiteSpace(trackingContent) ? null : trackingContent.Trim(),
            trackingClickId = string.IsNullOrWhiteSpace(trackingClickId) ? null : trackingClickId.Trim(),
            pageSize = search.PageSize,
            offset
        };

        var filters = new StringBuilder();
        AppendSharedFilters(filters, query, store, paymentProvider, productSku, trackingSource, trackingMedium, trackingCampaign, trackingTerm, trackingContent, trackingClickId, couponCode, shippingProvider, giftcardCode);
        filters.Append(ManagerCurrencyScope.Predicate(currency));

        var requested = views ?? Array.Empty<string>();
        var flags = ViewFlags(requested);
        flags.Dates.Add(DatePredicate(orderStatus));
        if (flags.NeedsReview) flags.Dates.Add(DatePredicate(NeedsReviewView));
        string dates = string.Join(" OR ", flags.Dates.Select(date => $"({date})"));

        const string openReviewExists = "EXISTS (SELECT 1 FROM EkomOrderReviews r WHERE r.OrderId = EkomOrders.UniqueId AND r.ResolvedUtc IS NULL)";
        string review = needsReview.HasValue ? needsReview.Value ? $" AND {openReviewExists}" : $" AND NOT {openReviewExists}" : string.Empty;
        string selected = DatePredicate(orderStatus) + StatusPredicate(orderStatus, inlineStatus: false) + review;
        string paging = _databaseFactory.IsSqlite ? "LIMIT @pageSize OFFSET @offset" : "OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY";
        const string selectOrders = $"SELECT CASE WHEN {openReviewExists} THEN 1 ELSE 0 END AS NeedsReview,ReferenceId,UniqueId,OrderNumber,OrderStatusCol,OrderStateCol,PaymentStateCol,FulfillmentStateCol,OriginalOrderStatusCol,FulfilledQuantitiesJson,StatusMappingVersion,StatusRevision,AutoCloseSuppressed,CustomerEmail,CustomerName,CustomerId,CustomerUsername,ShippingCountry,TotalAmount,Currency,StoreAlias,CreateDate,UpdateDate,PaidDate FROM EkomOrders";

        // The list, tabs and column counts can have different status and date scopes.
        // Apply only their common filters once, before narrowing each result separately.
        var sql = new StringBuilder();
        string source = "EkomOrders";
        string shared = filters.ToString();
        bool hasQuery = !string.IsNullOrEmpty(query);
        if (hasQuery)
        {
            sql.AppendLine(CollectOrderMatchesSql(dates, shared));
            source = $"{OrderMatches} AS EkomOrders";
            shared = string.Empty;
            sql.AppendLine($"{selectOrders} WHERE ReferenceId IN (SELECT ReferenceId FROM {source} WHERE {selected} ORDER BY ReferenceId DESC {paging}) ORDER BY ReferenceId DESC;");
        }
        else
        {
            // Browsing can take the newest orders directly in primary key order.
            sql.AppendLine($"{selectOrders} WHERE {selected}{shared} ORDER BY ReferenceId DESC {paging};");
        }

        bool hasViews = flags.Keys.Count != 0 || flags.NeedsReview;
        if (hasViews)
        {
            // SQL Server cannot aggregate an expression containing a review subquery.
            // Set the flags in the inner query and aggregate them outside it.
            sql.Append("SELECT COUNT(CASE WHEN Selected = 1 THEN ReferenceId END), AVG(CASE WHEN Selected = 1 THEN TotalAmount END), SUM(CASE WHEN Selected = 1 THEN TotalAmount END), ").Append(CurrencyCountSql("CASE WHEN Selected = 1 THEN COALESCE(NULLIF(UPPER(Currency), ''), 'UNKNOWN') END")).Append(", MIN(CASE WHEN Selected = 1 THEN Currency END)")
                .Append(string.Concat(flags.Keys.Select((_, index) => $", SUM(C{index})")))
                .Append(" FROM (SELECT ReferenceId, TotalAmount, Currency, CASE WHEN ").Append(selected).Append(" THEN 1 ELSE 0 END AS Selected").Append(string.Concat(flags.Columns.Select(column => ", " + column)))
                .AppendLine($" FROM {source} WHERE ({dates}){shared}) ViewFlags;");
            if (flags.NeedsReview) sql.AppendLine(NeedsReviewCountSql(source, shared) + ";");
        }
        else
        {
            sql.AppendLine($"SELECT COUNT(ReferenceId), AVG(TotalAmount), SUM(TotalAmount), {CurrencyCountSql("COALESCE(NULLIF(UPPER(Currency), ''), 'UNKNOWN')")}, MIN(Currency) FROM {source} WHERE {selected}{shared};");
        }

        bool reviewOnly = SplitNeedsReview(orderStatus, out string states);
        var facets = search.StatusCounts ? Models.Orders.OrderStateQuery.Facets(states) : null;
        if (facets is { } counts)
        {
            var statusFlags = counts.Payment.Concat(counts.Fulfillment).ToList();
            string scope = shared + review + (reviewOnly ? $" AND {openReviewExists}" : string.Empty);
            sql.Append("SELECT ").Append(string.Join(", ", statusFlags.Select((_, index) => $"SUM(S{index})")))
                .Append(" FROM (SELECT ").Append(string.Join(", ", statusFlags.Select((flag, index) => $"CASE WHEN {flag.Predicate} THEN 1 ELSE 0 END AS S{index}")))
                .AppendLine($" FROM {source} WHERE {DatePredicate(orderStatus)}{scope} AND {counts.Scope}) StatusFlags;");
        }
        if (hasQuery) sql.AppendLine($"DROP TABLE {OrderMatches};");

        await using DbContext db = _databaseFactory.GetDatabase();
        ConfigureCouponComparison(db, couponCode);
        await using var results = await new CommandInfo(db, sql.ToString(), param).ExecuteReaderAsync(ct).ConfigureAwait(false);
        var orders = await results.QueryToListAsync<OrderListItem>(ct).ConfigureAwait(false);
        var reader = results.Reader;
        await ReadAggregateAsync(reader, ct).ConfigureAwait(false);
        // Aggregates over no rows are NULL.
        decimal Number(int i) => reader.IsDBNull(i) ? 0 : Convert.ToDecimal(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture);
        var totals = new OrderListDataTotals
        {
            Count = (int)Number(0),
            AverageAmount = Number(1),
            TotalAmount = Number(2),
            CurrencyCount = (int)Number(3),
            Currency = reader.IsDBNull(4) ? null : reader.GetString(4),
        };
        if (!string.IsNullOrWhiteSpace(currency)) { totals.CurrencyCount = 1; totals.Currency = ManagerCurrencyScope.Code(currency); }

        var result = new OrderListData(orders, totals, GetStoreCurrency(store))
        {
            Page = search.Page,
            PageSize = search.PageSize,
        };
        if (hasViews)
        {
            var viewCounts = flags.Keys.Select((_, index) => (int)Number(5 + index)).ToArray();
            int? needsReviewCount = null;
            if (flags.NeedsReview)
            {
                await ReadAggregateAsync(reader, ct).ConfigureAwait(false);
                needsReviewCount = (int)Number(0);
            }
            result.ViewCounts = ViewCounts(requested, flags.Keys, viewCounts, needsReviewCount);
        }
        if (facets is { } dimensions)
        {
            await ReadAggregateAsync(reader, ct).ConfigureAwait(false);
            var statusCounts = dimensions.Payment.Concat(dimensions.Fulfillment).Select((flag, index) => new OrderStatusCount
            {
                Status = flag.Status,
                Count = (int)Number(index),
            }).ToList();
            result.PaymentCounts = statusCounts.Take(dimensions.Payment.Count).ToList();
            result.FulfillmentCounts = statusCounts.Skip(dimensions.Payment.Count).ToList();
        }
        // Execute the trailing DROP even on providers that step through a batch lazily.
        if (hasQuery) await reader.NextResultAsync(ct).ConfigureAwait(false);
        return result;
    }

    private static async Task ReadAggregateAsync(DbDataReader reader, CancellationToken ct)
    {
        if (!await reader.NextResultAsync(ct).ConfigureAwait(false) || !await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            throw new InvalidOperationException("The order search did not return the expected totals.");
        }
    }

    private string OrderMatches => _databaseFactory.IsSqlite ? "temp.EkomOrderMatches" : "#EkomOrderMatches";

    internal string CollectOrderMatchesSql(string dates, string shared)
    {
        // All columns are available from the SQL Server store/date index. Keep the large
        // order snapshot and customer details out of the temporary table.
        const string columns = "ReferenceId, UniqueId, CreateDate, PaidDate, OrderStatusCol, OrderStateCol, PaymentStateCol, FulfillmentStateCol, TotalAmount, Currency";
        string collect = _databaseFactory.IsSqlite
            ? $"DROP TABLE IF EXISTS {OrderMatches}; CREATE TEMP TABLE EkomOrderMatches AS SELECT {columns}"
            : $"SELECT {columns} INTO {OrderMatches}";
        return $"{collect} FROM EkomOrders WHERE ({dates}){shared};";
    }

    /// <summary>
    /// Counts the orders matching each view in a single scan, instead of one search per view.
    /// Views that are not recognised are left out of the result.
    /// </summary>
    public Task<IReadOnlyList<OrderViewCount>> GetOrderViewCountsAsync(DateTime start, DateTime end, string query, string store, IReadOnlyCollection<string> views, string paymentProvider, string productSku, string trackingSource, string trackingMedium, string trackingCampaign, string trackingTerm, string trackingContent, string trackingClickId, string? couponCode = null, string? shippingProvider = null, string? giftcardCode = null, string? currency = null)
        => GetOrderViewCountsAsync(start, end, query, store, views, paymentProvider, productSku, trackingSource, trackingMedium, trackingCampaign, trackingTerm, trackingContent, trackingClickId, couponCode, shippingProvider, giftcardCode, currency, CancellationToken.None);

    internal async Task<IReadOnlyList<OrderViewCount>> GetOrderViewCountsAsync(DateTime start, DateTime end, string query, string store, IReadOnlyCollection<string> views, string paymentProvider, string productSku, string trackingSource, string trackingMedium, string trackingCampaign, string trackingTerm, string trackingContent, string trackingClickId, string? couponCode, string? shippingProvider, string? giftcardCode, string? currency, CancellationToken ct)
    {
        var (keys, columns, dates, needsReview) = ViewFlags(views);

        if (keys.Count == 0 && !needsReview) return Array.Empty<OrderViewCount>();

        var shared = new StringBuilder();
        AppendSharedFilters(shared, query, store, paymentProvider, productSku, trackingSource, trackingMedium, trackingCampaign, trackingTerm, trackingContent, trackingClickId, couponCode, shippingProvider, giftcardCode);
        shared.Append(ManagerCurrencyScope.Predicate(currency));

        var param = new
        {
            startDate = start.Date,
            endDate = end.Date.AddDays(1).AddTicks(-1),
            query = "%" + query + "%",
            queryExact = query?.Trim(),
            queryUniqueId = Guid.TryParse(query?.Trim(), out Guid parsedQueryUniqueId) ? parsedQueryUniqueId : (Guid?)null,
            store,
            paymentProvider = Guid.TryParse(paymentProvider, out Guid parsedPaymentProvider) ? parsedPaymentProvider.ToString() : null,
            couponCode = string.IsNullOrWhiteSpace(couponCode) ? null : couponCode.Trim(),
            giftcardCode = string.IsNullOrWhiteSpace(giftcardCode) ? null : giftcardCode.Trim(),
            shippingProvider = Guid.TryParse(shippingProvider, out Guid parsedShippingProvider) ? parsedShippingProvider.ToString() : null,
            productSku = string.IsNullOrWhiteSpace(productSku) ? null : productSku.Trim(),
            trackingSource = string.IsNullOrWhiteSpace(trackingSource) ? null : trackingSource.Trim(),
            trackingMedium = string.IsNullOrWhiteSpace(trackingMedium) ? null : trackingMedium.Trim(),
            trackingCampaign = string.IsNullOrWhiteSpace(trackingCampaign) ? null : trackingCampaign.Trim(),
            trackingTerm = string.IsNullOrWhiteSpace(trackingTerm) ? null : trackingTerm.Trim(),
            trackingContent = string.IsNullOrWhiteSpace(trackingContent) ? null : trackingContent.Trim(),
            trackingClickId = string.IsNullOrWhiteSpace(trackingClickId) ? null : trackingClickId.Trim(),
        };

        await using DbContext db = _databaseFactory.GetDatabase();

        ConfigureCouponComparison(db, couponCode);

        int[] totals = new int[keys.Count];
        if (keys.Count != 0)
        {
            var sql = new StringBuilder("SELECT ").Append(string.Join(", ", keys.Select((_, index) => $"SUM(C{index}) AS C{index}")))
                .Append(" FROM (SELECT ").Append(string.Join(", ", columns))
                .Append(" FROM EkomOrders WHERE (").Append(string.Join(" OR ", dates.Select(date => $"({date})"))).Append(')')
                .Append(shared).Append(") ViewFlags");

            var rows = await db.QueryToListAsync(reader =>
            {
                var counts = new int[keys.Count];
                for (int i = 0; i < counts.Length; i++)
                {
                    // SUM over no rows is NULL.
                    counts[i] = reader.IsDBNull(i) ? 0 : Convert.ToInt32(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture);
                }
                return counts;
            }, sql.ToString(), param, ct).ConfigureAwait(false);

            if (rows.Count > 0) totals = rows[0];
        }

        int? needsReviewCount = needsReview
            ? await db.ExecuteAsync<int>(NeedsReviewCountSql("EkomOrders", shared.ToString()), ct, param).ConfigureAwait(false)
            : null;

        return ViewCounts(views, keys, totals, needsReviewCount);
    }

    private const string NeedsReviewView = "NeedsReview";

    /// <summary>
    /// More than one currency is all the order list needs to know, and two extremes tell it. Counting
    /// the distinct values beside the other totals makes SQL Server set the orders aside in tempdb
    /// to read them twice, which took most of the time of an order search on a small Azure tier.
    /// </summary>
    private static string CurrencyCountSql(string currency)
        => $"CASE WHEN MIN({currency}) <> MAX({currency}) THEN 2 WHEN MIN({currency}) IS NULL THEN 0 ELSE 1 END";

    /// <summary>
    /// The orders with an open review, counted by their own statement. As a filter the review check
    /// lets the database start from the few open reviews; as one more flag on the scan that counts
    /// the other views it is looked up for every order of the period.
    /// </summary>
    private static string NeedsReviewCountSql(string source, string shared)
        => $"SELECT COUNT(ReferenceId) FROM {source} WHERE {DatePredicate(NeedsReviewView)}{shared}{StatusPredicate(NeedsReviewView, inlineStatus: true)}";

    // The counts in the order the views were asked for.
    private static List<OrderViewCount> ViewCounts(IEnumerable<string> views, List<string> keys, int[] counts, int? needsReviewCount)
    {
        var result = new List<OrderViewCount>();
        foreach (string view in views)
        {
            if (result.Any(x => x.View == view)) continue;
            int index = keys.IndexOf(view);
            if (index >= 0) result.Add(new OrderViewCount { View = view, Count = counts[index] });
            else if (view == NeedsReviewView && needsReviewCount.HasValue) result.Add(new OrderViewCount { View = view, Count = needsReviewCount.Value });
        }
        return result;
    }

    private const int MaxOrderViewCounts = 20;

    // One flag column per recognised view, and the date ranges those views filter on. The view of
    // orders that need review is not flagged: it is counted on its own, see NeedsReviewCountSql.
    private static (List<string> Keys, List<string> Columns, HashSet<string> Dates, bool NeedsReview) ViewFlags(IEnumerable<string> views)
    {
        var keys = new List<string>();
        var columns = new List<string>();
        var dates = new HashSet<string>(StringComparer.Ordinal);
        bool needsReview = false;

        foreach (string view in views)
        {
            if (view == NeedsReviewView) { needsReview = true; continue; }
            // With statuses the orders that need review are counted on the scan like any other view.
            if (string.IsNullOrWhiteSpace(view) || keys.Contains(view) || keys.Count >= MaxOrderViewCounts) continue;
            if (StatusPredicate(view, inlineStatus: true) is not string status) continue;

            string date = DatePredicate(view);
            dates.Add(date);
            columns.Add($"CASE WHEN {date}{status} THEN 1 ELSE 0 END AS C{keys.Count}");
            keys.Add(view);
        }

        return (keys, columns, dates, needsReview);
    }

    private string? GetStoreCurrency(string storeAlias)
    {
        return _storeService.GetStoreByAlias(storeAlias)?.Currency.CurrencyValue;
    }

    private (string Sql, object Param) ExportQuery(DateTime start, DateTime end, string query, string store, string orderStatus, string paymentProvider, string productSku, string trackingSource, string trackingMedium, string trackingCampaign, string trackingTerm, string trackingContent, string trackingClickId, bool includeOrderInfo, string? couponCode = null, string? shippingProvider = null, string? giftcardCode = null, string? currency = null)
    {
        string whereClause = GenerateWhereClause(orderStatus, query, store, paymentProvider, productSku, trackingSource, trackingMedium, trackingCampaign, trackingTerm, trackingContent, trackingClickId, couponCode, shippingProvider, giftcardCode) + ManagerCurrencyScope.Predicate(currency);
        string orderInfoColumn = includeOrderInfo ? ",OrderInfo" : string.Empty;
        string sqlQuery = $"SELECT ReferenceId,UniqueId,OrderNumber,OrderStatusCol,OrderStateCol,PaymentStateCol,FulfillmentStateCol,OriginalOrderStatusCol,FulfilledQuantitiesJson,StatusMappingVersion,StatusRevision,AutoCloseSuppressed,CustomerEmail,CustomerName,CustomerId,CustomerUsername,ShippingCountry,TotalAmount,Currency,StoreAlias,CreateDate,UpdateDate,PaidDate{orderInfoColumn} FROM EkomOrders {whereClause} ORDER BY ReferenceId desc";

        string? paymentProviderValue = null;
        if (!string.IsNullOrEmpty(paymentProvider) && Guid.TryParse(paymentProvider, out Guid parsedPaymentProvider))
        {
            paymentProviderValue = parsedPaymentProvider.ToString();
        }

        Guid? queryUniqueId = Guid.TryParse(query?.Trim(), out Guid parsedQueryUniqueId)
            ? parsedQueryUniqueId
            : null;

        var param = new
        {
            startDate = start.Date,
            endDate = end.Date.AddDays(1).AddTicks(-1),
            query = "%" + query + "%",
            queryExact = query?.Trim(),
            queryUniqueId,
            orderStatus,
            store,
            paymentProvider = paymentProviderValue,
            couponCode = string.IsNullOrWhiteSpace(couponCode) ? null : couponCode.Trim(),
            giftcardCode = string.IsNullOrWhiteSpace(giftcardCode) ? null : giftcardCode.Trim(),
            shippingProvider = Guid.TryParse(shippingProvider, out Guid parsedShippingProvider) ? parsedShippingProvider.ToString() : null,
            productSku = string.IsNullOrWhiteSpace(productSku) ? null : productSku.Trim(),
            trackingSource = string.IsNullOrWhiteSpace(trackingSource) ? null : trackingSource.Trim(),
            trackingMedium = string.IsNullOrWhiteSpace(trackingMedium) ? null : trackingMedium.Trim(),
            trackingCampaign = string.IsNullOrWhiteSpace(trackingCampaign) ? null : trackingCampaign.Trim(),
            trackingTerm = string.IsNullOrWhiteSpace(trackingTerm) ? null : trackingTerm.Trim(),
            trackingContent = string.IsNullOrWhiteSpace(trackingContent) ? null : trackingContent.Trim(),
            trackingClickId = string.IsNullOrWhiteSpace(trackingClickId) ? null : trackingClickId.Trim()
        };

        return (sqlQuery, param);
    }

    public async Task<List<OrderData>> GetOrdersForExportAsync(DateTime start, DateTime end, string query, string store, string orderStatus, string paymentProvider, string productSku, string trackingSource, string trackingMedium, string trackingCampaign, string trackingTerm, string trackingContent, string trackingClickId, bool includeOrderInfo, string? couponCode = null, string? shippingProvider = null, string? giftcardCode = null, string? currency = null)
    {
        var (sql, param) = ExportQuery(start, end, query, store, orderStatus, paymentProvider, productSku, trackingSource, trackingMedium, trackingCampaign, trackingTerm, trackingContent, trackingClickId, includeOrderInfo, couponCode, shippingProvider, giftcardCode, currency);
        await using DbContext db = _databaseFactory.GetDatabase();

        ConfigureCouponComparison(db, couponCode);

        return await db.QueryToListAsync<OrderData>(sql, param).ConfigureAwait(false);
    }

    /// <summary>
    /// The same orders as <see cref="GetOrdersForExportAsync"/>, read from the database one at a
    /// time as they are enumerated, so an export never holds every order in memory.
    /// </summary>
    public IEnumerable<OrderData> StreamOrdersForExport(DateTime start, DateTime end, string query, string store, string orderStatus, string paymentProvider, string productSku, string trackingSource, string trackingMedium, string trackingCampaign, string trackingTerm, string trackingContent, string trackingClickId, bool includeOrderInfo, string? couponCode = null, string? shippingProvider = null, string? giftcardCode = null, string? currency = null)
    {
        var (sql, param) = ExportQuery(start, end, query, store, orderStatus, paymentProvider, productSku, trackingSource, trackingMedium, trackingCampaign, trackingTerm, trackingContent, trackingClickId, includeOrderInfo, couponCode, shippingProvider, giftcardCode, currency);
        using DbContext db = _databaseFactory.GetDatabase();

        ConfigureCouponComparison(db, couponCode);

        foreach (OrderData order in db.Query<OrderData>(sql, param))
        {
            yield return order;
        }
    }

    public async Task<List<ChartAggregateRow>> GetChartAggregatesAsync(DateTime start, DateTime end, string store, string orderStatus, CancellationToken ct = default, string? currency = null)
    {
        string whereClause = GenerateWhereClause(orderStatus, string.Empty, store, string.Empty) + ManagerCurrencyScope.Predicate(currency);
        string dateColumn = orderStatus is "ReadyForDispatch" or "Dispatched" ? "PaidDate" : "CreateDate";
        string bucketDateExpression = _databaseFactory.IsSqlite
            ? $"date({dateColumn})"
            : $"CAST({dateColumn} AS date)";

        string sql = $@"
SELECT
    {bucketDateExpression} as BucketDate,
    SUM(TotalAmount) as Revenue,
    COUNT(ReferenceId) as Orders,
    AVG(TotalAmount) as AverageAmount,
    MIN(Currency) as Currency,
    COUNT(DISTINCT Currency) as CurrencyCount
FROM EkomOrders
{whereClause}
GROUP BY {bucketDateExpression}
ORDER BY {bucketDateExpression}";

        var param = new
        {
            startDate = start.Date,
            endDate = end.Date.AddDays(1).AddTicks(-1),
            orderStatus,
            store
        };

        await using DbContext db = _databaseFactory.GetDatabase();

        return await db.QueryToListAsync<ChartAggregateRow>(sql, ct, param).ConfigureAwait(false);
    }

    private string GenerateWhereClause(string orderStatus, string query, string store, string paymentProvider, string productSku = "", string trackingSource = "", string trackingMedium = "", string trackingCampaign = "", string trackingTerm = "", string trackingContent = "", string trackingClickId = "", string? couponCode = null, string? shippingProvider = null, string? giftcardCode = null)
    {
        var whereClause = new StringBuilder(" WHERE ").Append(DatePredicate(orderStatus));
        AppendSharedFilters(whereClause, query, store, paymentProvider, productSku, trackingSource, trackingMedium, trackingCampaign, trackingTerm, trackingContent, trackingClickId, couponCode, shippingProvider, giftcardCode);
        whereClause.Append(StatusPredicate(orderStatus, inlineStatus: false));

        return whereClause.ToString();
    }

    private static string DatePredicate(string orderStatus)
    {
        return Enum.TryParse(orderStatus, out OrderStatus result) && (result == OrderStatus.ReadyForDispatch || result == OrderStatus.Dispatched)
            ? "PaidDate >= @startDate AND PaidDate <= @endDate"
            : "CreateDate >= @startDate AND CreateDate <= @endDate";
    }

    /// <summary>
    /// Filters that do not depend on the selected order view, so one scan can serve several views.
    /// </summary>
    private void AppendSharedFilters(StringBuilder whereClause, string query, string store, string paymentProvider, string productSku, string trackingSource, string trackingMedium, string trackingCampaign, string trackingTerm, string trackingContent, string trackingClickId, string? couponCode, string? shippingProvider, string? giftcardCode)
    {
        if (!string.IsNullOrEmpty(query))
        {
            whereClause.Append(" AND (CustomerName LIKE @query OR OrderNumber LIKE @query OR CustomerEmail LIKE @query OR CustomerUsername LIKE @query");
            // A number can only contain digits, so the two numeric columns are converted to text
            // and searched only when the query could match one. LIKE wildcards are let through.
            if (query.All(c => char.IsAsciiDigit(c) || "%_[]^-".Contains(c, StringComparison.Ordinal)))
            {
                whereClause.Append(" OR ReferenceId LIKE @query OR CustomerId LIKE @query");
            }

            // One membership check across the indexed exact matches. Multiple payments
            // or shipments for an order must not multiply its contribution to the totals.
            bool isGuid = Guid.TryParse(query.Trim(), out _);
            if (isGuid) whereClause.Append(" OR UniqueId = @queryUniqueId");
            whereClause.Append(" OR UniqueId IN (SELECT OrderUniqueId FROM EkomOrderPaymentTransactions WHERE TransactionId = @queryExact");
            whereClause.Append(" UNION ALL SELECT OrderUniqueId FROM EkomOrderPayments WHERE TransactionId = @queryExact");
            whereClause.Append(" UNION ALL SELECT OrderUniqueId FROM EkomOrderShipments WHERE TrackingNumber = @queryExact");
            whereClause.Append(" UNION ALL SELECT OrderUniqueId FROM EkomOrderShipments WHERE CarrierShipmentId = @queryExact");
            if (isGuid) whereClause.Append(" UNION ALL SELECT OrderUniqueId FROM EkomOrderPayments WHERE PaymentId = @queryUniqueId");
            whereClause.Append("))");
        }

        if (!string.IsNullOrEmpty(paymentProvider) && Guid.TryParse(paymentProvider, out _))
        {
            if (_databaseFactory.IsSqlite)
            {
                whereClause.Append(" AND json_extract(OrderInfo, '$.PaymentProvider.Key') = @paymentProvider");
            }
            else
            {
                whereClause.Append(" AND JSON_VALUE(OrderInfo, '$.PaymentProvider.Key') = @paymentProvider");
            }
        }

        if (!string.IsNullOrWhiteSpace(couponCode))
        {
            whereClause.Append(_databaseFactory.IsSqlite
                ? " AND json_extract(OrderInfo, '$.Coupon') COLLATE Ekom_ManagerCoupon_OrdinalIgnoreCase = @couponCode"
                : " AND LOWER(JSON_VALUE(OrderInfo, '$.Coupon')) = LOWER(@couponCode)");
        }

        if (Guid.TryParse(shippingProvider, out _))
        {
            whereClause.Append(_databaseFactory.IsSqlite
                ? " AND json_extract(OrderInfo, '$.ShippingProvider.Key') = @shippingProvider"
                : " AND JSON_VALUE(OrderInfo, '$.ShippingProvider.Key') = @shippingProvider");
        }

        if (!string.IsNullOrWhiteSpace(productSku))
        {
            if (_databaseFactory.IsSqlite)
            {
                whereClause.Append(" AND EXISTS (SELECT 1 FROM json_each(OrderInfo, '$.OrderLines') AS orderLines WHERE lower(json_extract(orderLines.value, '$.Product.SKU')) = lower(@productSku))");
            }
            else
            {
                whereClause.Append(" AND EXISTS (SELECT 1 FROM OPENJSON(OrderInfo, '$.OrderLines') WITH (SKU nvarchar(200) '$.Product.SKU') AS orderLines WHERE LOWER(orderLines.SKU) = LOWER(@productSku))");
            }
        }

        if (!string.IsNullOrWhiteSpace(giftcardCode))
        {
            whereClause.Append(_databaseFactory.IsSqlite
                ? " AND EXISTS (SELECT 1 FROM json_each(OrderInfo, '$.Giftcards') AS giftcards WHERE lower(json_extract(giftcards.value, '$.Code')) = lower(@giftcardCode))"
                : " AND EXISTS (SELECT 1 FROM OPENJSON(OrderInfo, '$.Giftcards') WITH (Code nvarchar(max) '$.Code') AS giftcards WHERE LOWER(giftcards.Code) = LOWER(@giftcardCode))");
        }

        AppendTrackingJsonFilter(whereClause, trackingSource, "Source", "trackingSource");
        AppendTrackingJsonFilter(whereClause, trackingMedium, "Medium", "trackingMedium");
        AppendTrackingJsonFilter(whereClause, trackingCampaign, "Campaign", "trackingCampaign");
        AppendTrackingJsonFilter(whereClause, trackingTerm, "Term", "trackingTerm");
        AppendTrackingJsonFilter(whereClause, trackingContent, "Content", "trackingContent");
        AppendTrackingJsonFilter(whereClause, trackingClickId, "ClickId", "trackingClickId");

        if (!string.IsNullOrEmpty(store))
        {
            whereClause.Append(" AND StoreAlias = @store");
        }
    }

    /// <summary>
    /// The view dependent part of the filter, prefixed with AND. Returns null when
    /// <paramref name="inlineStatus"/> is set and the status is not a known value.
    /// </summary>
    // An order that needs review is listed whatever its state: an order that was paid but whose checkout
    // never completed is still a draft, and is exactly what staff need to see.
    private const string NeedsReviewStates = "states:Draft,Open,Closed,Cancelled;;";

    /// <summary>
    /// Whether the status asks for the orders that need review: <c>NeedsReview</c>, alone or followed by
    /// payment and fulfillment statuses (<c>NeedsReview;Paid;Unfulfilled</c>). <paramref name="states"/>
    /// is then the states filter those orders are matched with, otherwise the status as it was given.
    /// </summary>
    private static bool SplitNeedsReview(string orderStatus, out string states)
    {
        states = orderStatus;
        if (orderStatus == NeedsReviewView) states = NeedsReviewStates;
        else if (orderStatus != null && orderStatus.StartsWith(NeedsReviewView + ";", StringComparison.Ordinal)) states = NeedsReviewStates[..^2] + orderStatus[NeedsReviewView.Length..];
        else return false;
        return true;
    }

    private static string? StatusPredicate(string orderStatus, bool inlineStatus)
    {
        var whereClause = new StringBuilder();

        if (SplitNeedsReview(orderStatus, out orderStatus))
        {
            whereClause.Append(" AND EXISTS (SELECT 1 FROM EkomOrderReviews r WHERE r.OrderId = EkomOrders.UniqueId AND r.ResolvedUtc IS NULL)");
        }
        if (Models.Orders.OrderStateQuery.Predicate(orderStatus) is string statePredicate)
        {
            whereClause.Append(" AND ").Append(statePredicate);
        }
        else if (!string.IsNullOrEmpty(orderStatus) && orderStatus != "CompletedOrders" && orderStatus != "AllOrders")
        {
            if (!inlineStatus) whereClause.Append(" AND OrderStatusCol = @orderStatus");
            // Only enum-whitelisted names become SQL literals. Caller input is never interpolated directly.
            else if (Enum.GetNames<OrderStatus>().Contains(orderStatus, StringComparer.Ordinal)) whereClause.Append(" AND OrderStatusCol = '").Append(orderStatus).Append('\'');
            else return null;
        }
        else if (!string.IsNullOrEmpty(orderStatus) && orderStatus == "CompletedOrders" && orderStatus != "AllOrders")
        {
            whereClause.Append(" AND (OrderStatusCol = 'ReadyForDispatch' OR OrderStatusCol = 'OfflinePayment' OR OrderStatusCol = 'ReadyForDispatchWhenStockArrives' OR OrderStatusCol = 'Dispatched' OR OrderStatusCol = 'Closed' OR OrderStatusCol = 'ReadyForPickup')");
        }

        return whereClause.ToString();
    }

    private void ConfigureCouponComparison(DbContext db, string? couponCode)
    {
        if (_databaseFactory.IsSqlite && !string.IsNullOrWhiteSpace(couponCode))
        {
            // Register on each open, including reconnects, without changing built-in SQLite comparisons.
            db.AddInterceptor(new CouponCollationInterceptor());
        }
    }

    private sealed class CouponCollationInterceptor : ConnectionInterceptor
    {
        public override void ConnectionOpened(ConnectionEventData eventData, DbConnection connection)
        {
            ((SqliteConnection)connection).CreateCollation("Ekom_ManagerCoupon_OrdinalIgnoreCase",
                static (left, right) => string.Compare(left, right, StringComparison.OrdinalIgnoreCase));
        }

        public override Task ConnectionOpenedAsync(ConnectionEventData eventData, DbConnection connection, CancellationToken cancellationToken)
        {
            ConnectionOpened(eventData, connection);
            return Task.CompletedTask;
        }
    }

    private void AppendTrackingJsonFilter(StringBuilder whereClause, string value, string propertyName, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (_databaseFactory.IsSqlite)
        {
            whereClause.Append($" AND lower(json_extract(OrderInfo, '$.Tracking.{propertyName}')) = lower(@{parameterName})");
            return;
        }

        whereClause.Append($" AND LOWER(JSON_VALUE(OrderInfo, '$.Tracking.{propertyName}')) = LOWER(@{parameterName})");
    }

    public async Task<List<MostSoldProduct>> MostSoldProducts(DateTime start, DateTime end, string store, string orderStatus, string? currency = null)
    {
        var result = await MostSoldProductsPaged(start, end, store, orderStatus, 1, int.MaxValue, currency).ConfigureAwait(false);

        return result.Products.ToList();
    }

    public async Task<MostSoldProductListData> MostSoldProductsPaged(DateTime start, DateTime end, string store, string orderStatus, int page, int pageSize, string? currency = null)
    {
        string whereClause = "O.OrderInfo IS NOT NULL AND LTRIM(RTRIM(O.OrderInfo)) <> ''" + ManagerCurrencyScope.Predicate(currency, "O.Currency");

        int currentPage = page <= 0 ? 1 : page;
        int currentPageSize = pageSize <= 0 ? 20 : pageSize;
        int offset = (currentPage - 1) * currentPageSize;

        if (Enum.TryParse(orderStatus, out OrderStatus result) && (result == OrderStatus.ReadyForDispatch || result == OrderStatus.Dispatched))
        {
            whereClause += " AND PaidDate >= @startDate AND PaidDate <= @endDate";
        }
        else
        {
            whereClause += " AND CreateDate >= @startDate AND CreateDate <= @endDate";
        }

        if (SplitNeedsReview(orderStatus, out orderStatus))
        {
            whereClause += " AND EXISTS (SELECT 1 FROM EkomOrderReviews r WHERE r.OrderId = O.UniqueId AND r.ResolvedUtc IS NULL)";
        }
        if (Models.Orders.OrderStateQuery.Predicate(orderStatus) is string statePredicate)
        {
            whereClause += " AND " + statePredicate;
        }
        else if (!string.IsNullOrEmpty(orderStatus) && orderStatus != "CompletedOrders" && orderStatus != "AllOrders")
        {
            whereClause += " AND OrderStatusCol = @orderStatus";
        }
        else if (!string.IsNullOrEmpty(orderStatus) && orderStatus == "CompletedOrders")
        {
            whereClause += " AND (OrderStatusCol = 'ReadyForDispatch' OR OrderStatusCol = 'OfflinePayment' OR OrderStatusCol = 'ReadyForDispatchWhenStockArrives' OR OrderStatusCol = 'Dispatched' OR OrderStatusCol = 'Closed' OR OrderStatusCol = 'ReadyForPickup')";
        }

        if (!string.IsNullOrEmpty(store))
        {
            whereClause += " AND StoreAlias = @store";
        }

        var param = new
        {
            startDate = start.Date,
            endDate = end.Date.AddDays(1).AddTicks(-1),
            orderStatus,
            store,
            pageSize = currentPageSize,
            offset
        };

        string baseSql = _databaseFactory.IsSqlite
            ? new StringBuilder(@"SELECT
                MAX(json_extract(OL.value, '$.Product.SKU')) as SKU,
                MAX(json_extract(OL.value, '$.Product.Title')) as Title,
                json_extract(OL.value, '$.Product.Id') as Id,
                SUM(CAST(json_extract(OL.value, '$.Quantity') AS REAL)) AS ProductCount,
                SUM(COALESCE(CAST(json_extract(OL.value, '$.Amount.Value') AS REAL), 0)) AS Total,
                COUNT(*) OVER () AS GroupCount
            FROM
                EkomOrders O
            JOIN
                json_each(O.OrderInfo, '$.OrderLines') AS OL
            WHERE ").ToString()
            : new StringBuilder(@"SELECT
                MAX(OL.SKU) as SKU,
                MAX(OL.Title) as Title,
                OL.Id,
                SUM(OL.Quantity) AS ProductCount,
                SUM(COALESCE(OL.Amount, 0)) AS Total,
                COUNT(*) OVER () AS GroupCount
            FROM
                EkomOrders O
            CROSS APPLY
                OPENJSON (O.OrderInfo, '$.OrderLines')
                WITH (
                    SKU nvarchar(200) '$.Product.SKU',
                    Title nvarchar(200) '$.Product.Title',
                    Id int '$.Product.Id',
                    Quantity decimal(18, 4) '$.Quantity',
                    Amount decimal(18, 4) '$.Amount.Value'
                ) AS OL
            WHERE ").ToString();

        var sqlBuilder = new StringBuilder(baseSql);

        sqlBuilder.Append(whereClause);

        sqlBuilder.Append(_databaseFactory.IsSqlite
            ? " GROUP BY json_extract(OL.value, '$.Product.Id')"
            : " GROUP BY OL.Id");

        string groupedSql = sqlBuilder.ToString();

        string sqlCount = $"SELECT COUNT(*) as Count FROM ({groupedSql}) products";

        sqlBuilder.Append(@"
            ORDER BY
                ProductCount DESC");

        if (_databaseFactory.IsSqlite)
        {
            sqlBuilder.Append(" LIMIT @pageSize OFFSET @offset");
        }
        else
        {
            sqlBuilder.Append(" OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY");
        }

        await using DbContext db = _databaseFactory.GetDatabase();

        // Each row carries the number of products, so the order JSON is unpacked once instead of once more for a count.
        var rows = await db.QueryToListAsync<MostSoldProductRow>(sqlBuilder.ToString(), param).ConfigureAwait(false);
        var products = new List<MostSoldProduct>(rows.Count);
        foreach (var row in rows)
        {
            products.Add(new MostSoldProduct
            {
                SKU = row.SKU,
                Title = row.Title,
                Id = row.Id,
                ProductCount = row.ProductCount,
                Total = row.Total,
            });
        }

        // A page past the end has no row to carry the count.
        int count = rows.Count > 0
            ? rows[0].GroupCount
            : offset == 0 ? 0 : (await db.QueryToListAsync<MostSoldProductTotals>(sqlCount, param).ConfigureAwait(false))[0].Count;

        return new MostSoldProductListData
        {
            Products = products,
            Count = count,
            Page = currentPage,
            PageSize = currentPageSize
        };
    }

    public class MostSoldProductTotals
    {
        public int Count { get; set; }
    }

    private sealed class MostSoldProductRow
    {
        public string SKU { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int Id { get; set; }
        public decimal ProductCount { get; set; }
        public decimal Total { get; set; }
        public int GroupCount { get; set; }
    }

    public object GetStatusList()
    {
        var items = Enum.GetValues(typeof(OrderStatus)).Cast<OrderStatus>();

        return items.Select(x => new
        {
            value = x,
            label = string.Concat(x.ToString().Select(x => Char.IsUpper(x) ? " " + x : x.ToString())),
            enumValue = x.ToString()
        });
    }
}
