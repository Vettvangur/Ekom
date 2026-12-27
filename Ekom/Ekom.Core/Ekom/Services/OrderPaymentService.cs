using Ekom.Events;
using Ekom.Exceptions;
using Ekom.Models;
using Ekom.Models.Orders;
using Ekom.Models.Payments;
using Ekom.Repositories;
using LinqToDB;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace Ekom.Services;

internal sealed class OrderPaymentService : IOrderPayments
{
    private readonly DatabaseFactory _factory;
    private readonly Configuration _configuration;
    private readonly IMemoryCache _cache;
    private readonly IEnumerable<IOrderStatusPersistenceHandler> _handlers;
    private readonly ILogger<OrderPaymentService> _logger;
    private readonly IServiceProvider? _services;

    public OrderPaymentService(DatabaseFactory factory, Configuration configuration, IMemoryCache cache,
        IEnumerable<IOrderStatusPersistenceHandler> handlers, ILogger<OrderPaymentService> logger,
        IServiceProvider? services = null)
    {
        _services = services;
        _factory = factory;
        _configuration = configuration;
        _cache = cache;
        _handlers = handlers;
        _logger = logger;
    }

    public async Task<OrderPayment> CreateAsync(NewOrderPayment payment, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(payment);
        if (payment.OrderUniqueId == Guid.Empty)
            throw new ArgumentException("A payment must belong to an order.", nameof(payment));

        var now = payment.CreatedUtc?.ToUniversalTime() ?? DateTime.UtcNow;
        var row = new OrderPayment
        {
            PaymentId = payment.PaymentId == Guid.Empty ? Guid.NewGuid() : payment.PaymentId,
            OrderUniqueId = payment.OrderUniqueId,
            OrderNumber = payment.OrderNumber,
            AttemptId = payment.AttemptId,
            StoreAlias = payment.StoreAlias,
            ProviderKey = payment.ProviderKey,
            ProviderName = payment.ProviderName,
            ProviderType = payment.ProviderType,
            Amount = payment.Amount,
            Currency = payment.Currency,
            ProviderReference = payment.ProviderReference,
            Settings = payment.Settings,
            ProviderData = payment.ProviderData,
            Member = payment.Member,
            IPAddress = payment.IPAddress,
            UserAgent = payment.UserAgent,
            CreatedUtc = now,
        };

        await using var db = _factory.GetDatabase();
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);
        row.Sequence = Convert.ToInt32(await db.InsertWithIdentityAsync(row, token: ct).ConfigureAwait(false), CultureInfo.InvariantCulture);
        await db.InsertAsync(new OrderPaymentTransaction
        {
            PaymentId = row.PaymentId,
            OrderUniqueId = row.OrderUniqueId,
            Type = PaymentTransactionType.Requested,
            Amount = row.Amount,
            Currency = row.Currency,
            Actor = string.IsNullOrWhiteSpace(payment.Actor) ? "Customer" : payment.Actor,
            OccurredUtc = now,
            ReceivedUtc = now,
            IdempotencyKey = $"{row.PaymentId:N}:{PaymentTransactionType.Requested}",
        }, token: ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);

