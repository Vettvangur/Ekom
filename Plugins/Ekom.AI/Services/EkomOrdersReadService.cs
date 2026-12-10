using Ekom.AI.Models;
using Ekom.Models;
using Ekom.Models.Manager;
using Ekom.Utilities;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace Ekom.AI.Services;

/// <summary>Thrown when a tool is used that the site has not switched on.</summary>
public sealed class EkomAIFeatureDisabledException : InvalidOperationException
{
    /// <summary>ctor</summary>
    public EkomAIFeatureDisabledException()
    {
    }

    /// <summary>ctor</summary>
    public EkomAIFeatureDisabledException(string message)
        : base(message)
    {
    }

    /// <summary>ctor</summary>
    public EkomAIFeatureDisabledException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Read-only order lookups for the AI tools. Every call authorises the current backoffice user
/// for the requested store before any order data is read, and returns only the listed fields.
/// </summary>
public sealed class EkomOrdersReadService
{
    internal const int MaxPage = 10000;
    internal const int MaxPageSize = 50;
    internal const int MaxRangeDays = 93;
    internal const int DefaultRangeDays = 30;
    internal const int MaxLines = 100;
    internal const int MaxMessageLength = 2000;
    internal const int MaxUserNameLength = 200;
    private const string DateFormat = "yyyy-MM-dd";

    private readonly IEkomOrdersAuthorization _authorization;
    private readonly IEkomOrdersRepository _repository;
    private readonly IOptions<EkomAIOptions> _options;
    private readonly TimeProvider _time;

