using Ekom.Events;
using Ekom.Exceptions;
using Ekom.Models;
using Ekom.Models.Orders;
using Ekom.Models.Payments;
using Ekom.Repositories;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.Extensions.Caching.Memory;
using System.Data;
using System.Net;
using System.Text.Json;

namespace Ekom.Services;

internal sealed class OrderStateService : IOrderStateService
{
    private readonly DatabaseFactory _factory;
    private readonly Configuration _configuration;
    private readonly IManagerAccessService _access;
    private readonly IMemoryCache _cache;
    private readonly CheckoutPaymentAttemptService _attempts;
    private readonly Microsoft.AspNetCore.Http.IHttpContextAccessor _http;
    private readonly IEnumerable<IOrderStatusPersistenceHandler> _handlers;
    private readonly ISecurityService? _security;

    public OrderStateService(DatabaseFactory factory, Configuration configuration, IManagerAccessService access,
        IMemoryCache cache, CheckoutPaymentAttemptService attempts, Microsoft.AspNetCore.Http.IHttpContextAccessor http,
        IEnumerable<IOrderStatusPersistenceHandler> handlers, ISecurityService? security = null)
    {
        _security = security;
        _factory = factory; _configuration = configuration; _access = access; _cache = cache;
        _attempts = attempts; _http = http; _handlers = handlers;
    }

    public Task<OrderStatusSnapshot> ChangeAsync(Guid orderId, OrderStateChangeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ChangeCoreAsync(orderId, request, request.ExpectedRevision, actor: null, ct);
    }

    public Task<OrderStatusSnapshot> ChangeAsSystemAsync(Guid orderId, OrderSystemStateChange change, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentException.ThrowIfNullOrWhiteSpace(change.Action, nameof(change));
        // The activity log treats an entry without a user name as the customer's, so a system change must say who made it.
        ArgumentException.ThrowIfNullOrWhiteSpace(change.Actor, nameof(change));
        return ChangeCoreAsync(orderId,
            new OrderStateChangeRequest(change.ExpectedRevision ?? 0, change.Action, change.FulfilledQuantities, change.Notify),
            change.ExpectedRevision, change.Actor.Trim(), ct);
    }