        _logger.LogInformation(
            "Payment requested. OrderNumber: {OrderNumber} OrderId: {OrderUniqueId} PaymentId: {PaymentId} Provider: {PaymentProvider} Amount: {Amount} {Currency}",
            row.OrderNumber, row.OrderUniqueId, row.PaymentId, row.ProviderName, row.Amount, row.Currency);
        return row;
    }

    public async Task<PaymentRecordResult> RecordAsync(PaymentTransaction transaction, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        if (transaction.Type == PaymentTransactionType.Manual)
            throw new ArgumentException("Manual payment status changes are made through the order state service.", nameof(transaction));

        // Finish committing a verified capture or authorization even if the browser goes away
        // during COMMIT. Earlier reads and writes can still be cancelled and rolled back.
        var checkout = ShouldComplete(transaction.Type, transaction.SkipCheckoutCompletion);
        var completionToken = checkout ? CancellationToken.None : ct;
        OrderPayment payment;
        OrderPaymentTransaction row;
        PaymentStatus? previousStatus = null;
        PaymentStatus? status = null;
        string? amountMismatch = null;
        OrderData? changedOrder = null;
        OrderStatuses statusesBefore = default;

        await using (var db = _factory.GetDatabase())
        {
            await using var dbTransaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);
            payment = await db.OrderPayments.SingleOrDefaultAsync(x => x.PaymentId == transaction.PaymentId, ct).ConfigureAwait(false)
                ?? throw new InvalidOperationException($"Payment {transaction.PaymentId} does not exist.");

            var key = string.IsNullOrWhiteSpace(transaction.IdempotencyKey)
                ? $"{payment.PaymentId:N}:{transaction.Type}:{transaction.TransactionId}"
                : transaction.IdempotencyKey;
            var existing = await db.OrderPaymentTransactions.FirstOrDefaultAsync(x => x.IdempotencyKey == key, ct).ConfigureAwait(false);
            var order = await db.OrderData.SingleOrDefaultAsync(x => x.UniqueId == payment.OrderUniqueId, ct).ConfigureAwait(false);
            if (existing != null)
            {
                // The same provider callback delivered again: nothing new is stored. If the first
                // delivery stopped before the order was completed, this one finishes the job.
                var retryCheckout = ShouldComplete(existing.Type, transaction.SkipCheckoutCompletion);
                await dbTransaction.CommitAsync(retryCheckout ? CancellationToken.None : ct).ConfigureAwait(false);
                return await FinishCheckoutAsync(payment, existing, order?.Status.PaymentStatus, recorded: false,
                    retryCheckout, ct).ConfigureAwait(false);
            }

            var now = DateTime.UtcNow;
            row = new OrderPaymentTransaction
            {
                PaymentId = payment.PaymentId,
                OrderUniqueId = payment.OrderUniqueId,
                Type = transaction.Type,
                Amount = transaction.Amount ?? payment.Amount,
                Currency = payment.Currency,
                TransactionId = transaction.TransactionId,
                AuthorizationCode = transaction.AuthorizationCode,
                MaskedCardNumber = transaction.MaskedCardNumber,
                CardBrand = transaction.CardBrand,
                PaymentMethod = transaction.PaymentMethod,
                Message = transaction.Message,
                Actor = string.IsNullOrWhiteSpace(transaction.Actor) ? payment.ProviderName : transaction.Actor,
                OccurredUtc = transaction.OccurredUtc?.ToUniversalTime() ?? now,
                ReceivedUtc = now,
                IdempotencyKey = key,
                Details = transaction.Details is { Count: > 0 } ? JsonSerializer.Serialize(transaction.Details) : null,
                RawData = transaction.RawData,
            };
            row.Id = Convert.ToInt32(await db.InsertWithIdentityAsync(row, token: ct).ConfigureAwait(false), CultureInfo.InvariantCulture);

            if (!string.IsNullOrWhiteSpace(transaction.TransactionId) && string.IsNullOrWhiteSpace(payment.TransactionId))
            {
                payment.TransactionId = transaction.TransactionId;
                await db.OrderPayments.Where(x => x.PaymentId == payment.PaymentId)
                    .Set(x => x.TransactionId, transaction.TransactionId).UpdateAsync(ct).ConfigureAwait(false);
            }

            if (order != null)
            {
                previousStatus = order.Status.PaymentStatus;
                statusesBefore = OrderStateRules.Statuses(order);
                changedOrder = order;
                status = await ApplyStatusAsync(db, order, ct).ConfigureAwait(false);
                amountMismatch = await DescribeAmountMismatchAsync(db, order, row, ct).ConfigureAwait(false);
                await db.InsertAsync(new OrderActivityLog
                {
                    UniqueID = Guid.NewGuid(),
                    Key = order.UniqueId,
                    Date = DateTime.Now,
                    UserName = row.Actor ?? string.Empty,
                    LogType = LogType(row.Type),
                    Log = ActivityMessage(payment, row),
                }, token: ct).ConfigureAwait(false);
            }

            await dbTransaction.CommitAsync(completionToken).ConfigureAwait(false);
        }

        _cache.Remove(payment.OrderUniqueId);
        _cache.Remove(payment.OrderUniqueId.ToString());

        _logger.Log(row.Type is PaymentTransactionType.Failed ? LogLevel.Warning : LogLevel.Information,
            "Payment {PaymentEvent}. OrderNumber: {OrderNumber} OrderId: {OrderUniqueId} PaymentId: {PaymentId} Provider: {PaymentProvider} Amount: {Amount} {Currency} TransactionId: {TransactionId} PaymentStatus: {PaymentStatus}",
            row.Type, payment.OrderNumber, payment.OrderUniqueId, payment.PaymentId, payment.ProviderName, row.Amount, row.Currency,
            row.TransactionId, status);

        // A browser redirect can disappear as soon as the provider confirms payment. After commit
        // keep awaiting the work in this scope, but don't let RequestAborted interrupt it.
        try
        {
            await OrderEvents.OnPaymentRecordedAsync(this, new PaymentRecordedEventArgs
            {
                Payment = payment,
                Transaction = row,
                PreviousPaymentStatus = previousStatus,
                PaymentStatus = status,
            }, completionToken).ConfigureAwait(false);
            if (changedOrder != null)
                await OrderEvents.RaiseStatusChangesAsync(this, changedOrder, statusesBefore, completionToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (checkout)
        {
            await LogCheckoutAsync(payment, "Payment recorded but a payment or status handler failed before checkout.", ex).ConfigureAwait(false);
            throw;
        }

        if (amountMismatch != null)
        {
            await RaiseReviewAsync(payment, "amount-mismatch", "Paid amount differs from the order total", amountMismatch).ConfigureAwait(false);
        }

        return await FinishCheckoutAsync(payment, row, status, recorded: true, checkout, ct).ConfigureAwait(false);
    }

    private static bool ShouldComplete(PaymentTransactionType type, bool skip)
        => !skip && type is PaymentTransactionType.Captured or PaymentTransactionType.Authorized;

    private async Task<PaymentRecordResult> FinishCheckoutAsync(OrderPayment payment, OrderPaymentTransaction row,
        PaymentStatus? status, bool recorded, bool checkout, CancellationToken requestToken)
    {
        var result = new PaymentRecordResult(recorded, status, row);
        if (!checkout) return result;

        var action = recorded ? "Checkout" : "Checkout retry";
        var completed = false;
        try
        {
            completed = await CompleteCheckoutAsync(payment, CancellationToken.None).ConfigureAwait(false);
            if (!completed) return result;

            status = await ReapplyStatusAfterCompletionAsync(payment.OrderUniqueId, CancellationToken.None).ConfigureAwait(false) ?? status;
        }
        catch (Exception ex)
        {
            var message = completed
                ? $"{action} completed but refreshing the payment status failed."
                : $"{action} failed after payment was recorded.";
            await LogCheckoutAsync(payment, message, ex).ConfigureAwait(false);
            throw;
        }

        if (requestToken.IsCancellationRequested || !recorded)
        {
            var message = requestToken.IsCancellationRequested
                ? $"{action} completed even though the payment request was cancelled."
                : "Checkout completed on retry using the existing payment.";
            await LogCheckoutAsync(payment, message).ConfigureAwait(false);
        }
        return result with { PaymentStatus = status, CheckoutCompleted = true };
    }

    private async Task LogCheckoutAsync(OrderPayment payment, string message, Exception? failure = null)
    {
        // Never copy provider payloads, customer data or arbitrary exception messages into Manager.
        if (failure != null)
        {
            var reason = failure switch
            {
                CheckoutConflictException { Reason: CheckoutConflictReason.PaymentReview } => "The payment attempt requires review. Check the checkout lock and payment attempts.",
                CheckoutConflictException { Reason: CheckoutConflictReason.Busy } => "Another checkout operation holds the lock.",
                CheckoutConflictException conflict => $"Checkout conflict ({conflict.Reason}).",
                NotEnoughStockException => "Insufficient stock.",
                DbException => "A database operation failed.",
                OperationCanceledException => "A checkout operation was cancelled.",
                _ => "Check the application logs for details.",
            };
            message += $" {reason} Error: {failure.GetType().Name}.";
        }

        message += $" {PaymentReferences(payment)}";

        try
        {
            await using var db = _factory.GetDatabase();
            await db.InsertAsync(new OrderActivityLog
            {
                UniqueID = Guid.NewGuid(),
                Key = payment.OrderUniqueId,
                Date = DateTime.Now,
                UserName = "Ekom",
                LogType = failure == null ? OrderActivityLogType.Success : OrderActivityLogType.Alert,
                Log = message,
            }, token: CancellationToken.None).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // Diagnostics must not change the payment outcome or mask a checkout failure.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _logger.LogError(ex, "Could not save checkout activity for order {OrderId}, payment {PaymentId}: {CheckoutActivity}",
                payment.OrderUniqueId, payment.PaymentId, message);
        }
    }

    /// <summary>
    /// What was captured or authorized against what the order costs. Gateways round to whole currency units,
    /// so only a difference of one unit or more counts.
    /// </summary>
    private static async Task<string?> DescribeAmountMismatchAsync(DbContext db, OrderData order, OrderPaymentTransaction row, CancellationToken ct)
    {
        if (row.Type is not (PaymentTransactionType.Captured or PaymentTransactionType.Authorized)) return null;

        decimal paid = row.Amount;
        if (row.Type == PaymentTransactionType.Captured)
        {
            var captured = nameof(PaymentTransactionType.Captured);
            paid = await db.OrderPaymentTransactions.Where(x => x.OrderUniqueId == order.UniqueId && x.TypeCol == captured)
                .SumAsync(x => x.Amount, ct).ConfigureAwait(false);
        }

        if (Math.Abs(paid - order.TotalAmount) < 1m) return null;

        var verb = row.Type == PaymentTransactionType.Captured ? "captured" : "authorized";
        return string.Create(CultureInfo.InvariantCulture,
            $"{paid} {row.Currency} was {verb}, but the order total is {order.TotalAmount}. The order may have changed after the customer was sent to pay. Check the payment before the order is handled. PaymentId: {row.PaymentId}.");
    }

    /// <summary>
    /// Flags the order for a person to look at, in the manager's Needs review view. A payment that does not
    /// match its order must be seen; failing to flag it must not undo the payment record.
    /// </summary>
    private async Task RaiseReviewAsync(OrderPayment payment, string code, string title, string message)
    {
        if (_services?.GetService(typeof(IOrderReviewService)) is not IOrderReviewService reviews) return;
        try
        {
            await reviews.RaiseAsync(payment.OrderUniqueId, "payment", code, title, message, CancellationToken.None).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // See summary.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _logger.LogError(ex, "Could not record payment review {ReviewCode}. OrderNumber: {OrderNumber} OrderId: {OrderUniqueId} PaymentId: {PaymentId}",
                code, payment.OrderNumber, payment.OrderUniqueId, payment.PaymentId);
        }
    }

    /// <summary>
    /// Completing checkout moves the order on through the legacy status, which assumes the order is paid.
    /// An order completed by an authorization is not paid yet: put the calculated status back.
    /// The legacy status is left as completion set it, so the order flows on exactly as it does today.
    /// </summary>
    private async Task<PaymentStatus?> ReapplyStatusAfterCompletionAsync(Guid orderId, CancellationToken ct)
    {
        PaymentStatus? status;
        OrderData? order;
        OrderStatuses statusesBefore;
        await using (var db = _factory.GetDatabase())
        {
            await using var dbTransaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);
            order = await db.OrderData.SingleOrDefaultAsync(x => x.UniqueId == orderId, ct).ConfigureAwait(false);
            if (order == null) return null;
            statusesBefore = OrderStateRules.Statuses(order);
            status = await ApplyStatusAsync(db, order, ct, projectLegacy: false).ConfigureAwait(false);
            await dbTransaction.CommitAsync(ct).ConfigureAwait(false);
        }
        _cache.Remove(orderId);
        _cache.Remove(orderId.ToString());
        await OrderEvents.RaiseStatusChangesAsync(this, order, statusesBefore, ct).ConfigureAwait(false);
        return status;
    }

    /// <summary>
    /// A captured or authorized payment completes the checkout of an order that is still waiting for its
    /// payment. The legacy status check makes this safe to call again for a repeated callback.
    /// </summary>
    private async Task<bool> CompleteCheckoutAsync(OrderPayment payment, CancellationToken ct)
    {
        var completion = _services?.GetService(typeof(ICheckoutCompletion)) as ICheckoutCompletion;
        if (completion == null) return false;

        string? legacyStatus;
        await using (var db = _factory.GetDatabase())
        {
            legacyStatus = await db.OrderData.Where(x => x.UniqueId == payment.OrderUniqueId)
                .Select(x => x.OrderStatusCol).FirstOrDefaultAsync(ct).ConfigureAwait(false);
        }
        if (legacyStatus != nameof(Utilities.OrderStatus.WaitingForPayment)) return false;

        var completed = await completion.CompleteAsync(payment.OrderUniqueId, payment.AttemptId, ct).ConfigureAwait(false);
        if (!completed)
        {
            await RaiseReviewAsync(payment, "paid-checkout-changed", "Payment received for a changed checkout",
                string.Create(CultureInfo.InvariantCulture,
                    $"A payment of {payment.Amount} {payment.Currency} through {payment.ProviderName} was received, but the checkout it was started from was changed or released before the payment arrived, so the order was not completed. Compare the payment with the order before completing or refunding it. PaymentId: {payment.PaymentId}."))
                .ConfigureAwait(false);
            _logger.LogWarning(
                "Payment captured but checkout needs reconciliation. OrderNumber: {OrderNumber} OrderId: {OrderUniqueId} PaymentId: {PaymentId} AttemptId: {PaymentAttemptId}",
                payment.OrderNumber, payment.OrderUniqueId, payment.PaymentId, payment.AttemptId);
        }
        return completed;
    }

    /// <summary>
    /// Writes the calculated payment status to the order. Orders that have not been moved to the
    /// independent statuses yet are left alone: their status still comes from the legacy record.
    /// </summary>
    private async Task<PaymentStatus?> ApplyStatusAsync(DbContext db, OrderData order, CancellationToken ct, bool projectLegacy = true)
    {
        var current = order.Status;
        if (order.StatusMappingVersion == 0 || current.RequiresReview) return current.PaymentStatus;

        var rows = await db.OrderPaymentTransactions.Where(x => x.OrderUniqueId == order.UniqueId).ToListAsync(ct).ConfigureAwait(false);
        var calculated = PaymentStatusCalculator.Calculate(rows, order.TotalAmount);
        if (calculated == null || calculated == current.PaymentStatus) return current.PaymentStatus;

        var previousLegacy = order.OrderStatusCol;
        order.PaymentStateCol = calculated.ToString();
        OrderStateRules.AutoClose(order, _configuration.AutoClosePaidAndFulfilledOrders(order.StoreAlias));
        if (projectLegacy) order.OrderStatusCol = OrderStateRules.Project(order);
        order.StatusRevision = checked(order.StatusRevision + 1);
        order.UpdateDate = DateTime.Now;
        await OrderStateService.WriteStateAsync(db, order, ct).ConfigureAwait(false);
        if (previousLegacy != order.OrderStatusCol)
        {
            foreach (var handler in _handlers)
                await handler.PersistAsync(db, order, previousLegacy, ct).ConfigureAwait(false);
        }
        return calculated;
    }

    internal static OrderPaymentTransaction ManualTransaction(Guid orderId, PaymentStatus status, string? userName, string? currency = null)
    {
        var now = DateTime.UtcNow;
        return new OrderPaymentTransaction
        {
            OrderUniqueId = orderId,
            Type = PaymentTransactionType.Manual,
            ManualStatusCol = status.ToString(),
            Currency = currency,
            Actor = userName,
            Message = $"Payment status set to {status}",
            OccurredUtc = now,
            ReceivedUtc = now,
            IdempotencyKey = $"manual:{Guid.NewGuid():N}",
        };
    }

    private static OrderActivityLogType LogType(PaymentTransactionType type) => type switch
    {
        PaymentTransactionType.Captured or PaymentTransactionType.Authorized => OrderActivityLogType.Success,
        PaymentTransactionType.Failed => OrderActivityLogType.Alert,
        _ => OrderActivityLogType.Info,
    };

    private static string ActivityMessage(OrderPayment payment, OrderPaymentTransaction row)
    {
        var outcome = row.Type switch
        {
            PaymentTransactionType.Captured => "Payment successful",
            PaymentTransactionType.Authorized => "Payment authorized",
            PaymentTransactionType.Failed => "Payment failed",
            PaymentTransactionType.Cancelled => "Payment cancelled",
            PaymentTransactionType.Voided => "Payment voided",
            PaymentTransactionType.Refunded => "Payment refunded",
            PaymentTransactionType.Note => "Payment note",
            _ => "Payment requested",
        };
        var message = string.Create(CultureInfo.InvariantCulture,
            $"{outcome}. Order number: {payment.OrderNumber}; Amount: {row.Amount} {row.Currency}; Payment provider: {payment.ProviderName}");
        if (!string.IsNullOrWhiteSpace(row.TransactionId)) message += $"; Transaction ID: {row.TransactionId}";
        if (!string.IsNullOrWhiteSpace(row.Message)) message += $"; {row.Message}";
        return message + $"; {PaymentReferences(payment)}";
    }

    private static string PaymentReferences(OrderPayment payment)
    {
        var references = $"PaymentId: {payment.PaymentId}.";
        if (payment.AttemptId is Guid attemptId) references += $" AttemptId: {attemptId}.";
        if (Activity.Current is { } activity) references += $" TraceId: {activity.TraceId}.";
        return references;
    }

    public async Task<OrderPayment?> GetAsync(Guid paymentId, CancellationToken ct = default)
    {
        await using var db = _factory.GetDatabase();
        return await db.OrderPayments.SingleOrDefaultAsync(x => x.PaymentId == paymentId, ct).ConfigureAwait(false);
    }

    public async Task<OrderPayment?> GetByProviderReferenceAsync(string providerType, string providerReference, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(providerReference)) return null;
        await using var db = _factory.GetDatabase();
        // Payments copied from rows older than provider stamps have no provider type.
        return await db.OrderPayments
            .Where(x => x.ProviderReference == providerReference
                && (x.ProviderType == providerType || x.ProviderType == null || x.ProviderType == ""))
            .OrderByDescending(x => x.Sequence).FirstOrDefaultAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<OrderPayment>> GetOpenPaymentsAsync(string providerType, DateTime createdAfterUtc, CancellationToken ct = default)
    {
        await using var db = _factory.GetDatabase();
        var requested = nameof(PaymentTransactionType.Requested);
        // Payments copied from rows older than provider stamps have no provider type; the provider recognises its own.
        return await db.OrderPayments
            .Where(x => x.CreatedUtc > createdAfterUtc
                && (x.ProviderType == providerType || x.ProviderType == null || x.ProviderType == "")
                && !db.OrderPaymentTransactions.Any(t => t.PaymentId == x.PaymentId && t.TypeCol != requested))
            .OrderBy(x => x.Sequence).ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<Guid?> FindOrderAsync(string paymentIdOrTransactionId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(paymentIdOrTransactionId)) return null;
        var value = paymentIdOrTransactionId.Trim();
        await using var db = _factory.GetDatabase();
        if (Guid.TryParse(value, out var paymentId))
        {
            var byId = await db.OrderPayments.Where(x => x.PaymentId == paymentId)
                .Select(x => (Guid?)x.OrderUniqueId).FirstOrDefaultAsync(ct).ConfigureAwait(false);
            if (byId != null) return byId;
        }
        return await db.OrderPaymentTransactions.Where(x => x.TransactionId == value)
            .Select(x => (Guid?)x.OrderUniqueId).FirstOrDefaultAsync(ct).ConfigureAwait(false);
    }

    public async Task<OrderPaymentsView> GetForOrderAsync(Guid orderId, CancellationToken ct = default)
    {
        await using var db = _factory.GetDatabase();
        var payments = await db.OrderPayments.Where(x => x.OrderUniqueId == orderId).ToListAsync(ct).ConfigureAwait(false);
        var rows = await db.OrderPaymentTransactions.Where(x => x.OrderUniqueId == orderId).ToListAsync(ct).ConfigureAwait(false);
        return BuildView(payments, rows);
    }

    public async Task<IReadOnlyDictionary<Guid, OrderPaymentAttempt>> GetCurrentPaymentsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(orderIds);
        var result = new Dictionary<Guid, OrderPaymentAttempt>();
        if (orderIds.Count == 0) return result;

        await using var db = _factory.GetDatabase();
        // Batches keep the id lists within what the database accepts in one query.
        foreach (var chunk in orderIds.Distinct().Chunk(500))
        {
            // A list, so the provider translates Contains to SQL on every target framework.
            var batch = chunk.ToList();
            var payments = await db.OrderPayments.Where(x => batch.Contains(x.OrderUniqueId)).ToListAsync(ct).ConfigureAwait(false);
            if (payments.Count == 0) continue;
            var rows = await db.OrderPaymentTransactions.Where(x => batch.Contains(x.OrderUniqueId)).ToListAsync(ct).ConfigureAwait(false);
            var rowsByOrder = rows.ToLookup(x => x.OrderUniqueId);
            foreach (var group in payments.GroupBy(x => x.OrderUniqueId))
            {
                if (BuildView(group.ToList(), rowsByOrder[group.Key].ToList()).Current is { } current)
                {
                    result[group.Key] = current;
                }
            }
        }
        return result;
    }

    internal static OrderPaymentsView BuildView(IReadOnlyCollection<OrderPayment> payments, IReadOnlyCollection<OrderPaymentTransaction> rows)
    {
        var attempts = payments.OrderByDescending(x => x.Sequence).Select(payment =>
        {
            var own = rows.Where(x => x.PaymentId == payment.PaymentId).OrderBy(x => x.OccurredUtc).ThenBy(x => x.Id).ToList();
            var captured = own.FirstOrDefault(x => x.Type == PaymentTransactionType.Captured);
            var authorized = own.FirstOrDefault(x => x.Type == PaymentTransactionType.Authorized);
            // The newest row that carries the value wins, so a capture's details replace an authorization's.
            string? Latest(Func<OrderPaymentTransaction, string?> pick)
                => own.Select(pick).LastOrDefault(x => !string.IsNullOrWhiteSpace(x));
            return new OrderPaymentAttempt
            {
                PaymentId = payment.PaymentId,
                AttemptId = payment.AttemptId,
                Provider = payment.ProviderName,
                ProviderType = payment.ProviderType,
                RawData = Latest(x => x.RawData),
                Status = PaymentStatusCalculator.DescribeAttempt(own),
                Amount = payment.Amount,
                Currency = payment.Currency,
                TransactionId = payment.TransactionId ?? Latest(x => x.TransactionId),
                CreatedUtc = payment.CreatedUtc,
                AuthorizedUtc = authorized?.OccurredUtc,
                CapturedUtc = captured?.OccurredUtc,
                AuthorizationCode = Latest(x => x.AuthorizationCode),
                MaskedCardNumber = Latest(x => x.MaskedCardNumber),
                CardBrand = Latest(x => x.CardBrand),
                PaymentMethod = Latest(x => x.PaymentMethod),
                Message = own.LastOrDefault(x => x.Type is PaymentTransactionType.Failed or PaymentTransactionType.Cancelled)?.Message,
                Details = own.LastOrDefault(x => !string.IsNullOrWhiteSpace(x.Details))?.GetDetails() ?? Array.Empty<PaymentDetail>(),
                Events = own.Select(ToEvent).ToList(),
            };
        }).ToList();

        var current = attempts.FirstOrDefault(x => x.CapturedUtc != null)
            ?? attempts.FirstOrDefault(x => x.Status == nameof(PaymentStatus.Authorized))
            ?? attempts.FirstOrDefault();
        var manual = rows.Where(x => x.Type == PaymentTransactionType.Manual)
            .OrderByDescending(x => x.OccurredUtc).ThenByDescending(x => x.Id).Select(ToEvent).ToList();
        return new OrderPaymentsView(current, attempts, manual);
    }

    private static OrderPaymentEvent ToEvent(OrderPaymentTransaction row)
        => new(row.Type.ToString(), row.Amount, row.Currency, row.OccurredUtc, row.Message, row.Actor, row.TransactionId, row.ManualStatusCol);
}
