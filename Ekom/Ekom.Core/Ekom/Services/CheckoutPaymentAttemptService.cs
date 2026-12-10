using Ekom.Exceptions;
using Ekom.Models;
using Ekom.Repositories;
using Ekom.Utilities;
using OrderStateRules = Ekom.Models.Orders.OrderStateRules;
using LinqToDB;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Data;
using System.Globalization;
using System.Net;

namespace Ekom.Services;

internal sealed partial class CheckoutPaymentAttemptService
{
    private readonly DatabaseFactory _factory;
    private readonly IStockReservationService _stock;
    private readonly ActivityLogRepository _activity;
    private readonly ILogger<CheckoutPaymentAttemptService> _logger;
    private readonly IMemoryCache _cache;
    private readonly ICheckoutGiftcardReservations? _giftcards;
    private readonly IOrderStatusPersistenceHandler[] _statusPersistenceHandlers;

    public CheckoutPaymentAttemptService(DatabaseFactory factory, IStockReservationService stock,
        ActivityLogRepository activity, ILogger<CheckoutPaymentAttemptService> logger,
        IMemoryCache cache, ICheckoutGiftcardReservations? giftcards = null,
        IEnumerable<IOrderStatusPersistenceHandler>? statusPersistenceHandlers = null)
    {
        _factory = factory;
        _stock = stock;
        _activity = activity;
        _logger = logger;
        _cache = cache;
        _giftcards = giftcards;
        _statusPersistenceHandlers = statusPersistenceHandlers?.ToArray() ?? Array.Empty<IOrderStatusPersistenceHandler>();
    }

    public Task<CheckoutPaymentOperationScope> BeginCheckoutAsync(IOrderInfo order, CancellationToken ct = default)
        => RecordLockedAsync(order.UniqueId, "payment", () => BeginCheckoutCoreAsync(order, ct));