    /// <param name="actor">Null for the signed-in backoffice user, whose access is checked. Otherwise the name of the trusted caller.</param>
    private async Task<OrderStatusSnapshot> ChangeCoreAsync(Guid orderId, OrderStateChangeRequest request, int? expectedRevision,
        string? actor, CancellationToken ct)
    {
        await using var db = _factory.GetDatabase();
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);
        var data = await db.OrderData.SingleOrDefaultAsync(x => x.UniqueId == orderId, ct).ConfigureAwait(false)
            ?? throw new EkomHttpException(HttpStatusCode.NotFound, "Order not found.");
        var manager = actor == null;
        var openingDraft = request.Action == "Open";
        if (manager) EnsureAccess(data.StoreAlias);
        var userName = actor ?? CurrentUserName();
        if (expectedRevision.HasValue && expectedRevision.Value != data.StatusRevision)
            throw new EkomHttpException(HttpStatusCode.Conflict, "The order changed. Reload it before saving.");
        if (!manager && !openingDraft)
            await _attempts.EnsureWriteAllowedAsync(db, orderId, ct).ConfigureAwait(false);
        var previousLegacy = data.OrderStatus;
        var before = data.Status;
        if (!OrderStateRules.Initialize(data, false) || data.Status.RequiresReview)
            throw new EkomHttpException(HttpStatusCode.Conflict, "Historical payment or fulfillment evidence needs review before this order can be changed.");
        var quantities = request.Action == "Fulfill"
            ? new OrderInfo(data).OrderLines.ToDictionary(x => x.Key, x => x.Quantity) : null;
        Apply(data, request, quantities, manager);
        var acceptedAttempt = manager || openingDraft
            ? await CheckoutPaymentAttemptService.CheckStatusChangeAsync(db, orderId, openingDraft, ct).ConfigureAwait(false)
            : null;
        // Only a new fulfillment can close an order from Manager. Other corrections stay independent.
        if (!manager || (request.Action == "Fulfill" && before.FulfillmentStatus != FulfillmentStatus.Fulfilled))
            OrderStateRules.AutoClose(data, _configuration.AutoClosePaidAndFulfilledOrders(data.StoreAlias));
        data.OrderStatusCol = OrderStateRules.Project(data);
        data.StatusRevision = checked(data.StatusRevision + 1);
        data.UpdateDate = DateTime.Now;
        // Only status fields are updated here. Checkout payload, money, and inventory are untouched.
        await WriteStateAsync(db, data, ct).ConfigureAwait(false);
        if (request.Action.StartsWith("Payment", StringComparison.Ordinal) && data.Status.PaymentStatus is { } manualStatus)
        {
            // Manual payment changes join the order's payment history so the calculated status keeps honouring them.
            await db.InsertAsync(OrderPaymentService.ManualTransaction(orderId, manualStatus, userName), token: ct).ConfigureAwait(false);
        }
        foreach (var handler in _handlers)
            if (previousLegacy != data.OrderStatus) await handler.PersistAsync(db, data, previousLegacy.ToString(), ct).ConfigureAwait(false);
        await db.InsertAsync(new OrderActivityLog
        {
            UniqueID = Guid.NewGuid(), Key = orderId, Date = DateTime.Now,
            UserName = userName ?? string.Empty,
            LogType = OrderActivityLogType.Success,
            Log = $"{request.Action}: {before.OrderStatus}/{before.PaymentStatus}/{before.FulfillmentStatus} -> {data.Status.OrderStatus}/{data.Status.PaymentStatus}/{data.Status.FulfillmentStatus}"
                + (acceptedAttempt.HasValue ? $". Manually accepted payment attempt {acceptedAttempt}. Checkout was not replayed." : string.Empty)
                + (request.Action != "Close" && before.OrderStatus != OrderStatus.Closed && data.Status.OrderStatus == OrderStatus.Closed ? ". Closed automatically." : string.Empty),
        }, token: ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        Invalidate(orderId);
        // The manager's "Trigger status events" switch decides whether this change is announced.
        if (request.Notify)
        {
            await OrderEvents.RaiseStatusChangesAsync(this, data,
                new OrderStatuses(before.OrderStatus, before.PaymentStatus, before.FulfillmentStatus), ct).ConfigureAwait(false);
        }
        return data.Status;
    }

    internal static void Apply(OrderData data, OrderStateChangeRequest request,
        IReadOnlyDictionary<Guid, decimal>? lineQuantities, bool manager = false)
    {
        var state = data.Status;
        if (request.Action == "Open")
        {
            if (state.OrderStatus != OrderStatus.Draft) throw Invalid("Only a draft can be opened.");
            if (!manager && state.PaymentStatus != PaymentStatus.Paid) throw Invalid("Only a paid draft can be opened.");
            data.OrderStateCol = nameof(OrderStatus.Open);
            return;
        }
        if (request.Action == "Reopen")
        {
            // A cancelled order can be reopened too: a cancellation made by mistake must be reversible.
            // Either way automatic closing is turned off, so a Paid and Fulfilled order stays Open.
            if (state.OrderStatus != OrderStatus.Closed && state.OrderStatus != OrderStatus.Cancelled)
                throw Invalid("Only a closed or cancelled order can be reopened.");
            data.OrderStateCol = nameof(OrderStatus.Open);
            data.AutoCloseSuppressed = true;
            return;
        }
        if (!manager && state.OrderStatus != OrderStatus.Open) throw Invalid("This action requires an open order.");
        switch (request.Action)
        {
            case "Draft" when manager:
                // A returned order must not become an editable storefront basket.
                if (state.OrderStatus != OrderStatus.Draft)
                    data.OrderStatus = Utilities.OrderStatus.WaitingForPayment;
                data.OrderStateCol = nameof(OrderStatus.Draft);
                return;
            case "PaymentNotStarted" when manager:
            case "PaymentPartiallyRefunded" when manager:
            case "PaymentRefunded" when manager:
            case "PaymentPending":
            case "PaymentAuthorized":
            case "PaymentPaid":
            case "PaymentPartiallyPaid":
            case "PaymentFailed":
            case "PaymentVoided":
                // Manual classification only: never invoke a provider or rewrite payment amounts.
                data.PaymentStateCol = request.Action[7..]; return;
            case "Cancel": data.OrderStateCol = nameof(OrderStatus.Cancelled); return;
            case "Close":
                if (!manager && (state.PaymentStatus != PaymentStatus.Paid || state.FulfillmentStatus != FulfillmentStatus.Fulfilled))
                    throw Invalid("Payment must be Paid and all items fulfilled before closing.");
                data.OrderStateCol = nameof(OrderStatus.Closed); return;
            default:
                ApplyFulfillment(data, request, lineQuantities, state.FulfillmentStatus);
                return;
        }
    }