    /// <summary>ctor</summary>
    public EkomOrdersReadService(
        IEkomOrdersAuthorization authorization,
        IEkomOrdersRepository repository,
        IOptions<EkomAIOptions> options,
        TimeProvider? time = null)
    {
        _authorization = authorization;
        _repository = repository;
        _options = options;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>Searches one store's orders by identifier, or by date range and filters.</summary>
    public async Task<EkomOrderSearchResult> SearchAsync(EkomOrderSearchArgs args, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(args);

        var store = _authorization.EnsureStoreAccess(args.Store);
        ValidatePage(args.Page, args.PageSize);

        if (args.Identifier?.Length > 200 || args.Query?.Length > 200 || args.Sku?.Length > 100
            || (args.Status is not null && !Enum.GetNames<OrderStatus>().Contains(args.Status, StringComparer.Ordinal)))
        {
            throw new ArgumentException("Use a valid Ekom order status name, search text of at most 200 characters and a SKU of at most 100 characters.");
        }

        var identifier = args.Identifier?.Trim();
        var query = args.Query?.Trim();

        // A bare number or UUID is an order reference: look it up exactly instead of inside a date range.
        if (string.IsNullOrEmpty(identifier) && !string.IsNullOrEmpty(query)
            && (query.All(char.IsAsciiDigit) || Guid.TryParse(query, out _)))
        {
            identifier = query;
        }

        if (!string.IsNullOrEmpty(identifier))
        {
            var matches = await _repository.FindIdentifierAsync(identifier, store, args.Page, args.PageSize, ct).ConfigureAwait(false);

            return new EkomOrderSearchResult(store, Summaries(matches.Orders, store, args.PageSize), args.Page, args.PageSize, matches.Count, "None");
        }

        // Ekom stamps orders with the server's local time, so "today" is the server's local date.
        var today = DateOnly.FromDateTime(_time.GetLocalNow().DateTime);
        var fromText = ResolveDate(args.From, today.AddDays(1 - DefaultRangeDays), today);
        var toText = ResolveDate(args.To, today, today);

        if (!DateOnly.TryParseExact(fromText, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var from)
            || !DateOnly.TryParseExact(toText, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var to)
            || to < from || to.DayNumber - from.DayNumber >= MaxRangeDays || to == DateOnly.MaxValue)
        {
            throw new ArgumentException("Use dates in the form yyyy-MM-dd and a range of at most 93 days, counting both end days.");
        }

        var result = await _repository.SearchAsync(new OrderSearchQuery
        {
            Start = from.ToDateTime(TimeOnly.MinValue),
            End = to.ToDateTime(TimeOnly.MinValue),
            Query = query,
            Store = store,
            OrderStatus = args.Status ?? "AllOrders",
            ProductSku = args.Sku?.Trim(),
            Page = args.Page,
            PageSize = args.PageSize,
        }, ct).ConfigureAwait(false);

        return new EkomOrderSearchResult(store, Summaries(result.Orders, store, args.PageSize), args.Page, args.PageSize, result.Count,
            args.Status is nameof(OrderStatus.ReadyForDispatch) or nameof(OrderStatus.Dispatched) ? "PaidDate" : "CreateDate",
            fromText, toText);
    }

    /// <summary>Reads one order of a store. Null when the store has no such order.</summary>
    public async Task<EkomOrderDetailsResult?> GetAsync(EkomOrderDetailsArgs args, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(args);

        var store = _authorization.EnsureStoreAccess(args.Store);
        var row = await GetStoreOrderAsync(args.OrderId, store, ct).ConfigureAwait(false);

        if (row is null)
        {
            return null;
        }

        var order = new OrderInfo(row);

        // The saved snapshot names its store as well; it has to agree with the row.
        if (!IsStore(order.StoreInfo?.Alias, store))
        {
            return null;
        }

        var lines = order.OrderLines
            .Take(MaxLines)
            .Select(line => new EkomOrderLineSummary(Sku(line), Title(line, store), line.Quantity, line.Amount.WithVat.Value))
            .ToArray();

        return new EkomOrderDetailsResult(Summary(row), lines, order.OrderLines.Count, order.OrderLines.Count > lines.Length);
    }

    /// <summary>Reads one page of an order's activity log. Null when the store has no such order.</summary>
    public async Task<EkomOrderActivityResult?> ActivityAsync(EkomOrderActivityArgs args, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(args);

        var store = _authorization.EnsureStoreAccess(args.Store);

        if (!_options.Value.IncludeActivityLog)
        {
            throw new EkomAIFeatureDisabledException("The order activity log is not enabled for AI tools on this site.");
        }

        ValidatePage(args.Page, args.PageSize);

        if (await GetStoreOrderAsync(args.OrderId, store, ct).ConfigureAwait(false) is null)
        {
            return null;
        }

        // The log is keyed by order id alone, so it is only read once the order's store is confirmed.
        var logs = await _repository.GetActivityAsync(args.OrderId, ct).ConfigureAwait(false);
        var entries = logs
            .OrderByDescending(entry => entry.Date)
            .Skip((args.Page - 1) * args.PageSize)
            .Take(args.PageSize)
            .Select(entry =>
            {
                var message = entry.Message ?? string.Empty;
                return new EkomOrderActivityItem(entry.Date, entry.LogType.ToString(),
                    Clip(entry.UserName ?? string.Empty, MaxUserNameLength), Clip(message, MaxMessageLength), message.Length > MaxMessageLength);
            })
            .ToArray();

        return new EkomOrderActivityResult(args.OrderId, entries, args.Page, args.PageSize, logs.Count);
    }

    private async Task<OrderData?> GetStoreOrderAsync(Guid id, string store, CancellationToken ct)
    {
        if (id == Guid.Empty)
        {
            return null;
        }

        var order = await _repository.GetAsync(id, store, ct).ConfigureAwait(false);

        return order is not null && order.UniqueId == id && IsStore(order.StoreAlias, store) ? order : null;
    }

    /// <summary>
    /// Projects the rows, failing closed (counts included) if a row of another store ever comes back.
    /// </summary>
    private EkomOrderSummary[] Summaries(IEnumerable<OrderData>? rows, string store, int pageSize)
    {
        var orders = rows?.ToArray() ?? Array.Empty<OrderData>();

        if (orders.Any(order => !IsStore(order.StoreAlias, store)))
        {
            throw new UnauthorizedAccessException("The order search returned a row of another store.");
        }

        return orders.Take(pageSize).Select(Summary).ToArray();
    }

    private EkomOrderSummary Summary(OrderData row)
    {
        bool contact = _options.Value.IncludeCustomerContact;

        return new EkomOrderSummary(row.UniqueId, row.OrderNumber, row.ReferenceId, row.StoreAlias, row.OrderStatusCol,
            row.OrderStateCol, row.PaymentStateCol, row.FulfillmentStateCol,
            row.CreateDate, row.UpdateDate, row.PaidDate, row.TotalAmount, row.Currency,
            contact ? row.CustomerName : null, contact ? row.CustomerEmail : null);
    }

    private static string? Sku(IOrderLine line) =>
        !string.IsNullOrWhiteSpace(line.Variant?.SKU) ? line.Variant.SKU : line.Product?.SKU;

    private static string? Title(IOrderLine line, string store)
    {
        var title = line.Product?.Title;

        // Older snapshots have no frozen title; the product's stored properties still do.
        if (string.IsNullOrWhiteSpace(title))
        {
            title = line.Product?.Properties?.GetPropertyValue("title", store, fallback: true);
        }

        return string.IsNullOrWhiteSpace(title) ? null : Clip(title, 300);
    }

    private static string ResolveDate(string? value, DateOnly fallback, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback.ToString(DateFormat, CultureInfo.InvariantCulture);
        }

        value = value.Trim();

        return value.Equals("today", StringComparison.OrdinalIgnoreCase)
            ? today.ToString(DateFormat, CultureInfo.InvariantCulture)
            : value;
    }

    private static bool IsStore(string? alias, string store) => string.Equals(alias, store, StringComparison.OrdinalIgnoreCase);

    private static string Clip(string value, int length) => value.Length > length ? value[..length] : value;

    private static void ValidatePage(int page, int size)
    {
        if (page is < 1 or > MaxPage || size is < 1 or > MaxPageSize)
        {
            throw new ArgumentException("The page number must be 1 to 10000 and the page size 1 to 50.");
        }
    }
}