    private async Task<CheckoutPaymentOperationScope> BeginCheckoutCoreAsync(IOrderInfo order, CancellationToken ct)
    {
        var scope = await AcquireAsync(order.UniqueId, ct).ConfigureAwait(false);
        try
        {
            using var activation = scope.Enter();
            await using var db = _factory.GetDatabase();
            var data = await ReadOrderAsync(db, order.UniqueId, ct).ConfigureAwait(false);
            if (await RequiresReconciliationAsync(db, order.UniqueId, ct).ConfigureAwait(false))
                throw Conflict("A payment callback requires manual reconciliation before checkout.", CheckoutConflictReason.PaymentReview);
            if (await IsPaidOrCompletedAsync(db, data, ct).ConfigureAwait(false))
                throw Conflict("Paid or completed orders cannot start another payment attempt.", CheckoutConflictReason.Completed);
            var active = await ReadActiveAsync(db, order.UniqueId, ct).ConfigureAwait(false);
            if (active != null && active.State != CheckoutPaymentAttemptState.Released)
            {
                if (active.State == CheckoutPaymentAttemptState.Completed)
                    throw Conflict("The current payment attempt is completed.", CheckoutConflictReason.Completed);
                if (active.State == CheckoutPaymentAttemptState.CompletionPending ||
                    active.State == CheckoutPaymentAttemptState.ReconciliationRequired)
                    throw Conflict("Payment requires reconciliation before retrying checkout.", CheckoutConflictReason.PaymentReview);
                // Paying again replaces an open attempt, as a basket edit does. A customer who left the
                // payment page with the back button has no other way to end it. A payment that still
                // arrives for the replaced attempt is sent to reconciliation.
                var resetReason = active.State switch
                {
                    CheckoutPaymentAttemptState.Preparing => "Unsubmitted attempt before checkout retry",
                    CheckoutPaymentAttemptState.Submitted => "Open payment attempt replaced by a new payment",
                    _ => "Release-pending attempt before checkout retry",
                };
                data = await ReleaseOwnedAsync(db, scope, active, data, resetReason, ct).ConfigureAwait(false);
                Apply(order, data);
            }
            else if (await HasOwnedHoldsAsync(db, data, ct).ConfigureAwait(false) || HasClaims(ReadGiftcards(data.OrderInfo)))
            {
                data = await ReleaseOwnedAsync(db, scope, null, data, "Legacy holds before checkout retry", ct).ConfigureAwait(false);
                Apply(order, data);
            }

            // The caller may have fetched this cart before a different node's
            // edit committed. Always refresh under the acquired owner before
            // checkout's customer/provider mutations can save that stale cart.
            Apply(order, data);

            var attemptId = Guid.NewGuid();
            scope.AttemptId = attemptId;
            scope.IsCheckout = true;
            await using (var transaction = await db.BeginTransactionAsync().ConfigureAwait(false))
            {
                try
                {
                    await db.InsertAsync(new CheckoutPaymentAttemptData
                    {
                        AttemptId = attemptId, OrderId = order.UniqueId,
                        State = CheckoutPaymentAttemptState.Preparing, CreatedUtc = DateTime.UtcNow,
                    }, token: ct).ConfigureAwait(false);
                    var changed = await db.GetTable<CheckoutPaymentOperationData>()
                        .Where(x => x.OrderId == scope.OrderId && x.Owner == scope.Owner)
                        .Set(x => x.ActiveAttemptId, (Guid?)attemptId).UpdateAsync(ct).ConfigureAwait(false);
                    if (changed != 1) throw Conflict("Checkout ownership changed.");
                    scope.PreserveOwnership = true;
                    ct.ThrowIfCancellationRequested();
                    await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
                    scope.PreserveOwnership = false;
                }
                catch
                {
                    await ResolveLocalTransactionFailureAsync(transaction, scope).ConfigureAwait(false);
                    throw;
                }
            }

            var selections = ReadGiftcards(data.OrderInfo);
            if (_giftcards != null && selections.Count > 0)
            {
                ct.ThrowIfCancellationRequested();
                // Persist renewed claims before any provider invocation. Uncertain writes
                // retain ownership so another node cannot release unknown external holds.
                scope.PreserveOwnership = true;
                var recovery = new GiftcardReservationRecoveryData
                {
                    AttemptId = attemptId, OrderId = order.UniqueId, Owner = scope.Owner,
                    Revision = Guid.NewGuid(), State = GiftcardReservationRecoveryState.Pending,
                    PreparationOwner = CheckoutPreparationScope.Current?.Ownership.OrderId == order.UniqueId
                        ? CheckoutPreparationScope.Current.Ownership.Owner : null,
                    SelectionsJson = JObject.Parse(data.OrderInfo)[nameof(OrderInfo.Giftcards)]?.ToString(Formatting.None) ?? "[]",
                    EvidenceJson = JsonConvert.SerializeObject(new GiftcardReservationFailure { OrderId = order.UniqueId, AttemptId = attemptId }),
                    Reason = "Reservation invocation pending; external effects not yet known",
                    CreatedUtc = DateTime.UtcNow, UpdatedUtc = DateTime.UtcNow,
                };
                // Commit the intent before crossing the integration boundary. A process
                // death from this point onward must remain visible without an owner flag.
                await using (var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false))
                {
                    if (!await db.GetTable<CheckoutPaymentOperationData>().AnyAsync(x => x.OrderId == scope.OrderId &&
                        x.Owner == scope.Owner && x.ActiveAttemptId == attemptId, ct).ConfigureAwait(false) ||
                        !await db.GetTable<CheckoutPaymentAttemptData>().AnyAsync(x => x.OrderId == scope.OrderId &&
                            x.AttemptId == attemptId && x.State == CheckoutPaymentAttemptState.Preparing && x.SubmittedUtc == null, ct).ConfigureAwait(false))
                        throw Conflict("Checkout ownership changed before giftcard reservation.");
                    await db.InsertAsync(recovery, token: ct).ConfigureAwait(false);
                    await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
                }
                IReadOnlyList<Giftcard> renewed;
                try
                {
                    renewed = await _giftcards.ReserveAsync(order.UniqueId, attemptId, selections, ct).ConfigureAwait(false);
                }
                catch (GiftcardReservationRejectedException)
                {
                    // Only this explicit integration guarantee proves the failed reserve
                    // left all external holds unchanged. Restore the pre-reserve attempt
                    // pointer and keep the purchase/claim metadata intact. Ordinary scope
                    // cleanup would release prior claims using the rejected attempt's ID.
                    await using var transaction = await db.BeginTransactionAsync().ConfigureAwait(false);
                    await UpdateGiftcardRecoveryAsync(db, scope, recovery, GiftcardReservationRecoveryState.Resolved,
                        JsonConvert.SerializeObject(new GiftcardReservationFailure
                        {
                            OrderId = order.UniqueId, AttemptId = attemptId,
                            Outcome = GiftcardReservationFailureOutcome.NoEffects, AllEffectsAccountedFor = true,
                        }), "Adapter guaranteed failed reservation had no effects", CancellationToken.None).ConfigureAwait(false);
                    var restored = await db.GetTable<CheckoutPaymentOperationData>()
                        .Where(x => x.OrderId == scope.OrderId && x.Owner == scope.Owner && x.ActiveAttemptId == attemptId)
                        .Set(x => x.ActiveAttemptId, active == null ? (Guid?)null : active.AttemptId)
                        .UpdateAsync(CancellationToken.None).ConfigureAwait(false);
                    if (restored != 1) throw Conflict("Checkout ownership changed.");
                    var closed = await db.GetTable<CheckoutPaymentAttemptData>().Where(x => x.OrderId == order.UniqueId && x.AttemptId == attemptId &&
                            x.State == CheckoutPaymentAttemptState.Preparing && x.SubmittedUtc == null)
                        .Set(x => x.State, CheckoutPaymentAttemptState.Released)
                        .Set(x => x.ClosedUtc, (DateTime?)DateTime.UtcNow)
                        .UpdateAsync(CancellationToken.None).ConfigureAwait(false);
                    if (closed != 1) throw Conflict("Payment attempt changed during rejected reservation cleanup.");
                    await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
                    scope.IsCheckout = false;
                    scope.AttemptId = null;
                    scope.PreserveOwnership = false;
                    throw;
                }
                catch (GiftcardReservationFailureException ex)
                {
                    await UpdateGiftcardRecoveryAsync(db, scope, recovery, GiftcardReservationRecoveryState.Unresolved,
                        CaptureGiftcardFailure(recovery, ex.Failure), "Reservation failed with integration evidence; cleanup requires verification",
                        CancellationToken.None).ConfigureAwait(false);
                    if (!await CompleteFailedGiftcardRecoveryAsync(db, scope, recovery, CancellationToken.None).ConfigureAwait(false))
                        await ReconciliationAsync(order.UniqueId, attemptId, "Giftcard reservation effects or checkout ownership remain unresolved", false).ConfigureAwait(false);
                    throw;
                }
                catch (Exception ex)
                {
                    await UpdateGiftcardRecoveryAsync(db, scope, recovery, GiftcardReservationRecoveryState.Unresolved,
                        recovery.EvidenceJson, "Reservation failed without an effects guarantee: " + ex.GetType().Name,
                        CancellationToken.None).ConfigureAwait(false);
                    await ReconciliationAsync(order.UniqueId, attemptId, "Giftcard reservation failed without an effects guarantee", false).ConfigureAwait(false);
                    throw;
                }
                // Capture returned claims before validation and order persistence, both
                // of which can fail after external effects have already occurred.
                await UpdateGiftcardRecoveryAsync(db, scope, recovery, GiftcardReservationRecoveryState.Unresolved,
                    CaptureGiftcardFailure(recovery, ReturnedGiftcardEvidence(order.UniqueId, attemptId, renewed)),
                    "Reservation returned; metadata not yet durably accepted", CancellationToken.None).ConfigureAwait(false);
                if (HasSettledGiftcards(renewed))
                {
                    await ReconciliationAsync(order.UniqueId, attemptId, "Giftcard reserve returned redeemed or settled selection", false).ConfigureAwait(false);
                    throw Conflict("A redeemed or settled giftcard requires reconciliation before another payment can be submitted.", CheckoutConflictReason.PaymentReview);
                }
                var json = JObject.Parse(data.OrderInfo);
                json[nameof(OrderInfo.Giftcards)] = JArray.FromObject(renewed);
                data.OrderInfo = json.ToString(Formatting.None);
                await using (var transaction = await db.BeginTransactionAsync().ConfigureAwait(false))
                {
                    await SaveOrderAsync(db, scope, data, CancellationToken.None).ConfigureAwait(false);
                    await UpdateGiftcardRecoveryAsync(db, scope, recovery, GiftcardReservationRecoveryState.Accepted,
                        recovery.EvidenceJson, "Reservation metadata durably accepted by preparing attempt", CancellationToken.None).ConfigureAwait(false);
                    await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
                }
                Apply(order, data);
                scope.PreserveOwnership = false;
            }
            ct.ThrowIfCancellationRequested();
            return scope;
        }
        catch
        {
            await scope.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    public async Task<Guid> SubmitAsync(IOrderInfo order, CancellationToken ct = default)
    {
        var attemptId = await SubmitOwnedAsync(order, ct).ConfigureAwait(false);
        // The caller may invoke the gateway only after all local transaction/connection
        // disposal has succeeded. A throw before this point leaves compensation enabled.
        CheckoutPaymentOperationScope.Current!.SubmissionInProgress = false;
        return attemptId;
    }

    private async Task<Guid> SubmitOwnedAsync(IOrderInfo order, CancellationToken ct)
    {
        var scope = CheckoutPaymentOperationScope.Current;
        if (scope == null || !scope.IsCheckout || scope.OrderId != order.UniqueId || scope.AttemptId == null)
            throw Conflict("Submitting payment requires the current checkout operation scope.");
        await using var db = _factory.GetDatabase();
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);
        await EnsureWriteAllowedAsync(db, order.UniqueId, ct).ConfigureAwait(false);
        var data = await ReadOrderAsync(db, order.UniqueId, ct).ConfigureAwait(false);
        if (await IsPaidOrCompletedAsync(db, data, ct).ConfigureAwait(false))
            throw Conflict("The order is already paid or completed.", CheckoutConflictReason.Completed);
        var actual = JsonConvert.SerializeObject(order, EkomJsonDotNet.Settings);
        if (!SamePurchase(data.OrderInfo, actual))
            throw Conflict("The submitted order differs from its persisted purchase. Save it before payment.");
        var active = await ReadActiveAsync(db, order.UniqueId, ct).ConfigureAwait(false);
        if (active?.AttemptId != scope.AttemptId || active.State != CheckoutPaymentAttemptState.Preparing)
            throw Conflict("Only the current preparing payment attempt may be submitted.");
        var ids = ReadIds(data.OrderInfo).Distinct(StringComparer.Ordinal).ToList();
        if (!await HoldsActiveAsync(db, ids, false, ct).ConfigureAwait(false))
            throw Conflict("Payment reservations expired or closed before submission.");
        scope.SubmissionInProgress = true;
        scope.PreserveOwnership = true;
        try
        {
            DateTime? deadline = null;
            if (ids.Count > 0)
            {
                deadline = await db.GetTable<StockReservationData>().Where(x => ids.Contains(x.Id))
                    .MinAsync(x => (DateTime?)x.ExpiresUtc, ct).ConfigureAwait(false);
                if (deadline == null) throw Conflict("Payment reservations disappeared before submission.");
                var now = DateTime.UtcNow;
                var orderId = order.UniqueId.ToString();
                var aligned = await db.GetTable<StockReservationData>()
                    .Where(x => ids.Contains(x.Id) && x.OrderId == orderId && x.State == StockReservationState.Active && x.ExpiresUtc > now)
                    .Set(x => x.ExpiresUtc, deadline.Value).UpdateAsync(ct).ConfigureAwait(false);
                if (aligned != ids.Count) throw Conflict("Payment reservations changed before submission.");
            }
            else
            {
                // No hold ends this attempt, so without a deadline an abandoned payment keeps the basket busy until it is edited.
                deadline = DateTime.UtcNow + Configuration.Instance.GetReservationTimeout(order.StoreInfo.Alias);
            }
            var updated = await db.GetTable<CheckoutPaymentAttemptData>()
                .Where(x => x.AttemptId == active.AttemptId && x.State == CheckoutPaymentAttemptState.Preparing)
                .Set(x => x.SubmittedOrderData, JsonConvert.SerializeObject(data))
                .Set(x => x.SubmittedOrderInfo, data.OrderInfo)
                .Set(x => x.ReservationIds, JsonConvert.SerializeObject(ids))
                .Set(x => x.SubmittedUtc, (DateTime?)DateTime.UtcNow)
                .Set(x => x.ExpiresUtc, deadline)
                .Set(x => x.State, CheckoutPaymentAttemptState.Submitted)
                .UpdateAsync(ct).ConfigureAwait(false);
            if (updated != 1) throw Conflict("The payment attempt changed before submission.");
            ct.ThrowIfCancellationRequested();
            await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
            scope.PreserveOwnership = false;
            return active.AttemptId;
        }
        catch
        {
            await ResolveLocalTransactionFailureAsync(transaction, scope).ConfigureAwait(false);
            throw;
        }
    }

