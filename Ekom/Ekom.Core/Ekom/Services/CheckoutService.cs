using Ekom.API;
using Ekom.Events;
using Ekom.Exceptions;
using Ekom.Models;
using Ekom.Repositories;
using Ekom.Utilities;
using Microsoft.Extensions.Logging;

namespace Ekom.Services;

/// <summary>
/// Handles order finalisation after successful payment or order completion
/// </summary>
class CheckoutService
{
    readonly ILogger<CheckoutService> _logger;
    readonly OrderRepository _orderRepo;
    readonly CouponRepository _couponRepo;
    readonly OrderService _orderService;
    readonly IOrderActivityLogService _orderActivityLogService;
    readonly IMailService _mailService;
    readonly IOrderReviewService _orderReviewService;
    readonly CheckoutReservationService _checkoutReservations;
    readonly IOrderPayments? _payments;

    public CheckoutService(
        ILogger<CheckoutService> logger,
        Configuration config,
        OrderRepository orderRepo,
        CouponRepository couponRepo,
        OrderService orderService,
        DiscountStockRepository discountStockRepo,
        IOrderActivityLogService orderActivityLogService,
        IMailService mailService,
        IStockReservationService reservations,
        CheckoutReservationService checkoutReservations,
        IOrderReviewService orderReviewService,
        IOrderPayments? payments = null)
    {
        _payments = payments;
        _logger = logger;
        _orderRepo = orderRepo;
        _couponRepo = couponRepo;
        _orderService = orderService;
        _orderActivityLogService = orderActivityLogService;
        _mailService = mailService;
        _checkoutReservations = checkoutReservations;
        _orderReviewService = orderReviewService;
    }

