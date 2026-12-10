using Ekom.Models;
using Ekom.Models.Manager;
using Ekom.Repositories;
using Ekom.Services;

namespace Ekom.AI.Services;

/// <summary>
/// The order reads the tools are built on. Every read names the store it is for.
/// </summary>
public interface IEkomOrdersRepository
{
    /// <summary>Searches one store's orders.</summary>
    Task<OrderListData> SearchAsync(OrderSearchQuery query, CancellationToken ct);

    /// <summary>Finds one store's orders by exact order number, reference id or unique id.</summary>
    Task<OrderListData> FindIdentifierAsync(string identifier, string store, int page, int pageSize, CancellationToken ct);

    /// <summary>Reads an order of one store, or null when that store has no such order.</summary>
    Task<OrderData?> GetAsync(Guid id, string store, CancellationToken ct);

    /// <summary>Reads an order's activity log. Call only after the order's store was checked.</summary>
    Task<IReadOnlyList<OrderActivityLogEntry>> GetActivityAsync(Guid id, CancellationToken ct);
}

internal sealed class EkomOrdersRepository : IEkomOrdersRepository
{
    private readonly ManagerRepository _orders;
    private readonly IOrderActivityLogService _activity;

    public EkomOrdersRepository(ManagerRepository orders, IOrderActivityLogService activity)
    {
        _orders = orders;
        _activity = activity;
    }

    public async Task<OrderListData> SearchAsync(OrderSearchQuery query, CancellationToken ct)
    {
        var result = await _orders.SearchOrdersAsync(query, ct).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        return result;
    }

    public Task<OrderListData> FindIdentifierAsync(string identifier, string store, int page, int pageSize, CancellationToken ct) =>
        _orders.FindOrdersByIdentifierAsync(identifier, store, page, pageSize, ct);

    public Task<OrderData?> GetAsync(Guid id, string store, CancellationToken ct) =>
        _orders.GetStoreOrderAsync(id, store, ct);

    public Task<IReadOnlyList<OrderActivityLogEntry>> GetActivityAsync(Guid id, CancellationToken ct) =>
        _activity.GetOrderLogsAsync(id, ct);
}