    // These transactions contain local writes only. A canceled/failed commit may
    // already be durable; end the transaction before probing on a fresh connection.
    // Failed rollback or an unreadable/inconsistent outcome must retain the fence.
    private async Task ResolveLocalTransactionFailureAsync(LinqToDB.Data.DataConnectionTransaction transaction,
        CheckoutPaymentOperationScope scope)
    {
        scope.PreserveOwnership = true;
        try
        {
            await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            await using var probe = _factory.GetDatabase();
            var operation = await probe.GetTable<CheckoutPaymentOperationData>()
                .SingleAsync(x => x.OrderId == scope.OrderId, CancellationToken.None).ConfigureAwait(false);
            if (operation.Owner != scope.Owner) return;
            var active = await ReadActiveAsync(probe, scope.OrderId, CancellationToken.None).ConfigureAwait(false);
            if (active == null && operation.ActiveAttemptId == null || active != null &&
                (active.State == CheckoutPaymentAttemptState.Released || active.AttemptId == scope.AttemptId &&
                    active.State is CheckoutPaymentAttemptState.Preparing or CheckoutPaymentAttemptState.Submitted))
                scope.PreserveOwnership = false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Checkout transaction outcome could not be resolved. OrderId: {OrderId}; FailureType: {FailureType}",
                scope.OrderId, ex.GetType().Name);
        }
    }

    public async Task<OrderData?> GetSubmittedOrderAsync(Guid orderId, Guid attemptId, CancellationToken ct = default)
    {
        await using var db = _factory.GetDatabase();
        var snapshot = await db.GetTable<CheckoutPaymentAttemptData>()
            .Where(x => x.OrderId == orderId && x.AttemptId == attemptId)
            .Select(x => x.SubmittedOrderData).SingleOrDefaultAsync(ct).ConfigureAwait(false);
        if (snapshot == null) return null;
        var data = JsonConvert.DeserializeObject<OrderData>(snapshot);
        return data?.UniqueId == orderId ? data : null;
    }

    public Task<OrderData?> ReleaseAsync(Guid orderId, Guid? attemptId, string reason, CancellationToken ct = default)
        => ReleaseAsync(orderId, attemptId, reason, null, ct);

    /// <param name="detail">How the release was triggered, appended to the order activity entry.</param>
    public async Task<OrderData?> ReleaseAsync(Guid orderId, Guid? attemptId, string reason, string? detail, CancellationToken ct = default)
    {
        _logger.LogDebug("Payment release requested. OrderId: {OrderId}; AttemptId: {AttemptId}; Reason: {Reason}", orderId, attemptId, reason);
        CheckoutPaymentOperationScope scope;
        try
        {
            scope = await AcquireAsync(orderId, ct).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await LogAsync(orderId, $"Payment release blocked; attempt={attemptId}; reason={reason}; outcome=Blocked; FailureType={ex.GetType().Name}", OrderActivityLogType.Alert).ConfigureAwait(false);
            throw;
        }
        await using var ownership = scope;
        using var activation = scope.Enter();
        await using var db = _factory.GetDatabase();
        var data = await ReadOrderAsync(db, orderId, ct).ConfigureAwait(false);
        var active = await ReadActiveAsync(db, orderId, ct).ConfigureAwait(false);
        if ((active != null && active.AttemptId != attemptId) || (active == null && attemptId != null))
        {
            await LogAsync(orderId, $"Payment release ignored: stale or missing attempt token; attempt={attemptId}; reason={reason}; outcome=StaleSkipped{DetailSuffix(detail)}").ConfigureAwait(false);
            return null;
        }
        if (await IsPaidOrCompletedAsync(db, data, ct).ConfigureAwait(false) || await RequiresReconciliationAsync(db, orderId, ct).ConfigureAwait(false) ||
            active?.State is CheckoutPaymentAttemptState.Completed or CheckoutPaymentAttemptState.CompletionPending or CheckoutPaymentAttemptState.ReconciliationRequired)
        {
            await ReconciliationAsync(orderId, attemptId, "Release requested for paid/completing order: " + reason, false).ConfigureAwait(false);
            return null;
        }
        if (active?.State == CheckoutPaymentAttemptState.Released)
        {
            _logger.LogDebug("Payment release skipped. OrderId: {OrderId}; AttemptId: {AttemptId}; Reason: {Reason}; Outcome: {Outcome}", orderId, attemptId, reason, "AlreadyReleased");
            return null;
        }
        if (active == null && !await HasOwnedHoldsAsync(db, data, ct).ConfigureAwait(false) && !HasClaims(ReadGiftcards(data.OrderInfo)))
        {
            _logger.LogDebug("Payment release skipped. OrderId: {OrderId}; AttemptId: {AttemptId}; Reason: {Reason}; Outcome: {Outcome}", orderId, attemptId, reason, "NoOwnedHolds");
            return null;
        }
        return await ReleaseOwnedAsync(db, scope, active, data, reason, detail, ct).ConfigureAwait(false);
    }

    public Task<CheckoutPaymentOperationScope> BeginEditAsync(OrderInfo order, string reason, CancellationToken ct = default)
        => RecordLockedAsync(order.UniqueId, reason, () => BeginEditCoreAsync(order, reason, ct));

    private async Task<CheckoutPaymentOperationScope> BeginEditCoreAsync(OrderInfo order, string reason, CancellationToken ct)
    {
        var scope = await AcquireAsync(order.UniqueId, ct).ConfigureAwait(false);
        // Nested customer/provider saves during checkout must not release its own holds.
        if (CheckoutPaymentOperationScope.Current?.OrderId == order.UniqueId) return scope;
        try
        {
            using var activation = scope.Enter();
            await using var db = _factory.GetDatabase();
            var data = await ReadOrderAsync(db, order.UniqueId, ct).ConfigureAwait(false);
            // Every basket edit passes through here, read the operation row once for both checks.
            var operation = await ReadOperationAsync(db, order.UniqueId, ct).ConfigureAwait(false);
            if (await RequiresReconciliationAsync(db, order.UniqueId, operation, ct).ConfigureAwait(false))
                throw Conflict("A payment callback requires manual reconciliation before editing.", CheckoutConflictReason.PaymentReview);
            var active = await ReadActiveAsync(db, order.UniqueId, operation, ct).ConfigureAwait(false);
            if (active?.State == CheckoutPaymentAttemptState.Completed)
                throw Conflict("The current payment attempt is completed.", CheckoutConflictReason.Completed);
            if (active?.State is CheckoutPaymentAttemptState.CompletionPending or CheckoutPaymentAttemptState.ReconciliationRequired)
            {
                _logger.LogWarning("Payment requires reconciliation before editing order {OrderId} ({OrderNumber}); attempt {AttemptId} is {AttemptState}; reason: {EditReason}",
                    data.UniqueId, data.OrderNumber, active.AttemptId, active.State, reason);
                throw Conflict("Payment requires reconciliation before editing this order.", CheckoutConflictReason.PaymentReview);
            }
            if (await IsPaidOrCompletedAsync(db, data, ct).ConfigureAwait(false))
                throw Conflict("Paid or completed orders cannot be edited as an unpaid cart.", CheckoutConflictReason.Completed);
            // Parsed once and shared by the hold, giftcard and snapshot reads below.
            var parsed = ParseOrderInfo(data.OrderInfo);
            if (active != null && active.State != CheckoutPaymentAttemptState.Released ||
                await HasOwnedHoldsAsync(db, data, parsed, ct).ConfigureAwait(false) || HasClaims(ReadGiftcards(parsed)))
            {
                data = await ReleaseOwnedAsync(db, scope, active, data, reason, ct).ConfigureAwait(false);
                // The release rewrote the stored purchase.
                parsed = ParseOrderInfo(data.OrderInfo);
            }
            // Nested scopes returned above deliberately preserve in-progress
            // mutations; outer edits always start from the durable purchase.
            Apply(order, data, parsed);
            // Ownership keeps other writers out, so the edit can save from this row instead of reading it again.
            scope.PersistedOrder = data;
            return scope;
        }
        catch
        {
            await scope.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    public Task<CheckoutPaymentOperationScope> BeginOrderInformationUpdateAsync(OrderInfo order, CancellationToken ct = default)
        => RecordLockedAsync(order.UniqueId, "order information update", () => BeginOrderInformationUpdateCoreAsync(order, ct));

    private async Task<CheckoutPaymentOperationScope> BeginOrderInformationUpdateCoreAsync(OrderInfo order, CancellationToken ct)
    {
        var nested = CheckoutPaymentOperationScope.Current?.OrderId == order.UniqueId;
        var scope = await AcquireAsync(order.UniqueId, orderInformationUpdate: true, ct).ConfigureAwait(false);
        try
        {
            // Information updates retain payment state and holds, even during reconciliation.
            // Refresh outer updates under ownership; nested updates must retain in-flight changes.
            if (!nested)
            {
                await using var db = _factory.GetDatabase();
                Apply(order, await ReadOrderAsync(db, order.UniqueId, ct).ConfigureAwait(false));
            }
            return scope;
        }
        catch
        {
            await scope.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    public Task<CheckoutPaymentOperationScope> BeginReservationUpdateAsync(OrderInfo order, CancellationToken ct = default)
        => RecordLockedAsync(order.UniqueId, "reservation update", () => BeginReservationUpdateCoreAsync(order, ct));

    private async Task<CheckoutPaymentOperationScope> BeginReservationUpdateCoreAsync(OrderInfo order, CancellationToken ct)
    {
        var scope = await AcquireAsync(order.UniqueId, ct).ConfigureAwait(false);
        if (CheckoutPaymentOperationScope.Current?.OrderId == order.UniqueId) return scope;
        try
        {
            using var activation = scope.Enter();
            await using var db = _factory.GetDatabase();
            var data = await ReadOrderAsync(db, order.UniqueId, ct).ConfigureAwait(false);
            if (await IsPaidOrCompletedAsync(db, data, ct).ConfigureAwait(false))
                throw Conflict("Paid or completed orders cannot attach or clear reservation metadata.", CheckoutConflictReason.Completed);
            if (await RequiresReconciliationAsync(db, order.UniqueId, ct).ConfigureAwait(false))
                throw Conflict("Reconciliation-required orders cannot attach or clear reservation metadata.", CheckoutConflictReason.PaymentReview);
            var active = await ReadActiveAsync(db, order.UniqueId, ct).ConfigureAwait(false);
            if (active != null && active.State != CheckoutPaymentAttemptState.Released)
                throw Conflict("Reservation metadata cannot change while a payment attempt is active or completing.",
                    active.State == CheckoutPaymentAttemptState.Completed ? CheckoutConflictReason.Completed
                        : active.State is CheckoutPaymentAttemptState.CompletionPending or CheckoutPaymentAttemptState.ReconciliationRequired
                            ? CheckoutConflictReason.PaymentReview : CheckoutConflictReason.Busy);
            // Do not inspect/release owned rows here: incoming external holds may
            // have just been created and still need attaching by the caller.
            Apply(order, data);
            return scope;
        }
        catch
        {
            await scope.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    public async Task<bool> CompleteAsync(Guid orderId, Guid? attemptId, Func<Task> complete, CancellationToken ct = default)
    {
        await using var scope = await AcquireCompletionAsync(orderId, attemptId, ct).ConfigureAwait(false);
        using var activation = scope.Enter();
        // Internal offline completion can omit the return token only while it
        // carries the same checkout capability; external callbacks cannot do this.
        if (attemptId == null && scope.IsCheckout && scope.OrderId == orderId)
            attemptId = scope.AttemptId;
        await using var db = _factory.GetDatabase();
        var data = await ReadOrderAsync(db, orderId, ct).ConfigureAwait(false);
        var active = await ReadActiveAsync(db, orderId, ct).ConfigureAwait(false);
        if (await RequiresReconciliationAsync(db, orderId, ct).ConfigureAwait(false))
        {
            await ReconciliationAsync(orderId, attemptId, "Order already requires manual payment reconciliation", false).ConfigureAwait(false);
            return false;
        }
        if (active == null)
        {
            // Missing tokens are supported only for genuinely legacy orders, never
            // for orders whose attempt history could represent a late callback.
            if (attemptId != null || await db.GetTable<CheckoutPaymentAttemptData>().AnyAsync(x => x.OrderId == orderId, ct).ConfigureAwait(false))
            {
                await ReconciliationAsync(orderId, attemptId, "No current payment attempt").ConfigureAwait(false);
                return false;
            }
            if (IsPaid(data)) return true;
            // A stock receipt prevents release/re-reservation, but is not proof
            // that legacy completion's remaining order/status work succeeded.
            var stockCompleted = await db.GetTable<CheckoutStockCompletionData>()
                .AnyAsync(x => x.OrderId == orderId, ct).ConfigureAwait(false);
            if (!await HoldsActiveAsync(db, ReadIds(data.OrderInfo), stockCompleted, ct).ConfigureAwait(false))
            {
                await ReconciliationAsync(orderId, attemptId, "Legacy payment reservations expired or closed").ConfigureAwait(false);
                return false;
            }
            scope.PreserveOwnership = true;
            try
            {
                await complete().ConfigureAwait(false);
                scope.PreserveOwnership = false;
                return true;
            }
            catch
            {
                await ReconciliationAsync(orderId, null, "Legacy paid completion failed; durable owner retained for recovery", false).ConfigureAwait(false);
                throw;
            }
        }
        if (active.AttemptId == attemptId && active.State == CheckoutPaymentAttemptState.Completed) return true;
        // A customer who went back from the payment page, changed their details and then paid on the
        // old page has paid for the frozen purchase. When nothing else differs, the order is completed
        // with the details it was paid with, and the newer details are noted on the order.
        var paidCustomer = active.AttemptId == attemptId &&
            active.State is CheckoutPaymentAttemptState.Submitted or CheckoutPaymentAttemptState.CompletionPending
            ? ReadPaidCustomerDetails(active, data) : null;
        if (active.AttemptId != attemptId ||
            active.State is not (CheckoutPaymentAttemptState.Submitted or CheckoutPaymentAttemptState.CompletionPending) ||
            active.SubmittedOrderInfo == null ||
            paidCustomer == null && (!SamePurchase(active.SubmittedOrderInfo, data.OrderInfo) || !SameOrderData(active.SubmittedOrderData, data)) ||
            !await HoldsActiveAsync(db, JsonConvert.DeserializeObject<List<string>>(active.ReservationIds) ?? [],
                active.State == CheckoutPaymentAttemptState.CompletionPending, ct).ConfigureAwait(false))
        {
            await ReconciliationAsync(orderId, attemptId, "Attempt is stale, closed, expired, or its frozen purchase changed").ConfigureAwait(false);
            return false;
        }
        scope.AttemptId = active.AttemptId;
        scope.PreserveOwnership = true;
        if (paidCustomer != null)
        {
            var restored = await db.GetTable<OrderData>()
                .Where(x => x.UniqueId == orderId && x.PaidDate == null &&
                    db.GetTable<CheckoutPaymentOperationData>().Any(o => o.OrderId == x.UniqueId && o.Owner == scope.Owner))
                .Set(x => x.OrderInfo, paidCustomer.OrderInfo)
                .Set(x => x.CustomerId, paidCustomer.Submitted.CustomerId)
                .Set(x => x.CustomerEmail, paidCustomer.Submitted.CustomerEmail)
                .Set(x => x.CustomerName, paidCustomer.Submitted.CustomerName)
                .Set(x => x.CustomerUsername, paidCustomer.Submitted.CustomerUsername)
                .Set(x => x.ShippingCountry, paidCustomer.Submitted.ShippingCountry)
                .Set(x => x.UpdateDate, DateTime.Now)
                .UpdateAsync(ct).ConfigureAwait(false);
            if (restored != 1)
            {
                scope.PreserveOwnership = false;
                await ReconciliationAsync(orderId, attemptId, "Customer details changed after payment was submitted and could not be restored").ConfigureAwait(false);
                return false;
            }
            CheckoutPaymentOperationScope.ForgetPersistedOrder(orderId);
            ClearCache(orderId);
            _logger.LogInformation("Payment completes with the customer details it was submitted with. OrderId: {OrderId}; AttemptId: {AttemptId}", orderId, attemptId);
            await LogAsync(orderId,
                $"Customer details were changed after payment was submitted. The order is completed with the details it was paid with. Changes not applied: {paidCustomer.Changes}",
                OrderActivityLogType.Alert).ConfigureAwait(false);
        }
        await SetStateAsync(db, active.AttemptId, CheckoutPaymentAttemptState.CompletionPending, ct).ConfigureAwait(false);
        scope.PreserveOwnership = false;
        try
        {
            await complete().ConfigureAwait(false);
            scope.PreserveOwnership = true;
            await db.GetTable<CheckoutPaymentAttemptData>().Where(x => x.AttemptId == active.AttemptId)
                .Set(x => x.State, CheckoutPaymentAttemptState.Completed)
                .Set(x => x.ClosedUtc, (DateTime?)DateTime.UtcNow).UpdateAsync(ct).ConfigureAwait(false);
            scope.PreserveOwnership = false;
            return true;
        }
        catch
        {
            // CompletionPending is durable and blocks release/edit/retry. The same
            // verified payment callback may retry idempotent completion.
            await ReconciliationAsync(orderId, attemptId, "Paid completion failed; retry verified completion or reconcile", false).ConfigureAwait(false);
            throw;
        }
    }

    public async Task EnsureWriteAllowedAsync(DbContext db, Guid orderId, CancellationToken ct = default)
    {
        var ambient = CheckoutPaymentOperationScope.Current;
        var operation = await db.GetTable<CheckoutPaymentOperationData>().SingleOrDefaultAsync(x => x.OrderId == orderId, ct).ConfigureAwait(false);
        if (ambient?.OrderId == orderId && ambient.IsManagerOverride)
        {
            // Manager writes can bypass an idle attempt's edit restrictions, not an operation
            // currently releasing external claims or changing payment/stock ownership.
            if (operation?.Owner != null)
                throw Conflict("Another checkout operation owns this order. Retry after it finishes.", CheckoutConflictReason.Busy);
            return;
        }
        if ((operation?.ReconciliationRequired == true || await HasUnresolvedGiftcardRecoveryAsync(db, orderId, ct).ConfigureAwait(false)) &&
            !(ambient?.OrderId == orderId && ambient.IsOrderInformationUpdate))
            throw Conflict("This order requires manual payment reconciliation before it can be changed.", CheckoutConflictReason.PaymentReview);
        if (operation?.Owner != null && (ambient?.OrderId != orderId || ambient.Owner != operation.Owner))
            throw Conflict("The order is owned by another checkout operation.", CheckoutConflictReason.Busy);
        if (ambient?.OrderId == orderId && operation?.Owner != ambient.Owner)
            throw Conflict("Checkout operation ownership was lost.");
        var active = await ReadActiveAsync(db, orderId, operation, ct).ConfigureAwait(false);
        if (active != null && active.State != CheckoutPaymentAttemptState.Released && active.State != CheckoutPaymentAttemptState.Completed &&
            (operation?.Owner == null || ambient?.OrderId != orderId))
            throw Conflict("Release the current payment attempt under an edit operation before changing this order.",
                active.State is CheckoutPaymentAttemptState.CompletionPending or CheckoutPaymentAttemptState.ReconciliationRequired
                    ? CheckoutConflictReason.PaymentReview : CheckoutConflictReason.Busy);
    }

    private async Task<CheckoutPaymentOperationScope> AcquireCompletionAsync(Guid orderId, Guid? attemptId, CancellationToken ct)
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return await AcquireAsync(orderId, ct).ConfigureAwait(false);
            }
            catch (CheckoutConflictException ex) when (attemptId.HasValue &&
                CheckoutPaymentOperationScope.Current?.OrderId != orderId &&
                ex.Reason is CheckoutConflictReason.Busy or CheckoutConflictReason.PaymentReview or CheckoutConflictReason.Completed)
            {
                // A redirect and server callback can record the same payment concurrently.
                // Only wait for the same attempt; never release another operation's owner,
                // retry fulfillment itself, or hide a durable reconciliation requirement.
                await using (var db = _factory.GetDatabase())
                {
                    var active = await ReadActiveAsync(db, orderId, ct).ConfigureAwait(false);
                    if (active?.AttemptId != attemptId ||
                        active.State is not (CheckoutPaymentAttemptState.Submitted or CheckoutPaymentAttemptState.CompletionPending or CheckoutPaymentAttemptState.Completed) ||
                        await RequiresReconciliationAsync(db, orderId, ct).ConfigureAwait(false) ||
                        started.Elapsed >= TimeSpan.FromSeconds(15))
                        throw;
                }
                await Task.Delay(TimeSpan.FromMilliseconds(100), ct).ConfigureAwait(false);
            }
        }
    }

    private Task<CheckoutPaymentOperationScope> AcquireAsync(Guid orderId, CancellationToken ct)
        => AcquireAsync(orderId, orderInformationUpdate: false, ct);

    private async Task<CheckoutPaymentOperationScope> AcquireAsync(Guid orderId, bool orderInformationUpdate, CancellationToken ct)
    {
        var ambient = CheckoutPaymentOperationScope.Current;
        if (ambient?.OrderId == orderId)
        {
            if (ambient.IsInformationOnly && !orderInformationUpdate)
                throw Conflict("An information update cannot authorize another checkout operation.", CheckoutConflictReason.Busy);
            await using var nestedDb = _factory.GetDatabase();
            var nested = new CheckoutPaymentOperationScope(orderId, ambient.Owner, null, ambient)
            {
                AttemptId = ambient.AttemptId,
                IsCheckout = ambient.IsCheckout,
                IsOrderInformationUpdate = orderInformationUpdate || ambient.IsOrderInformationUpdate,
                IsInformationOnly = ambient.IsInformationOnly,
                IsManagerOverride = ambient.IsManagerOverride,
            };
            using var activation = nested.Enter();
            await EnsureWriteAllowedAsync(nestedDb, orderId, ct).ConfigureAwait(false);
            return nested;
        }
        var owner = Guid.NewGuid().ToString();
        try
        {
            // The connection must be disposed before handing ownership to the caller.
            await AcquireOwnerAsync(orderId, owner, ct).ConfigureAwait(false);
        }
        catch (Exception acquisitionError)
        {
            // No external work has started. Even an ambiguous claim/disposal failure
            // can safely clear this generated owner, without touching a newer owner.
            try
            {
                await ClearOwnerAsync(orderId, owner).ConfigureAwait(false);
            }
            catch (Exception cleanupError)
            {
                throw new AggregateException("Checkout ownership acquisition and cleanup failed; reconciliation is required.",
                    acquisitionError, cleanupError);
            }
            throw;
        }
        var compensationCompleted = false;
        CheckoutPaymentOperationScope? scope = null;
        scope = new CheckoutPaymentOperationScope(orderId, owner, async () =>
        {
            try
            {
                // A validation return or failed submission must not strand an
                // attempt that never reached gateway invocation. Preparation compensation has run
                // before the outer checkout scope is disposed by the caller.
                if (!compensationCompleted && scope is { IsCheckout: true, AttemptId: not null })
                {
                    await using var releaseDb = _factory.GetDatabase();
                    if (!await releaseDb.GetTable<CheckoutPaymentOperationData>()
                        .AnyAsync(x => x.OrderId == orderId && x.Owner == owner, CancellationToken.None).ConfigureAwait(false))
                        return;
                    var active = await ReadActiveAsync(releaseDb, orderId, CancellationToken.None).ConfigureAwait(false);
                    if (active?.AttemptId == scope.AttemptId && (active.State == CheckoutPaymentAttemptState.Preparing ||
                        scope.SubmissionInProgress && active.State == CheckoutPaymentAttemptState.Submitted))
                    {
                        await EnsurePreparationAllowedAsync(releaseDb, orderId, CancellationToken.None).ConfigureAwait(false);
                        var data = await ReadOrderAsync(releaseDb, orderId, CancellationToken.None).ConfigureAwait(false);
                        await ReleaseOwnedAsync(releaseDb, scope, active, data, "Checkout ended before payment invocation", CancellationToken.None).ConfigureAwait(false);
                    }
                }
                compensationCompleted = true;
            }
            catch
            {
                // Failed preparation compensation/probes must not expose an idle
                // owner while the external release outcome remains uncertain.
                scope!.PreserveOwnership = true;
                throw;
            }
            finally
            {
                if (scope?.PreserveOwnership != true)
                    await ClearOwnerAsync(orderId, owner).ConfigureAwait(false);
            }
        })
        {
            IsOrderInformationUpdate = orderInformationUpdate,
            IsInformationOnly = orderInformationUpdate,
        };
        return scope;
    }

    private async Task AcquireOwnerAsync(Guid orderId, string owner, CancellationToken ct)
    {
        await using var db = _factory.GetDatabase();
        if (!await db.GetTable<CheckoutPaymentOperationData>().AnyAsync(x => x.OrderId == orderId, ct).ConfigureAwait(false))
        {
            try
            {
                await db.InsertAsync(new CheckoutPaymentOperationData { OrderId = orderId }, token: ct).ConfigureAwait(false);
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                // Only tolerate a competing first insert; all other errors propagate.
                if (!await db.GetTable<CheckoutPaymentOperationData>().AnyAsync(x => x.OrderId == orderId, ct).ConfigureAwait(false)) throw;
            }
        }
        var claimed = await db.GetTable<CheckoutPaymentOperationData>().Where(x => x.OrderId == orderId && x.Owner == null)
            .Set(x => x.Owner, owner).UpdateAsync(ct).ConfigureAwait(false);
        if (claimed != 1)
        {
            if (await RequiresReconciliationAsync(db, orderId, ct).ConfigureAwait(false))
                throw Conflict("This order requires manual payment reconciliation before checkout.", CheckoutConflictReason.PaymentReview);
            var active = await ReadActiveAsync(db, orderId, ct).ConfigureAwait(false);
            if (active?.State == CheckoutPaymentAttemptState.Completed)
                throw Conflict("The current payment attempt is completed.", CheckoutConflictReason.Completed);
            if (active?.State is CheckoutPaymentAttemptState.CompletionPending or CheckoutPaymentAttemptState.ReconciliationRequired)
                throw Conflict("The current payment attempt requires review before checkout.", CheckoutConflictReason.PaymentReview);
            throw Conflict("Another checkout operation owns this order. Retry after it finishes.", CheckoutConflictReason.Busy);
        }
        await EnsurePreparationAllowedAsync(db, orderId, ct).ConfigureAwait(false);
    }

    private async Task ClearOwnerAsync(Guid orderId, string owner)
    {
        // Only retry this idempotent, owner-conditional database update. Never retry
        // payment compensation here, and never reuse a failed connection.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var db = _factory.GetDatabase();
                await db.GetTable<CheckoutPaymentOperationData>().Where(x => x.OrderId == orderId && x.Owner == owner)
                    .Set(x => x.Owner, (string?)null).UpdateAsync(CancellationToken.None).ConfigureAwait(false);
                return;
            }
            catch (Exception ex) when (attempt < 3)
            {
                _logger.LogWarning(ex, "Checkout ownership cleanup failed for order {OrderId}; retry {CleanupRetry}", orderId, attempt);
                await Task.Delay(TimeSpan.FromMilliseconds(50 * attempt), CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Checkout ownership cleanup could not be confirmed for order {OrderId}", orderId);
                throw;
            }
        }
    }

    private static async Task EnsurePreparationAllowedAsync(DbContext db, Guid orderId, CancellationToken ct)
    {
        var preparation = await db.GetTable<CheckoutPreparationData>().SingleOrDefaultAsync(x => x.OrderId == orderId, ct).ConfigureAwait(false);
        if (preparation?.Owner != null &&
            (CheckoutPreparationScope.Current?.Ownership.OrderId != orderId || CheckoutPreparationScope.Current.Ownership.Owner != preparation.Owner))
            throw Conflict("Checkout preparation still owns this order. Its holds cannot be edited or released.", CheckoutConflictReason.Busy);
    }

    private Task<OrderData> ReleaseOwnedAsync(DbContext db, CheckoutPaymentOperationScope scope,
        CheckoutPaymentAttemptData? attempt, OrderData data, string reason, CancellationToken ct)
        => ReleaseOwnedAsync(db, scope, attempt, data, reason, null, ct);

    private async Task<OrderData> ReleaseOwnedAsync(DbContext db, CheckoutPaymentOperationScope scope,
        CheckoutPaymentAttemptData? attempt, OrderData data, string reason, string? detail, CancellationToken ct)
    {
        if (await IsPaidOrCompletedAsync(db, data, ct).ConfigureAwait(false))
            throw Conflict("Paid or completed orders cannot release payment holds.", CheckoutConflictReason.Completed);
        // Audit persistence precedes all release effects; if it fails, release fails closed.
        var activityId = Guid.NewGuid();
        await using (var auditDb = _factory.GetDatabase())
        {
            await auditDb.InsertAsync(new OrderActivityLog
            {
                UniqueID = activityId,
                Key = data.UniqueId,
                Log = $"Payment reservation release in progress; completion not yet confirmed. Attempt: {attempt?.AttemptId}; reason={reason}",
                UserName = "Customer",
                Date = DateTime.Now,
                LogType = OrderActivityLogType.Info,
            }, token: CancellationToken.None).ConfigureAwait(false);
        }
        try
        {
            if (attempt != null) await SetStateAsync(db, attempt.AttemptId, CheckoutPaymentAttemptState.ReleasePending, ct).ConfigureAwait(false);
            var ids = attempt?.SubmittedOrderInfo != null
                ? JsonConvert.DeserializeObject<List<string>>(attempt.ReservationIds) ?? []
                : await ReadOwnedIdsAsync(db, data, ct).ConfigureAwait(false);
            var giftcards = ReadGiftcards(attempt?.SubmittedOrderInfo ?? data.OrderInfo);
            if (HasSettledGiftcards(giftcards))
            {
                await ReconciliationAsync(data.UniqueId, attempt?.AttemptId, "Redeemed or settled giftcard cannot be released as a payment hold").ConfigureAwait(false);
                throw Conflict("A redeemed or settled giftcard requires reconciliation; it cannot be released or reacquired for payment.", CheckoutConflictReason.PaymentReview);
            }
            if (HasClaims(giftcards) && _giftcards == null)
                throw Conflict("Register ICheckoutGiftcardReservations to release external giftcard claims before canceling or editing this order.");
            foreach (var id in ids.Distinct(StringComparer.Ordinal))
            {
                var reservation = await db.GetTable<StockReservationData>().SingleOrDefaultAsync(x => x.Id == id, ct).ConfigureAwait(false);
                if (reservation?.OrderId != null && !string.Equals(reservation.OrderId, data.UniqueId.ToString(), StringComparison.OrdinalIgnoreCase))
                    throw Conflict("A reservation belongs to a different order and cannot be released by this payment attempt.");
                if (reservation?.State == StockReservationState.Consumed)
                {
                    await ReconciliationAsync(data.UniqueId, attempt?.AttemptId, "Consumed payment stock cannot be released as an unpaid cart").ConfigureAwait(false);
                    throw Conflict("Consumed payment stock requires reconciliation; it cannot be reset as an unpaid cart.", CheckoutConflictReason.PaymentReview);
                }
                StockReservationResult result;
                try
                {
                    result = await _stock.ReleaseAsync(id, ct).ConfigureAwait(false);
                }
                catch
                {
                    _logger.LogWarning("Payment reservation release failed. OrderId: {OrderId}; AttemptId: {AttemptId}; ReservationId: {ReservationId}; StockKey: {StockKey}; Quantity: {Quantity}; Reason: {Reason}", data.UniqueId, attempt?.AttemptId, id, reservation?.Key, reservation?.Quantity ?? 0, reason);
                    throw;
                }
                var restored = result.Status == StockReservationStatus.Released ? reservation?.Quantity ?? 0 : 0;
                _logger.LogDebug("Payment reservation release. OrderId: {OrderId}; AttemptId: {AttemptId}; ReservationId: {ReservationId}; StockKey: {StockKey}; Quantity: {Quantity}; Restored: {Restored}; Outcome: {Outcome}; Reason: {Reason}", data.UniqueId, attempt?.AttemptId, id, reservation?.Key, reservation?.Quantity ?? 0, restored, result.Status, reason);
                if (result.Status is not (StockReservationStatus.Released or StockReservationStatus.AlreadyReleased or StockReservationStatus.AlreadyExpired or StockReservationStatus.Expired or StockReservationStatus.NotFound))
                {
                    if (result.Status is StockReservationStatus.AlreadyConsumed or StockReservationStatus.Consumed or StockReservationStatus.LateConsumption)
                    {
                        await ReconciliationAsync(data.UniqueId, attempt?.AttemptId, "Reservation release found consumed stock").ConfigureAwait(false);
                        throw Conflict("Consumed payment stock requires reconciliation before checkout.", CheckoutConflictReason.PaymentReview);
                    }
                    throw Conflict("Payment reservation could not be released; retry release or reconcile.");
                }
            }
            if (_giftcards != null && giftcards.Count > 0)
                await _giftcards.ReleaseAsync(data.UniqueId, attempt?.AttemptId ?? Guid.Empty, giftcards, ct).ConfigureAwait(false);

            var json = JObject.Parse(data.OrderInfo);
            var released = ids.ToHashSet(StringComparer.Ordinal);
            var remaining = ReadIds(data.OrderInfo).Where(x => !released.Contains(x)).ToArray();
            // Unexpected newer holds must never be wiped by this attempt's reset.
            if (remaining.Length != 0) throw Conflict("Order contains holds outside the released payment attempt; reconciliation required.");
            json[nameof(OrderInfo.ReservationIds)] = new JArray();
            json[nameof(OrderInfo.HangfireJobs)] = new JArray();
            foreach (var giftcard in json[nameof(OrderInfo.Giftcards)]?.OfType<JObject>() ?? [])
            {
                // All selections belong to the same frozen purchase while this owner
                // fences edits. Do not clear the giftcard validity or code/amount.
                giftcard[nameof(Giftcard.Claimed)] = false;
                foreach (var field in new[] { nameof(Giftcard.ClaimId), nameof(Giftcard.ClaimDate), nameof(Giftcard.TransactionId), nameof(Giftcard.UsedDate), "HoldValidUntil", "holdValidUntil" })
                    if (giftcard.Property(field) != null) giftcard[field] = null;
            }
            data.OrderInfo = json.ToString(Formatting.None);
            data.OrderStatus = OrderStatus.Incomplete;
            scope.PreserveOwnership = true;
            await using var transaction = await db.BeginTransactionAsync().ConfigureAwait(false);
            await SaveOrderAsync(db, scope, data, ct).ConfigureAwait(false);
            var preparation = await db.GetTable<CheckoutPreparationData>().SingleOrDefaultAsync(x => x.OrderId == data.UniqueId, ct).ConfigureAwait(false);
            if (preparation != null)
            {
                var protectedIds = JsonConvert.DeserializeObject<List<string>>(preparation.ProtectedIds) ?? [];
                await db.GetTable<CheckoutPreparationData>().Where(x => x.OrderId == data.UniqueId && x.Owner == preparation.Owner)
                    .Set(x => x.ProtectedIds, JsonConvert.SerializeObject(protectedIds.Where(x => !released.Contains(x))))
                    .UpdateAsync(ct).ConfigureAwait(false);
            }
            if (attempt != null)
                await db.GetTable<CheckoutPaymentAttemptData>().Where(x => x.AttemptId == attempt.AttemptId)
                    .Set(x => x.State, CheckoutPaymentAttemptState.Released)
                    .Set(x => x.ClosedUtc, (DateTime?)DateTime.UtcNow).UpdateAsync(ct).ConfigureAwait(false);
            var summary = reason == "payment-cancel"
                ? "Payment cancelled. Payment reservations released."
                : "Payment reservations released.";
            // Commit the outcome with the order reset so success is never recorded before release completes.
            await UpdateReleaseActivityAsync(db, activityId, data.UniqueId,
                $"{summary} Attempt: {attempt?.AttemptId}; reason={reason}{AfterSubmitSuffix(attempt)}{DetailSuffix(detail)}", OrderActivityLogType.Success).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
            scope.PreserveOwnership = false;
            ClearCache(data.UniqueId);
            return data;
        }
        catch (Exception ex)
        {
            _logger.LogError("Payment release failed. OrderId: {OrderId}; AttemptId: {AttemptId}; Reason: {Reason}; FailureType: {FailureType}", data.UniqueId, attempt?.AttemptId, reason, ex.GetType().Name);
            try
            {
                await using var auditDb = _factory.GetDatabase();
                await UpdateReleaseActivityAsync(auditDb, activityId, data.UniqueId,
                    $"Payment reservation release could not be confirmed. Review payment and reservation status before retrying. Attempt: {attempt?.AttemptId}; reason={reason}; FailureType={ex.GetType().Name}",
                    OrderActivityLogType.Alert).ConfigureAwait(false);
            }
            catch (Exception auditException)
            {
                // Keep the original in-progress entry and original release exception if the outcome cannot be saved.
                _logger.LogError("Failed to update payment release activity. OrderId: {OrderId}; ActivityId: {ActivityId}; FailureType: {FailureType}",
                    data.UniqueId, activityId, auditException.GetType().Name);
            }
            throw;
        }
    }

    private static string DetailSuffix(string? detail)
        => string.IsNullOrWhiteSpace(detail) ? string.Empty : "; " + detail;

    /// <summary>How long the customer had been at the payment provider when the attempt was released.</summary>
    private static string AfterSubmitSuffix(CheckoutPaymentAttemptData? attempt)
        => attempt?.SubmittedUtc is DateTime submitted
            ? string.Create(CultureInfo.InvariantCulture, $"; afterSubmit={Math.Max(0, (long)(DateTime.UtcNow - submitted).TotalSeconds)}s")
            : string.Empty;

    private static async Task UpdateReleaseActivityAsync(DbContext db, Guid activityId, Guid orderId,
        string message, OrderActivityLogType logType)
    {
        var updated = await db.GetTable<OrderActivityLog>()
            .Where(x => x.UniqueID == activityId && x.Key == orderId)
            .Set(x => x.Log, message)
            .Set(x => x.LogType, logType)
            .Set(x => x.Date, DateTime.Now)
            .UpdateAsync(CancellationToken.None).ConfigureAwait(false);
        if (updated != 1) throw new InvalidOperationException("Payment release activity could not be updated.");
    }

    private async Task SaveOrderAsync(DbContext db, CheckoutPaymentOperationScope scope, OrderData data, CancellationToken ct)
    {
        await using var transaction = db.Transaction == null
            ? await db.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false) : null;
        var previous = await ReadOrderAsync(db, data.UniqueId, ct).ConfigureAwait(false);
        data.UpdateDate = DateTime.Now;
        CheckoutPaymentOperationScope.ForgetPersistedOrder(data.UniqueId);
        var updated = await db.GetTable<OrderData>()
            .Where(x => x.UniqueId == data.UniqueId && x.PaidDate == null &&
                x.OrderStatusCol != nameof(OrderStatus.OfflinePayment) && x.OrderStatusCol != nameof(OrderStatus.Closed) &&
                x.OrderStatusCol != nameof(OrderStatus.ReadyForDispatch) && x.OrderStatusCol != nameof(OrderStatus.ReadyForDispatchWhenStockArrives) &&
                x.OrderStatusCol != nameof(OrderStatus.ReadyForPickup) && x.OrderStatusCol != nameof(OrderStatus.Dispatched) &&
                x.OrderStatusCol != nameof(OrderStatus.Returned) &&
                !db.GetTable<CheckoutStockCompletionData>().Any(completion => completion.OrderId == x.UniqueId) &&
                db.GetTable<CheckoutPaymentOperationData>().Any(o => o.OrderId == x.UniqueId && o.Owner == scope.Owner))
            .Set(x => x.OrderInfo, data.OrderInfo).Set(x => x.OrderStatusCol, data.OrderStatusCol)
            .Set(x => x.UpdateDate, data.UpdateDate).UpdateAsync(ct).ConfigureAwait(false);
        if (updated != 1) throw Conflict("Payment operation lost ownership or the order became paid.");
        if (!string.Equals(previous.OrderStatusCol, data.OrderStatusCol, StringComparison.Ordinal))
        {
            // Direct checkout writes must keep already-migrated status columns in sync too.
            if (previous.StatusMappingVersion != 0)
            {
                OrderStateRules.SynchronizeLegacy(data, previous, Configuration.Instance.AutoClosePaidAndFulfilledOrders(data.StoreAlias));
                await OrderStateService.WriteStateAsync(db, data, ct).ConfigureAwait(false);
            }
            foreach (var handler in _statusPersistenceHandlers)
                await handler.PersistAsync(db, data, previous.OrderStatusCol, ct).ConfigureAwait(false);
        }
        if (transaction != null) await transaction.CommitAsync(ct).ConfigureAwait(false);
        ClearCache(data.UniqueId);
    }

    private static Task<OrderData> ReadOrderAsync(DbContext db, Guid orderId, CancellationToken ct)
        => db.GetTable<OrderData>().SingleAsync(x => x.UniqueId == orderId, ct);

    private static Task<CheckoutPaymentOperationData?> ReadOperationAsync(DbContext db, Guid orderId, CancellationToken ct)
        => db.GetTable<CheckoutPaymentOperationData>().SingleOrDefaultAsync(x => x.OrderId == orderId, ct);

    private static async Task<CheckoutPaymentAttemptData?> ReadActiveAsync(DbContext db, Guid orderId, CancellationToken ct)
        => await ReadActiveAsync(db, orderId, await ReadOperationAsync(db, orderId, ct).ConfigureAwait(false), ct).ConfigureAwait(false);

    /// <summary>Reads the active attempt of an operation row the caller has just read on the same connection.</summary>
    private static async Task<CheckoutPaymentAttemptData?> ReadActiveAsync(DbContext db, Guid orderId,
        CheckoutPaymentOperationData? operation, CancellationToken ct)
        => operation?.ActiveAttemptId is Guid id
            ? await db.GetTable<CheckoutPaymentAttemptData>().SingleAsync(x => x.AttemptId == id && x.OrderId == orderId, ct).ConfigureAwait(false)
            : null;

    private static Task<int> SetStateAsync(DbContext db, Guid attemptId, CheckoutPaymentAttemptState state, CancellationToken ct)
        => db.GetTable<CheckoutPaymentAttemptData>().Where(x => x.AttemptId == attemptId).Set(x => x.State, state).UpdateAsync(ct);

    private static Task<bool> RequiresReconciliationAsync(DbContext db, Guid orderId, CancellationToken ct)
        => RequiresGiftcardOrPaymentReconciliationAsync(db, orderId, ct);

    /// <summary>Same check for an operation row the caller has just read on the same connection.</summary>
    private static async Task<bool> RequiresReconciliationAsync(DbContext db, Guid orderId,
        CheckoutPaymentOperationData? operation, CancellationToken ct)
        => await HasUnresolvedGiftcardRecoveryAsync(db, orderId, ct).ConfigureAwait(false) || operation?.ReconciliationRequired == true;

    private static async Task<bool> RequiresGiftcardOrPaymentReconciliationAsync(DbContext db, Guid orderId, CancellationToken ct)
        => await HasUnresolvedGiftcardRecoveryAsync(db, orderId, ct).ConfigureAwait(false) ||
            await db.GetTable<CheckoutPaymentOperationData>().AnyAsync(x => x.OrderId == orderId && x.ReconciliationRequired, ct).ConfigureAwait(false);

    private static async Task<bool> HoldsActiveAsync(DbContext db, IReadOnlyCollection<string> ids, bool allowConsumed, CancellationToken ct)
    {
        if (ids.Count == 0) return true;
        // One query for all holds instead of one per hold.
        // A list, not an array: on .NET 10 array.Contains binds to a span overload that cannot be translated to SQL.
        var distinct = ids.Distinct(StringComparer.Ordinal).ToList();
        var holds = (await db.GetTable<StockReservationData>().Where(x => distinct.Contains(x.Id))
            .Select(x => new { x.Id, x.State, x.ExpiresUtc }).ToListAsync(ct).ConfigureAwait(false))
            .ToDictionary(x => x.Id, StringComparer.Ordinal);
        foreach (var id in distinct)
        {
            if (!holds.TryGetValue(id, out var hold) || (hold.State != StockReservationState.Active || hold.ExpiresUtc <= DateTime.UtcNow) &&
                !(allowConsumed && hold.State == StockReservationState.Consumed)) return false;
        }
        return true;
    }

    private static JObject? ParseOrderInfo(string? json)
        => string.IsNullOrWhiteSpace(json) ? null : JObject.Parse(json);

    private static List<string> ReadIds(string? json) => ReadIds(ParseOrderInfo(json));

    private static List<string> ReadIds(JObject? value)
        => value == null ? []
            : (value[nameof(OrderInfo.ReservationIds)] ?? value[nameof(OrderInfo.HangfireJobs)])?.ToObject<List<string>>() ?? [];

    private static Task<List<string>> ReadOwnedIdsAsync(DbContext db, OrderData data, CancellationToken ct)
        => ReadOwnedIdsAsync(db, data, ParseOrderInfo(data.OrderInfo), ct);

    private static async Task<List<string>> ReadOwnedIdsAsync(DbContext db, OrderData data, JObject? parsed, CancellationToken ct)
    {
        var orderId = data.UniqueId.ToString();
        var owned = await db.GetTable<StockReservationData>()
            .Where(x => x.OrderId == orderId && x.State == StockReservationState.Active)
            .Select(x => x.Id).ToListAsync(ct).ConfigureAwait(false);
        return ReadIds(parsed).Concat(owned).Distinct(StringComparer.Ordinal).ToList();
    }

    private static Task<bool> HasOwnedHoldsAsync(DbContext db, OrderData data, CancellationToken ct)
        => HasOwnedHoldsAsync(db, data, ParseOrderInfo(data.OrderInfo), ct);

    private static async Task<bool> HasOwnedHoldsAsync(DbContext db, OrderData data, JObject? parsed, CancellationToken ct)
        => (await ReadOwnedIdsAsync(db, data, parsed, ct).ConfigureAwait(false)).Count > 0;

    private static List<Giftcard> ReadGiftcards(string? json) => ReadGiftcards(ParseOrderInfo(json));

    private static List<Giftcard> ReadGiftcards(JObject? value)
        => value?[nameof(OrderInfo.Giftcards)]?.ToObject<List<Giftcard>>() ?? [];

    private static bool HasClaims(IEnumerable<Giftcard> selections)
        => selections.Any(x => x.Claimed || !string.IsNullOrWhiteSpace(x.ClaimId) ||
            !string.IsNullOrWhiteSpace(x.TransactionId) || x.ClaimDate != null || x.UsedDate != null);

    private static bool HasSettledGiftcards(IEnumerable<Giftcard> selections)
        => selections.Any(IsSettledClaim);

    private static bool IsSettledClaim(Giftcard selection)
        => selection.Claimed || !string.IsNullOrWhiteSpace(selection.TransactionId) || selection.ClaimDate != null || selection.UsedDate != null;

    private static bool IsPaid(OrderData data)
        => data.PaidDate != null || data.OrderStatus is OrderStatus.OfflinePayment or OrderStatus.Closed or
            OrderStatus.ReadyForDispatch or OrderStatus.ReadyForDispatchWhenStockArrives or
            OrderStatus.ReadyForPickup or OrderStatus.Dispatched or OrderStatus.Returned;

    private static async Task<bool> IsPaidOrCompletedAsync(DbContext db, OrderData data, CancellationToken ct)
        => IsPaid(data) || await db.GetTable<CheckoutStockCompletionData>()
            .AnyAsync(x => x.OrderId == data.UniqueId, ct).ConfigureAwait(false);

    private static void Apply(IOrderInfo order, OrderData data, JObject? parsed = null)
    {
        if (order is not OrderInfo concrete) throw Conflict("Checkout payment operations require a mutable OrderInfo snapshot.");
        // A newly inserted empty cart has no serialized purchase yet; its caller
        // supplies the store snapshot needed for the first mutation.
        if (string.IsNullOrWhiteSpace(data.OrderInfo)) return;
        concrete.ApplyPersistedSnapshot(parsed == null ? new OrderInfo(data) : new OrderInfo(data, parsed), data);
    }

    internal static bool SamePurchase(string left, string right)
    {
        static JObject Normalize(string json)
        {
            var value = JObject.Parse(json);
            foreach (var property in value.Properties().ToArray())
                if (property.Name.Equals("OrderStatus", StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("OrderStatusCol", StringComparison.OrdinalIgnoreCase) ||
                    // The status snapshot carries a revision that every save bumps; it is not part of the purchase.
                    property.Name.Equals(nameof(OrderInfo.Status), StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("UpdateDate", StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("PaidDate", StringComparison.OrdinalIgnoreCase)) property.Remove();
            // Order metadata can change independently through the information-update API.
            value.Remove(nameof(OrderInfo.CustomData));
            // Fulfillment metadata can change after submission without changing the purchase.
            // Ignore only the properties writable through UpdateOrderLineMetadataAsync.
            if (value[nameof(OrderInfo.OrderLines)] is JArray lines)
            {
                foreach (var line in lines.OfType<JObject>())
                {
                    if (line[nameof(OrderLine.OrderLineInfo)]?.Type == JTokenType.Null)
                    {
                        line.Remove(nameof(OrderLine.OrderLineInfo));
                        continue;
                    }
                    if (line[nameof(OrderLine.OrderLineInfo)] is not JObject info) continue;
                    if (info[nameof(OrderLineInfo.Properties)] is JObject properties)
                    {
                        foreach (var property in properties.Properties().ToArray())
                            if (property.Name.StartsWith("orderline", StringComparison.OrdinalIgnoreCase)) property.Remove();
                        if (!properties.HasValues) info.Remove(nameof(OrderLineInfo.Properties));
                    }
                    else if (info[nameof(OrderLineInfo.Properties)]?.Type == JTokenType.Null)
                    {
                        info.Remove(nameof(OrderLineInfo.Properties));
                    }
                    if (!info.HasValues) line.Remove(nameof(OrderLine.OrderLineInfo));
                }
            }
            return value;
        }
        return JToken.DeepEquals(Normalize(left), Normalize(right));
    }

    private sealed record PaidCustomerDetails(OrderData Submitted, string OrderInfo, string Changes);

    // Returns the order with the submitted customer details put back, when those details are the
    // only difference between the frozen purchase and the current order. Otherwise null.
    private static PaidCustomerDetails? ReadPaidCustomerDetails(CheckoutPaymentAttemptData attempt, OrderData current)
    {
        if (attempt.SubmittedOrderInfo == null || attempt.SubmittedOrderData == null) return null;
        var submitted = JsonConvert.DeserializeObject<OrderData>(attempt.SubmittedOrderData);
        if (submitted == null || !SameOrderIdentity(submitted, current)) return null;
        if (SamePurchase(attempt.SubmittedOrderInfo, current.OrderInfo) && SameOrderData(attempt.SubmittedOrderData, current)) return null;

        const string customer = nameof(OrderInfo.CustomerInformation);
        var paid = JObject.Parse(attempt.SubmittedOrderInfo)[customer];
        var json = JObject.Parse(current.OrderInfo);
        var changed = json[customer];
        if (paid == null) json.Remove(customer);
        else json[customer] = paid.DeepClone();
        var restored = json.ToString(Formatting.None);
        if (!SamePurchase(attempt.SubmittedOrderInfo, restored)) return null;

        var changes = new List<string>();
        foreach (var value in (changed as JContainer)?.DescendantsAndSelf().OfType<JValue>() ?? [])
        {
            var path = value.Path.StartsWith(customer + ".", StringComparison.Ordinal) ? value.Path[(customer.Length + 1)..] : value.Path;
            var before = paid?.SelectToken(path);
            if (!JToken.DeepEquals(before, value) && !(before == null && string.IsNullOrEmpty(value.ToString())))
                changes.Add($"{path}={value}");
        }
        return new PaidCustomerDetails(submitted, restored, changes.Count == 0 ? "none recorded" : string.Join("; ", changes));
    }

    private static bool SameOrderIdentity(OrderData submitted, OrderData current)
        => submitted.UniqueId == current.UniqueId && submitted.ReferenceId == current.ReferenceId &&
            submitted.OrderNumber == current.OrderNumber && submitted.TotalAmount == current.TotalAmount &&
            submitted.Currency == current.Currency && submitted.StoreAlias == current.StoreAlias;

    private static bool SameOrderData(string? snapshot, OrderData current)
    {
        var submitted = snapshot == null ? null : JsonConvert.DeserializeObject<OrderData>(snapshot);
        return submitted != null && submitted.UniqueId == current.UniqueId &&
            submitted.ReferenceId == current.ReferenceId && submitted.OrderNumber == current.OrderNumber &&
            submitted.TotalAmount == current.TotalAmount && submitted.Currency == current.Currency &&
            submitted.StoreAlias == current.StoreAlias && submitted.CustomerId == current.CustomerId &&
            submitted.CustomerEmail == current.CustomerEmail && submitted.CustomerName == current.CustomerName &&
            submitted.CustomerUsername == current.CustomerUsername && submitted.ShippingCountry == current.ShippingCountry;
    }

    private void ClearCache(Guid orderId)
    {
        _cache.Remove(orderId);
        _cache.Remove(orderId.ToString());
    }

    // A request refused because the order is locked is written to the order's activity log,
    // so the store can see why a customer could not pay or change the basket.
    private async Task<T> RecordLockedAsync<T>(Guid orderId, string action, Func<Task<T>> run)
    {
        try
        {
            return await run().ConfigureAwait(false);
        }
        catch (CheckoutConflictException ex) when (ex.Reason is CheckoutConflictReason.Busy or CheckoutConflictReason.PaymentReview)
        {
            // A storefront that keeps retrying must not fill the log with the same line.
            var key = $"ekom-checkout-locked:{orderId}:{action}:{ex.Message}";
            if (!_cache.TryGetValue(key, out _))
            {
                _cache.Set(key, true, LockedLogInterval);
                var review = ex.Reason == CheckoutConflictReason.PaymentReview;
                await LogAsync(orderId,
                    $"Request refused because checkout is locked; action={action}; code={(review ? "paymentReviewRequired" : "checkoutBusy")}; detail={ex.Message}",
                    review ? OrderActivityLogType.Alert : OrderActivityLogType.Info).ConfigureAwait(false);
            }
            throw;
        }
    }

    private static readonly TimeSpan LockedLogInterval = TimeSpan.FromMinutes(1);

    private async Task LogAsync(Guid orderId, string message, OrderActivityLogType logType = OrderActivityLogType.Info)
    {
        try
        {
            await _activity.InsertAsync([new OrderActivityLogWrite(orderId, message, "Customer", DateTime.Now, logType)], CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to persist payment attempt activity. OrderId: {OrderId}; FailureType: {FailureType}", orderId, ex.GetType().Name);
        }
    }

    private async Task ReconciliationAsync(Guid orderId, Guid? attemptId, string reason, bool persist = true)
    {
        if (persist)
        {
            var scope = CheckoutPaymentOperationScope.Current;
            var previouslyPreserved = scope?.PreserveOwnership ?? false;
            if (scope != null) scope.PreserveOwnership = true;
            await using var db = _factory.GetDatabase();
            if (attemptId is Guid id)
            {
                // Never mark the current/newer attempt when a historical token
                // arrives. CompletionPending remains retriable by the verified
                // matching callback, and completed receipts remain terminal.
                await db.GetTable<CheckoutPaymentAttemptData>()
                    .Where(x => x.OrderId == orderId && x.AttemptId == id &&
                        x.State != CheckoutPaymentAttemptState.Completed && x.State != CheckoutPaymentAttemptState.CompletionPending)
                    .Set(x => x.State, CheckoutPaymentAttemptState.ReconciliationRequired)
                    .UpdateAsync(CancellationToken.None).ConfigureAwait(false);
            }
            else
            {
                await db.GetTable<CheckoutPaymentOperationData>().Where(x => x.OrderId == orderId)
                    .Set(x => x.ReconciliationRequired, true).UpdateAsync(CancellationToken.None).ConfigureAwait(false);
            }
            if (scope != null) scope.PreserveOwnership = previouslyPreserved;
        }
        _logger.LogWarning("Payment NEEDS RECONCILIATION. OrderId: {OrderId}; AttemptId: {AttemptId}; Reason: {Reason}", orderId, attemptId, reason);
        await LogAsync(orderId, $"Payment NEEDS RECONCILIATION; attempt={attemptId}; reason={reason}", OrderActivityLogType.Alert).ConfigureAwait(false);
    }

    private static EkomHttpException Conflict(string message, CheckoutConflictReason? reason = null)
        => reason.HasValue ? new CheckoutConflictException(reason.Value, message) : new EkomHttpException(HttpStatusCode.Conflict, message);
}