    private static void ApplyFulfillment(OrderData data, OrderStateChangeRequest request,
        IReadOnlyDictionary<Guid, decimal>? lineQuantities, FulfillmentStatus? previous)
    {
        switch (request.Action)
        {
            case "Unfulfilled":
            case "Picking":
            case "Picked":
            case "Packed":
            case "PartiallyFulfilled":
                // A manual correction replaces the fulfillment summary. Old quantities must
                // not silently restore the previous completion state on the next update.
                if (previous.ToString() != request.Action)
                    data.FulfilledQuantitiesJson = null;
                data.FulfillmentStateCol = request.Action; return;
            case "Fulfill":
                if (lineQuantities == null || lineQuantities.Count == 0 || lineQuantities.Any(x => x.Value <= 0))
                    throw Invalid("The order must contain valid fulfillable quantities.");
                var recorded = OrderStateRules.Quantities(data);
                if (previous == FulfillmentStatus.Fulfilled && recorded.Count == 0)
                    recorded = new Dictionary<Guid, decimal>(lineQuantities);
                var requested = request.FulfilledQuantities ?? lineQuantities;
                if (requested.Any(x => !lineQuantities.ContainsKey(x.Key) || x.Value < 0 || x.Value > lineQuantities[x.Key]
                    || (recorded.TryGetValue(x.Key, out var existing) && x.Value < existing)))
                    throw Invalid("Fulfilled quantities must belong to the order, must not decrease, and cannot exceed ordered quantities.");
                foreach (var pair in requested) recorded[pair.Key] = pair.Value;
                if (recorded.Any(x => !lineQuantities.ContainsKey(x.Key) || x.Value > lineQuantities[x.Key]))
                    throw Invalid("Order lines have changed since fulfillment. Review the recorded quantities.");
                data.FulfilledQuantitiesJson = JsonSerializer.Serialize(recorded);
                data.FulfillmentStateCol = lineQuantities.All(x => recorded.GetValueOrDefault(x.Key) == x.Value)
                    ? nameof(FulfillmentStatus.Fulfilled) : recorded.Any(x => x.Value > 0)
                    ? nameof(FulfillmentStatus.PartiallyFulfilled) : nameof(FulfillmentStatus.Unfulfilled);
                return;
            default: throw Invalid("Unsupported order action.");
        }
    }

    /// <summary>
    /// The signed-in backoffice user. On token-authenticated backoffices the request's identity has no name,
    /// so the security service is asked first.
    /// </summary>
    private string? CurrentUserName()
    {
        var name = _security?.GetAuthenticatedUserName();
        return string.IsNullOrWhiteSpace(name) ? _http.HttpContext?.User?.Identity?.Name : name;
    }

    private static EkomHttpException Invalid(string message) => new(HttpStatusCode.BadRequest, message);
    private void EnsureAccess(string store)
    {
        if (!_access.CanAccessManager() || !_access.CanAccessStore(store))
            throw new EkomHttpException(HttpStatusCode.Forbidden, "You do not have access to this store.");
    }
    private void Invalidate(Guid id) { _cache.Remove(id); _cache.Remove(id.ToString()); }