    /// <summary>
    /// The payment handed to completion handlers. Missing payment details must never stop a paid order
    /// from completing, so a failure to read them is logged and the payment is left out.
    /// </summary>
    internal static async Task<OrderPaymentAttempt?> LoadPaymentAsync(IOrderPayments? payments, Guid orderId, ILogger logger, CancellationToken ct = default)
    {
        if (payments == null) return null;
        try
        {
            return await Ekom.Payments.OrderPaymentsExtensions.GetCurrentPaymentAsync(payments, orderId, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // See summary.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogError(ex, "Could not read the payment of order {OrderUniqueId} for checkout completion.", orderId);
            return null;
        }
    }

    public async Task CompleteAsync(Guid key, CancellationToken ct = default)
    {
        OrderData? o = null;
        OrderInfo? oi = null;

        try
        {
            _logger.LogInformation("Completing order {OrderId}", key);

            o = await _orderRepo.GetOrderAsync(key, ct).ConfigureAwait(false);

            if (o == null)
            {
                return;
            }

            oi = new OrderInfo(o);

            var model = new CompletingCheckoutEventArgs()
            {
                OrderInfo = oi,
                StockValidation = true,
                UpdateOrderStatus = o.OrderStatus == OrderStatus.OfflinePayment ? false : true,
                Payment = await LoadPaymentAsync(_payments, key, _logger, ct).ConfigureAwait(false),
            };

            // A handler that throws must not stop a paid order from completing. Each handler runs on its own.
            var handlerFailures = await CheckoutEvents.RaiseCompletingCheckoutIsolatedAsync(this, model, ct).ConfigureAwait(false);
            await ReportHandlerFailuresAsync(o.UniqueId, handlerFailures, nameof(CheckoutEvents.CompletingCheckoutAsync)).ConfigureAwait(false);

            if (!await _checkoutReservations.IsCompletedAsync(key, ct).ConfigureAwait(false))
            {
                var requirements = await _checkoutReservations.GetRequirementsAsync(oi, ct, model.StockValidation).ConfigureAwait(false);
                await _checkoutReservations.CompleteStockAsync(key, requirements, oi.ReservationIds, model.StockValidation, ct)
                    .ConfigureAwait(false);
            }

            if (oi.Discount != null)
            {
                try
                {
                    //discount eventar virka ekki (vilt líklega hlusta frekar eftir coupon, þurfum þá coupon klasa og henda honum á orderinfo og orderline og breyta "öllu")
                    //oi.Discount?.OnCouponApply();

                    if (!string.IsNullOrEmpty(oi.Coupon))
                    {
                        if (!await _couponRepo.MarkUsedAsync(oi.Coupon).ConfigureAwait(false))
                        {
                            _logger.LogWarning("Order {OrderId} completed with a coupon that could not be claimed", o.UniqueId);
                            const string message = "The coupon was no longer available when checkout completed. Check the discount applied to this order.";
                            await TryRaiseReviewAsync(o.UniqueId, "coupon-exhausted", "Coupon could not be claimed", message).ConfigureAwait(false);
                            await _orderActivityLogService.AddOrderLogAsync(o.UniqueId, message,
                                logType: OrderActivityLogType.Alert, ct: ct).ConfigureAwait(false);
                        }
                    }
                }
#pragma warning disable CA1031 // Do not catch general exception types
                catch (Exception ex) // Swallow all event subscriber exceptions
#pragma warning restore CA1031 // Do not catch general exception types
                {
                    _logger.LogError(ex, "Error on marking coupon used");
                }
            }

            if (model.UpdateOrderStatus)
            {
                await _orderService.ChangeOrderStatusAsync(o.UniqueId, OrderStatus.ReadyForDispatch)
                    .ConfigureAwait(false);
            }

            string completionMessage = model.UpdateOrderStatus
                ? "Order Completed."
                : "Order Completed. Offline payment.";

            await _orderActivityLogService.AddOrderLogAsync(
                    o.UniqueId,
                    completionMessage,
                    logType: OrderActivityLogType.Success,
                    ct: ct)
                .ConfigureAwait(false);

            await RaiseCompleteCheckoutAsync(o, oi, model).ConfigureAwait(false);
        }
        catch (NotEnoughStockException ex)
        {
            _logger.LogError(
                ex,
                $"Unable to complete paid checkout for customer {o?.CustomerName} {o?.CustomerEmail}. " +
                $"Order id: {oi?.UniqueId}");

            string subject
                = $"Unable to complete paid checkout for customer {o?.CustomerName} {o?.CustomerEmail}. "
                + $"Order id: {oi?.UniqueId}";
            string body
                = $"Unable to complete paid checkout for customer {o?.CustomerName} {o?.CustomerEmail}."
                + $"Order id: {oi?.UniqueId}\r\n";

            if (ex is NotEnoughLineStockException exl)
            {
                body += $"Line {exl.OrderLineKey} and variant == {exl.Variant == true}";
            }

            body += ex.ToString();

            await TryRaiseCompletionReviewAsync(o, ex).ConfigureAwait(false);

            await TrySendAlertAsync(subject, body).ConfigureAwait(false);

            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected checkout error");
            string subject
                = $"Unable to complete paid checkout for customer {o?.CustomerName} {o?.CustomerEmail}. "
                + $"Order id: {oi?.UniqueId}";
            string body
                = $"Unable to complete paid checkout for customer {o?.CustomerName} {o?.CustomerEmail}."
                + $"Order id: {oi?.UniqueId}\r\n\r\n" + ex.ToString();

            await TryRaiseCompletionReviewAsync(o, ex).ConfigureAwait(false);

            await TrySendAlertAsync(subject, body).ConfigureAwait(false);

            throw;
        }
    }

    /// <summary>
    /// Sends the alert email. A mail failure, such as a missing SMTP host, is logged and never replaces
    /// the checkout error that is about to be rethrown.
    /// </summary>
    private async Task TrySendAlertAsync(string subject, string body)
    {
        try
        {
            await _mailService.SendAsync(subject, body).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // The original checkout error matters more than the alert
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _logger.LogWarning(ex, "Could not send the checkout alert email");
        }
    }

    private async Task ReportHandlerFailuresAsync(Guid orderId, IReadOnlyList<CheckoutHandlerFailure> failures, string eventName)
    {
        if (failures.Count == 0) return;

        foreach (var failure in failures)
        {
            _logger.LogError(failure.Error, "A {Event} handler {Handler} failed for order {OrderId}. The order is completed anyway.",
                eventName, failure.Handler, orderId);
        }

        await TryRaiseReviewAsync(
            orderId,
            "completion-handler-failed",
            "Code that runs on order completion failed",
            "The order was completed, but code that runs when an order completes failed. An integration, such as an export to another system, may not have received this order. See the application log.").ConfigureAwait(false);

        var stage = eventName == nameof(CheckoutEvents.CompletingCheckoutAsync) ? "during" : "after";
        foreach (var failure in failures)
        {
            // Exception messages may include request bodies, credentials or customer data.
            var message = $"Handler {failure.Handler} failed {stage} order completion ({failure.Error.GetType().Name}). See the application log for details.";
            try
            {
                await _orderActivityLogService.AddOrderLogAsync(orderId, message,
                    logType: OrderActivityLogType.Alert, ct: CancellationToken.None).ConfigureAwait(false);
            }
#pragma warning disable CA1031 // An activity log failure must not interrupt a paid checkout.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                _logger.LogWarning(ex, "Could not record checkout handler failure in the activity log for order {OrderId}", orderId);
            }
        }
    }

    /// <summary>
    /// Tells subscribers that the order is completed, so they can send it on, for example to an ERP system.
    /// Nothing here can fail the order: it is already complete.
    /// </summary>
    private async Task RaiseCompleteCheckoutAsync(OrderData completedData, IOrderInfo completedWith, CompletingCheckoutEventArgs settings)
    {
        Guid orderId = completedData.UniqueId;

        try
        {
            // Read the order again so handlers see the status completion gave it.
            OrderData? data = await _orderRepo.GetOrderAsync(orderId, CancellationToken.None).ConfigureAwait(false);

            var args = new CompleteCheckoutEventArgs
            {
                OrderData = data ?? completedData,
                OrderInfo = data != null ? new OrderInfo(data) : completedWith,
                Payment = settings.Payment,
#pragma warning disable CS0618 // Still filled in, so handlers that read them see what completion did
                StockValidation = settings.StockValidation,
                UpdateOrderStatus = settings.UpdateOrderStatus,
#pragma warning restore CS0618
            };

            var failures = await CheckoutEvents.RaiseCompleteCheckoutIsolatedAsync(this, args).ConfigureAwait(false);

            await ReportHandlerFailuresAsync(orderId, failures, nameof(CheckoutEvents.CompleteCheckoutAsync)).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // The order is already completed
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _logger.LogError(ex, "Could not raise {Event} for completed order {OrderId}", nameof(CheckoutEvents.CompleteCheckoutAsync), orderId);
        }
    }

    private Task TryRaiseCompletionReviewAsync(OrderData? order, Exception failure)
    {
        if (order == null || failure is OperationCanceledException) return Task.CompletedTask;

        bool stockFailure = failure is NotEnoughStockException;
        return TryRaiseReviewAsync(
            order.UniqueId,
            stockFailure ? "completion-stock-failed" : "completion-failed",
            "Order completion failed",
            stockFailure
                ? "Order completion failed because stock was unavailable. Check payment and stock before retrying."
                : "An unexpected error occurred while completing the order. Check payment, stock and order status before retrying.");
    }

    private async Task TryRaiseReviewAsync(Guid orderId, string code, string title, string message)
    {
        try
        {
            // Record the issue even when the original request has been cancelled.
            await _orderReviewService.RaiseAsync(orderId, "checkout", code, title, message, CancellationToken.None)
                .ConfigureAwait(false);
        }
#pragma warning disable CA1031 // Recording a review must not replace the checkout failure or prevent completion.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _logger.LogError(ex, "Could not record checkout review {ReviewCode} for order {OrderId}", code, orderId);
        }
    }
}