    public Task<OrderStateMigrationPage> PreviewAsync(int afterReferenceId = 0, CancellationToken ct = default)
        => MigrationPageAsync(afterReferenceId, false, ct);
    public Task<OrderStateMigrationPage> MigrateAsync(int afterReferenceId = 0, CancellationToken ct = default)
        => MigrationPageAsync(afterReferenceId, true, ct);

    // Startup repairs only the old Incomplete mapping, across every store. It must not
    // opt other legacy orders into migration or trigger automatic closing. A marker is
    // written only after every page succeeds; interrupted passes can safely start again.
    internal async Task<int> RepairIncompletePaymentsAsync(CancellationToken ct = default)
    {
        await using var db = _factory.GetDatabase();
        var markers = db.GetTable<OrderPaymentMigrationState>()
            .Where(x => x.Name == OrderPaymentMigrationState.IncompletePaymentStatus);
        if (await markers.AnyAsync(ct).ConfigureAwait(false)) return 0;

        var after = 0;
        var repaired = 0;
        OrderStateMigrationPage page;
        do
        {
            ct.ThrowIfCancellationRequested();
            page = await MigrationPageAsync(after, true, ct, repairOnly: true).ConfigureAwait(false);
            repaired += page.Migrated;
            after = page.NextReferenceId;
        } while (page.HasMore);

        // A crash before this insert leaves no marker. Already committed pages remain
        // idempotent on retry. Serialize the final check/insert for concurrent hosts.
        ct.ThrowIfCancellationRequested();
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);
        if (!await markers.AnyAsync(ct).ConfigureAwait(false))
        {
            await db.InsertAsync(new OrderPaymentMigrationState
            {
                Name = OrderPaymentMigrationState.IncompletePaymentStatus,
                LastReferenceId = after,
                Migrated = repaired,
                UpdatedUtc = DateTime.UtcNow,
            }, token: ct).ConfigureAwait(false);
        }
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return repaired;
    }

    private async Task<OrderStateMigrationPage> MigrationPageAsync(int after, bool apply, CancellationToken ct, bool repairOnly = false)
    {
        if (!repairOnly && !_access.CanAccessManager()) throw new EkomHttpException(HttpStatusCode.Forbidden, "Manager access is required.");
        var stores = repairOnly ? new List<string>() : _access.GetAllowedStoreAliases().ToList();
        await using var db = _factory.GetDatabase();
        await using var transaction = apply ? await db.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false) : null;
        var rows = await db.OrderData.Where(x => ((!repairOnly && x.StatusMappingVersion == 0) || (x.StatusMappingVersion == 1
                && x.OrderStateCol == "Draft" && x.PaymentStateCol == "Pending"
                && (x.OrderStatusCol == "Incomplete" || x.OrderStatusCol == "3")
                && (x.OriginalOrderStatusCol == "Incomplete" || x.OriginalOrderStatusCol == "3")))
                && x.ReferenceId > after && (repairOnly || stores.Contains(x.StoreAlias)))
            .OrderBy(x => x.ReferenceId).Take(101).ToListAsync(ct).ConfigureAwait(false);
        // Old payment providers can store the order id in settings rather than CustomData.
        // An unresolvable legacy payment makes absence of payment evidence inconclusive.
        var legacyPayments = new HashSet<Guid>();
        var unresolvedLegacyPayment = false;
        var legacyTableQuery = _factory.IsSqlServer
            ? "SELECT COUNT(*) FROM sys.tables WHERE name = 'EkomPaymentOrders'"
            : "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'EkomPaymentOrders'";
        if (db.Execute<int>(legacyTableQuery) > 0)
        {
            var oldPayments = await db.GetTable<LegacyPaymentOrderRow>()
                .Where(x => !db.GetTable<OrderPayment>().Any(p => p.PaymentId == x.UniqueId))
                .ToListAsync(ct).ConfigureAwait(false);
            foreach (var payment in oldPayments)
            {
                var orderId = LegacyPaymentMigrationService.ResolveOrderId(payment);
                if (orderId.HasValue) legacyPayments.Add(orderId.Value);
                else unresolvedLegacyPayment = true;
            }
        }
        var items = new List<OrderStateMigrationItem>();
        var changed = new List<Guid>();
        foreach (var row in rows.Take(100))
        {
            var repair = row.StatusMappingVersion != 0;
            var mapped = row.Status;
            var eligible = !mapped.RequiresReview;
            if (eligible)
            {
                var locked = await CheckoutPaymentAttemptService.ReadManagerLockStatusAsync(db, row.UniqueId, ct).ConfigureAwait(false);
                eligible = !locked.HasLock && (locked.AttemptState == null
                    || locked.AttemptState == nameof(CheckoutPaymentAttemptState.Released)
                    || locked.AttemptState == nameof(CheckoutPaymentAttemptState.Completed));
            }
            var incomplete = row.OrderStatusCol is "Incomplete" or "3";
            var paymentEvidence = incomplete && (row.PaidDate.HasValue || unresolvedLegacyPayment
                || legacyPayments.Contains(row.UniqueId)
                || await db.GetTable<CheckoutPaymentAttemptData>().AnyAsync(x => x.OrderId == row.UniqueId, ct).ConfigureAwait(false)
                || await db.GetTable<OrderPayment>().AnyAsync(x => x.OrderUniqueId == row.UniqueId, ct).ConfigureAwait(false)
                || await db.GetTable<OrderPaymentTransaction>().AnyAsync(x => x.OrderUniqueId == row.UniqueId, ct).ConfigureAwait(false));
            if (repair)
            {
                // Never infer "not started" from the original status alone, or overwrite later work.
                eligible &= !paymentEvidence && row.FulfillmentStateCol == "Unfulfilled"
                    && string.IsNullOrWhiteSpace(row.FulfilledQuantitiesJson)
                    && !await db.OrderActivityLog.AnyAsync(x => x.Key == row.UniqueId, ct).ConfigureAwait(false);
            }
            // Preview the same effective state and revision that backfill will persist.
            if (eligible)
            {
                if (repair) row.PaymentStateCol = nameof(PaymentStatus.NotStarted);
                else
                {
                    OrderStateRules.Initialize(row, _configuration.AutoClosePaidAndFulfilledOrders(row.StoreAlias));
                    if (paymentEvidence && row.PaymentStateCol == nameof(PaymentStatus.NotStarted))
                        row.PaymentStateCol = nameof(PaymentStatus.Pending);
                }
                row.StatusRevision = checked(row.StatusRevision + 1);
            }
            items.Add(new(row.UniqueId, row.ReferenceId, row.Status, eligible));
            if (!apply || !eligible) continue;
            await WriteStateAsync(db, row, ct).ConfigureAwait(false);
            changed.Add(row.UniqueId);
        }
        if (transaction != null) await transaction.CommitAsync(ct).ConfigureAwait(false);
        foreach (var id in changed) Invalidate(id);
        // No checkout, stock, payment, email, event or plugin replay during backfill.
        return new(items, items.LastOrDefault()?.ReferenceId ?? after, rows.Count > 100, changed.Count);
    }

    internal static Task<int> WriteStateAsync(DbContext db, OrderData data, CancellationToken ct)
        => db.OrderData.Where(x => x.UniqueId == data.UniqueId)
            .Set(x => x.OrderStateCol, data.OrderStateCol).Set(x => x.PaymentStateCol, data.PaymentStateCol)
            .Set(x => x.FulfillmentStateCol, data.FulfillmentStateCol).Set(x => x.OriginalOrderStatusCol, data.OriginalOrderStatusCol)
            .Set(x => x.FulfilledQuantitiesJson, data.FulfilledQuantitiesJson).Set(x => x.StatusMappingVersion, data.StatusMappingVersion)
            .Set(x => x.StatusRevision, data.StatusRevision).Set(x => x.AutoCloseSuppressed, data.AutoCloseSuppressed)
            .Set(x => x.OrderStatusCol, data.OrderStatusCol).Set(x => x.UpdateDate, data.UpdateDate).UpdateAsync(ct);
}
