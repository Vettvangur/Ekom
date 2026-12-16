using Ekom.API;
using Ekom.Cache;
using Ekom.Events;
using Ekom.Exceptions;
using Ekom.Models;
using Ekom.Repositories;
using Ekom.Tracking;
using Ekom.Utilities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Collections.Concurrent;
using System.Globalization;
using System.Threading;

namespace Ekom.Services;

/// <summary>
/// GetOrder and Caching <br />
/// <br />
/// When an OrderInfo is created, it is persisted in Sql immediately. 
/// As a part of that creation, modifications are made which are in turn persisted in sql. <br />
/// A cookie with UniqueId is returned in Response. <br />
/// When the next request arrives, 
/// it uses GetOrder falling back to retrieving from Sql if obj is not in cache.
/// It then makes changes, modifying the OrderInfo object now referenced by the runtime cache 
/// and finally persisting to Sql. <br />
/// When the third request arrives making more modifications, 
/// GetOrder will return the modified OrderInfo from cache, 
/// or from Sql if a restart happened.<br />
/// If an event handler fires, either following creation of an OrderInfo or for subsequent requests,
/// that event handler will follow the same rules as the above cases.
/// It only diverges in regards to where it reads the cookie from, 
/// for event handlers they will likely find the UniqueId in the response cookie.
/// <br />
/// In all cases these requests will have the most up to date OrderInfo. <br />
/// <br />
/// Locking <br />
/// <br />
/// A possible alternative to the current code would be to lock always after grabbing the OrderInfo object<br />
/// Now although two methods might both complete grabbing OrderInfo at the same time and only one continues,
/// there should be no issue since they should be holding a reference to the same object 
/// (so the latter one isn't missing any data).<br />
/// We could then look for a reference to the SemaphoreSlim inside HttpContext.Items in HttpHandlers 
/// before returning the request to take care of Release()'ing the lock.<br />
/// Problems with this approach are that many of the methods contained herein are riddled with calls to grab OrderInfo,
/// likely some paths will grab it multiple times over the course of a call to the service.
/// The question then becomes, where would we place the lock..<br />
/// <br />
/// A better solution might be to attempt a lock in an http handler
/// and release again at the end of the module pipeline.
/// At present I'm not confident enough regarding HttpModule specifics to attempt this. 
/// came across SO posts regarding events firing twice 
/// and docs regarding re-use of HttpApplication 
/// and other stuff which put me off the whole thing..
/// </summary>
partial class OrderService
{
    readonly Configuration _config;
    readonly ICheckoutStockPolicy _stockPolicy;
    readonly ILogger<OrderService> _logger;
    readonly HttpContext? _httpCtx;
    readonly IMemoryCache _memoryCache;
    readonly IMemberService _memberService;
    readonly DiscountCache _discountCache;
    readonly IOrderTrackingService _orderTrackingService;
    readonly IOrderActivityLogService _orderActivityLogService;
    readonly OrderRepository _orderRepository;
    readonly CheckoutPaymentAttemptService? _paymentAttempts;
    readonly CouponRepository _couponRepository;
    readonly IStoreService _storeSvc;
    readonly ContentRequest? _ekmRequest;
    /// <summary>
    /// Ensure all future usages of date for this request point to the same time
    /// </summary>
    readonly DateTime _date;

    /// <summary>
    /// W/o HttpCtx, for usage in Hangfire f.x. ?
    /// </summary>
    public OrderService(
        Configuration config,
        OrderRepository orderRepo,
        CouponRepository couponRepository,
        IOrderActivityLogService orderActivityLogService,
        ILogger<OrderService> logger,
        IStoreService storeService,
        IMemoryCache memoryCache,
        IMemberService memberService,
        DiscountCache discountCache,
        IOrderTrackingService orderTrackingService,
        CheckoutPaymentAttemptService? paymentAttempts = null,
        ICheckoutStockPolicy? stockPolicy = null)
    {
        _logger = logger;
        _stockPolicy = stockPolicy ?? new DefaultCheckoutStockPolicy();

        _config = config;
        _orderRepository = orderRepo;
        _paymentAttempts = paymentAttempts;
        _couponRepository = couponRepository;
        _orderActivityLogService = orderActivityLogService;
        _storeSvc = storeService;
        _discountCache = discountCache;
        _orderTrackingService = orderTrackingService;
        _memoryCache = memoryCache;
        _memberService = memberService;

        _date = DateTime.Now;
    }

    /// <summary>
    /// ctor
    /// </summary>
    public OrderService(
        Configuration config,
        OrderRepository orderRepo,
        CouponRepository couponRepository,
        IOrderActivityLogService orderActivityLogService,
        ILogger<OrderService> logger,
        IStoreService storeService,
        IMemoryCache memoryCache,
        IMemberService memberService,
        DiscountCache discountCache,
        IOrderTrackingService orderTrackingService,
        IHttpContextAccessor httpContextAccessor,
        CheckoutPaymentAttemptService? paymentAttempts = null,
        ICheckoutStockPolicy? stockPolicy = null)
        : this(config, orderRepo, couponRepository, orderActivityLogService, logger, storeService, memoryCache, memberService, discountCache, orderTrackingService, paymentAttempts, stockPolicy)
    {

        try
        {
            _httpCtx = httpContextAccessor.HttpContext;

            Lazy<object>? r = _httpCtx?.Items[Configuration.EkmRequestKey] as Lazy<object>;

            if (r != null && r.Value != null)
            {
                _ekmRequest = r.Value as ContentRequest;
            }
        }
        catch
        {
            _logger.LogWarning("HttpContext is null trying to fetch umbrtmche-ekmRequest, likely running in Hangfire or similar.");
        }

    }

    public Task<OrderInfo?> GetOrderAsync(string storeAlias, CancellationToken ct = default)
    {
        IStore? store = _storeSvc.GetStoreByAlias(storeAlias);

        if (store == null)
        {
            throw new ArgumentNullException($"Could not find store with the alias {storeAlias}");
        }

        return GetOrderAsync(store, ct: ct);
    }

    public async Task<OrderInfo?> GetOrderAsync(IStore store, CancellationToken ct = default)
    {
        if (store.UserBasket && !string.IsNullOrEmpty(_ekmRequest?.User?.Username))
        {
            OrderInfo? orderInfo = await GetOrderAsync(_ekmRequest.User.OrderId, ct: ct).ConfigureAwait(false);

            return await ReturnNonFinalOrderAsync(orderInfo, ct).ConfigureAwait(false);
        }
        else
        {
            string key = CreateKey(store);
            // Get Cart UniqueId from Cookie.
            Guid orderUniqueId = GetOrderIdFromCookie(key);

            // If Cookie Exist then return Cart
            if (orderUniqueId != Guid.Empty)
            {
                OrderInfo? orderInfo = await GetOrderAsync(orderUniqueId, ct: ct).ConfigureAwait(false);

                _logger.LogDebug("GetOrderAsync - Found order with {UniqueId}", orderInfo?.UniqueId);

                //// If the cart is not in the session, fetch order from sql and insert to session
                //if (ApplicationContext.Current.ApplicationCache.RuntimeCache.GetCacheItem(key) == null)
                //{
                //    _log.Debug("Order is not in the session. Creating from sql");

                //    var order = GetOrder(orderUniqueId);

                //    ApplicationContext.Current.ApplicationCache.RuntimeCache.InsertCacheItem<OrderInfo>(key,) = order;
                //}

                //var orderInfo = (OrderInfo)_httpCtx.Session[key];

                return await ReturnNonFinalOrderAsync(orderInfo, ct: ct).ConfigureAwait(false);
            }
        }

        return null;
    }

    /// <summary>
    /// Don't return a final order, they are closed for modification and should be viewed as receipts.
    /// Final orders are retrieved differently.
    /// 
    /// Orders while waiting for payment
    ///	we must stop modification of orders during and after payment
    ///		Example: User sent to valitor to pay, completes payment, valitor takes an hour to send callback, meanwhile user fiddles with his cart while twiddling his thumb and everything goes wrong non-maliciously
    ///			this could happen with simple amount validation as well
    ///	simple validation, compare amount paid and stored order payment amount
    ///		not good if user changes cart but keeps amount to some unknown gain
    ///	more complex validation, compare orderinfo objects or hash orderinfo
    ///		this is more complicated than it sounds, you would need to compare/hash orderlines, payment providers, discounts, coupons, shipping providers and more but not status, not dates........
    ///			what if we change something, add something, we must make sure to modify validation, this will break, will suck, cities will burn and people will die
    ///	
    ///	from my point of view it seems natural to lock the order while we wait for payment.
    ///		What if the user wants to check payment terms for different loan providers, pressing back button after each one
    ///			create new order from old one
    ///
    /// 2023-04-3 - This doesn't work great with most payment providers
    /// As they are async, receipt pages often have to show order data from WaitingForPayment orders.
    /// While the receipt itself can be controlled, oftentimes the header and other portions of page are retrieving order as well.
    /// This will cause a copy to be made despite the customer just completing payment.
    /// 
    /// We probably need some more robust support of cart editing during payment.
    /// F.x. compare cart when sent to payment provider
    /// 
    /// </summary>
    /// <param name="orderInfo"></param>
    /// <param name="ct"></param>
    /// <returns></returns>
#pragma warning disable CS1998 // Async method lacks 'await' operators and will run synchronously
    private async Task<OrderInfo?> ReturnNonFinalOrderAsync(OrderInfo? orderInfo, CancellationToken ct = default)
#pragma warning restore CS1998 // Async method lacks 'await' operators and will run synchronously
    {
        if (orderInfo == null)
        {
            return null;
        }
        //if (orderInfo?.OrderStatus == OrderStatus.WaitingForPayment)
        //{
        //    _logger.LogDebug(
        //        "ReturnNonFinalOrderAsync {UniqueId} - OrderStatus == WaitingForPayment - Cloning old orderdata to new",
        //        orderInfo.UniqueId
        //    );

        //    var newOrder = await CreateEmptyOrderAsync(orderInfo.StoreInfo.Alias)
        //        .ConfigureAwait(false);

        //    // Prefer this to the other way around since new data added is
        //    // less likely to pertain to uniqueness.
        //    var oldData = orderInfo.OrderDataClone();
        //    oldData.UniqueId = newOrder.UniqueId;
        //    oldData.ReferenceId = newOrder.ReferenceId;
        //    oldData.OrderStatus = newOrder.OrderStatus;
        //    oldData.OrderNumber = newOrder.OrderNumber;
        //    oldData.CreateDate = newOrder.CreateDate;
        //    oldData.UpdateDate = newOrder.UpdateDate;

        //    newOrder = new OrderInfo(oldData);

        //    // Fixes the remaining outdated data
        //    await UpdateOrderAndOrderInfoAsync(newOrder, false)
        //        .ConfigureAwait(false);
        //    return newOrder;
        //}

        if (!Order.IsOrderFinal(orderInfo.OrderStatus))
        {
            return orderInfo;
        }

        _logger.LogDebug(
            "ReturnNonFinalOrderAsync {UniqueId} - Requested order is final or not found",
            orderInfo.UniqueId);

        return null;
    }

    public async Task<OrderInfo?> GetCompletedOrderAsync(string storeAlias, CancellationToken ct = default)
    {

        IStore? store = API.Store.Instance.GetStore(storeAlias);

        if (store == null)
        {
            throw new InvalidOperationException($"Could not find store with the alias {storeAlias}");
        }

        // Add timelimit to get the order ? Maybe 1-2 hours ?
        if (store.UserBasket && !string.IsNullOrEmpty(_ekmRequest?.User?.Username))
        {
            Guid currentOrderId = _ekmRequest.User.OrderId;

            if (currentOrderId != Guid.Empty)
            {
                OrderInfo? orderInfo = await GetOrderAsync(currentOrderId, ct).ConfigureAwait(false);

                // A member who has started a new basket has no completed order to show, as with the cookie.
                return Order.IsOrderFinal(orderInfo?.OrderStatus) ? orderInfo : null;
            }

            // Completion clears the member's order reference, so the completed order is no longer found
            // through it. Until the member starts a new basket, their newest completed order in this store is it.
            OrderData? latest = await _orderRepository.GetLatestOrderByUsernameAsync(
                _ekmRequest.User.Username, store.Alias, Order.FinalOrderStatuses, ct).ConfigureAwait(false);

            return latest == null ? null : new OrderInfo(latest);
        }
        else
        {
            string key = CreateKey(store);
            // Get Cart UniqueId from Cookie.
            Guid orderUniqueId = GetOrderIdFromCookie(key);

            // If Cookie Exist then return Cart
            if (orderUniqueId == Guid.Empty) return null;

            OrderInfo? orderInfo = await GetOrderAsync(orderUniqueId).ConfigureAwait(false);

            if (Order.IsOrderFinal(orderInfo?.OrderStatus))
            {
                return orderInfo;
            }
        }

        return null;
    }

    public async Task<OrderInfo?> GetOrderAsync(Guid uniqueId, CancellationToken ct = default)
    {
        string key = uniqueId.ToString();

        if (_memoryCache.TryGetValue(key, out OrderInfo? cached))
        {
            return cached;
        }

        // Shared with cart edits, so a read that misses the cache waits for an edit in progress.
        SemaphoreSlim sem = _orderLocks.Get(uniqueId);
        await sem.WaitAsync(ct).ConfigureAwait(false);

        try
        {
            if (_memoryCache.TryGetValue(key, out cached))
            {
                return cached;
            }

            OrderInfo? orderInfo = await GetOrderInfoAsync(uniqueId, ct).ConfigureAwait(false);
            _memoryCache.Set(key, orderInfo, Configuration.orderInfoCacheTime);
            return orderInfo;
        }
        finally
        {
            sem.Release();
        }
    }

    private async Task<OrderInfo?> GetOrderInfoAsync(Guid uniqueId, CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
        {
            return await Task.FromCanceled<OrderInfo?>(ct).ConfigureAwait(false);
        }

        var orderData = await _orderRepository.GetOrderAsync(uniqueId, ct)
            .ConfigureAwait(false);

        // Here we check if there is any OrderInfo at all to create an OrderInfo out of
        // What could happen was that during the first AddOrderLine call, an empty order is created.
        // Following that an exception is hit during new OrderLine f.x. when calling overridden getters on Products (calling Nav f.x. ?)
        // This would leave a misshapen OrderData record in sql with OrderInfo null.
        // for some reason the OrderInfo constructor allows creation despite orderData.OrderInfo == null
        // so we break here instead (??)
        return orderData?.OrderInfo != null ? new OrderInfo(orderData) : null;
    }

    public async Task ChangeOrderStatusAsync(
        Guid uniqueId,
        OrderStatus status,
        string? userName = null,
        ChangeOrderSettings? settings = null,
        CancellationToken ct = default)
    {
        // ToDo: Lock

        if (settings == null)
        {
            settings = new ChangeOrderSettings();
        }

        var order = await _orderRepository.GetOrderAsync(uniqueId, ct)
                .ConfigureAwait(false);

        if (order == null)
        {
            throw new OrderInfoNotFoundException();
        }

        OrderStatus oldStatus = order.OrderStatus;

        order.OrderStatus = status;

        ClearCustomerOrderReference(order);

        try
        {
            // FireEvents = false (the manager's "Trigger status events" switch) keeps the status change events quiet.
            using var quiet = settings.FireEvents ? null : OrderEvents.SuppressStatusChanges();
            await _orderRepository.UpdateOrderAsync(order, ct)
                .ConfigureAwait(false);
        }
        catch (CheckoutConflictException ex)
        {
            _logger.LogWarning(ex,
                "Order status change blocked for order {OrderNumber} (UniqueId: {OrderUniqueId}): {PreviousStatus} -> {RequestedStatus}.",
                order.OrderNumber,
                uniqueId,
                oldStatus,
                status);
            throw;
        }

        var orderInfo = new OrderInfo(order);
        _memoryCache.Set(
            uniqueId.ToString(),
            orderInfo,
            Configuration.orderInfoCacheTime);

        await _orderActivityLogService.AddOrderLogAsync(
            uniqueId,
            $"Order status changed. From: {oldStatus.ToString()} To: {status.ToString()}",
            userName,
            ct: ct)
            .ConfigureAwait(false);

        _logger.LogDebug(
            "Change Order {OrderNumber} status to {Status}",
            order.OrderNumber,
            status);
    }

    public void ClearCustomerOrderReference(OrderData order)
    {
        if (!Order.IsOrderFinal(order.OrderStatus)) return;

        if (order is { OrderStatus: OrderStatus.ReadyForDispatch, PaidDate: null })
        {
            order.PaidDate = DateTime.Now;
        }

        string? userName = !string.IsNullOrEmpty(order.CustomerUsername)
            ? order.CustomerUsername
            : _httpCtx?.User?.Identity?.Name;

        IStore? store = API.Store.Instance.GetStore(order.StoreAlias);

        if (store != null && store.UserBasket && !string.IsNullOrEmpty((userName)))
        {
            _memberService.Save(new Dictionary<string, object>() {
                { "orderId", "" }
            }, userName);
        }
        else
        {
            _memoryCache.Remove(order.UniqueId.ToString());
        }
    }

    public async Task<OrderInfo> UpdateOrderLineQuantityAsync(
        Guid orderLineId,
        decimal quantity,
        string storeAlias,
        OrderSettings? settings = null,
        CancellationToken ct = default
    )
    {
        if (quantity <= 0)
        {
            return await RemoveOrderLineAsync(orderLineId, storeAlias, settings, ct).ConfigureAwait(false);
        }

        IStore? store = _storeSvc.GetStoreByAlias(storeAlias);

        if (store == null)
        {
            throw new ArgumentNullException("Store is null. " + storeAlias);
        }

        if (settings == null)
        {
            settings = new OrderSettings();
        }

        OrderInfo? orderInfo;
        if (settings.OrderInfo == null)
        {
            orderInfo = await GetOrderAsync(store, ct: ct).ConfigureAwait(false);
        }
        else
        {
            orderInfo = settings.OrderInfo as OrderInfo;
        }

        if (orderInfo == null)
        {
            throw new OrderInfoNotFoundException();
        }

        SemaphoreSlim semaphore = GetOrderLock(orderInfo);
        if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
        }
        try
        {
            await using var operation = await BeginCartEditAsync(orderInfo, "quantity", ct).ConfigureAwait(false);
            using var capability = operation?.Enter();
            OrderLine? orderline = orderInfo.orderLines.FirstOrDefault(x => x.Key == orderLineId);

            if (orderline == null)
            {
                throw new OrderLineNotFoundException("Could not find order line with key: " + orderLineId);
            }

            decimal existingStock;

            IProduct? product = await Catalog.Instance.GetProductAsync(orderline.ProductKey, storeAlias, ct: ct);

            if (product == null)
            {
                throw new ProductNotFoundException("Unable to find product with key " + orderline.ProductKey);
            }

            IVariant? variant = null;

            if (orderline.Product.VariantGroups != null && orderline.Product.VariantGroups.Any(g => g.Variants.Any()))
            {
                OrderedVariant? orderedVariant = orderline.Variant;

                ArgumentNullException.ThrowIfNull(orderedVariant, "Ordered Variant is null");

                variant = await Catalog.Instance.GetVariantAsync(orderedVariant.Key, storeAlias, ct: ct);

                ArgumentNullException.ThrowIfNull(variant, "Variant is null");

                existingStock = Stock.Instance.GetStock(variant.Key, store.Alias);
            }
            else
            {
                existingStock = Stock.Instance.GetStock(product.Key, store.Alias);
            }

            VerifyStock(quantity, existingStock, product, variant, orderInfo, orderline);

            orderline.Quantity = quantity;

            if (settings.FireEvents)
            {
                var updatedEventArgs = new UpdatedOrderlineEventArgs()
                {
                    OrderInfo = orderInfo
                };

                OrderEvents.OnUpdatedOrderline(this, updatedEventArgs);
                await OrderEvents.OnUpdatedOrderlineAsync(this, updatedEventArgs, ct);
            }


            return await UpdateOrderAndOrderInfoAsync(orderInfo, settings.FireOnOrderUpdatedEvent, ct: ct)
                .ConfigureAwait(false);
        }
        finally
        {
            if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
            {
                semaphore.Release();
            }
        }
    }

    public async Task<IOrderInfo?> ChangeCurrencyAsync(Guid uniqueId, string currency, string storeAlias, CancellationToken ct = default)
    {
        IStore? store = _storeSvc.GetStoreByAlias(storeAlias);

        CurrencyModel? storeCurrency = store?.Currencies.FirstOrDefault(x => x.CurrencyValue == currency);

        if (storeCurrency != null)
        {
            OrderInfo? orderInfo = await GetOrderAsync(uniqueId, ct).ConfigureAwait(false);
            if (orderInfo == null) return null;
            var semaphore = GetOrderLock(orderInfo);
            var ownsSemaphore = CheckoutPaymentOperationScope.Current?.OrderId != uniqueId;
            if (ownsSemaphore) await semaphore.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                await using var operation = await BeginCartEditAsync(orderInfo, "currency", ct).ConfigureAwait(false);
                using var capability = operation?.Enter();
                OrderData order = await _orderRepository.GetOrderAsync(uniqueId, ct).ConfigureAwait(false);
                string oldCurrency = order.Currency;
                order.Currency = storeCurrency.ISOCurrencySymbol;
                orderInfo.StoreInfo.Currency = storeCurrency;

                string serializedOrderInfo = JsonConvert.SerializeObject(orderInfo, EkomJsonDotNet.Settings);

                order.OrderInfo = serializedOrderInfo;

                await _orderRepository.UpdateOrderAsync(order, ct).ConfigureAwait(false);

                orderInfo = new OrderInfo(order);

                _memoryCache.Set<OrderInfo>(
                    uniqueId.ToString(),
                    orderInfo,
                    Configuration.orderInfoCacheTime);

                _logger.LogDebug(
                    "Change Currency {OldCurrency}  to {Currency}",
                    oldCurrency,
                    currency);
                return orderInfo;
            }
            finally
            {
                if (ownsSemaphore) semaphore.Release();
            }
        }

        return null;
    }

    public async Task<OrderInfo> AddGiftcardAsync(
        Giftcard giftcard,
        string storeAlias,
        OrderSettings? settings = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(giftcard);

        if (string.IsNullOrWhiteSpace(giftcard.Code))
        {
            throw new ArgumentException("Giftcard code is required", nameof(giftcard));
        }

        if (giftcard.Amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(giftcard), "Giftcard amount must be greater than zero");
        }

        settings ??= new OrderSettings();
        OrderInfo? orderInfo = settings.OrderInfo as OrderInfo
            ?? await GetOrderAsync(storeAlias, ct).ConfigureAwait(false);
        if (orderInfo == null)
        {
            throw new OrderInfoNotFoundException();
        }

        SemaphoreSlim semaphore = GetOrderLock(orderInfo);
        if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
        }

        try
        {
            await using var operation = await BeginCartEditAsync(orderInfo, "giftcard-add", ct).ConfigureAwait(false);
            using var capability = operation?.Enter();
            if (orderInfo.Giftcards.Any(existingGiftcard => string.Equals(
                existingGiftcard.Code,
                giftcard.Code,
                StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException("Giftcard code is already applied", nameof(giftcard));
            }

            orderInfo.Giftcards.Add(giftcard);

            return await UpdateOrderAndOrderInfoAsync(orderInfo, settings.FireOnOrderUpdatedEvent, ct)
                .ConfigureAwait(false);
        }
        finally
        {
            if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
            {
                semaphore.Release();
            }
        }
    }

    public async Task<OrderInfo> RemoveGiftcardAsync(
        string code,
        string storeAlias,
        OrderSettings? settings = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Giftcard code is required", nameof(code));
        }

        settings ??= new OrderSettings();
        OrderInfo? orderInfo = settings.OrderInfo as OrderInfo
            ?? await GetOrderAsync(storeAlias, ct).ConfigureAwait(false);
        if (orderInfo == null)
        {
            throw new OrderInfoNotFoundException();
        }

        SemaphoreSlim semaphore = GetOrderLock(orderInfo);
        if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
        }

        try
        {
            await using var operation = await BeginCartEditAsync(orderInfo, "giftcard-remove", ct).ConfigureAwait(false);
            using var capability = operation?.Enter();
            Giftcard? giftcard = orderInfo.Giftcards.FirstOrDefault(existingGiftcard => string.Equals(
                existingGiftcard.Code,
                code,
                StringComparison.OrdinalIgnoreCase));
            if (giftcard == null)
            {
                throw new ArgumentException("Giftcard code is not applied to the order", nameof(code));
            }

            orderInfo.Giftcards.Remove(giftcard);

            return await UpdateOrderAndOrderInfoAsync(orderInfo, settings.FireOnOrderUpdatedEvent, ct)
                .ConfigureAwait(false);
        }
        finally
        {
            if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
            {
                semaphore.Release();
            }
        }
    }

    public async Task UpdatePaidDateAsync(Guid uniqueId, CancellationToken ct)
    {
        // ToDo: Lock
        OrderData order = await _orderRepository.GetOrderAsync(uniqueId, ct)
            .ConfigureAwait(false);

        order.PaidDate = DateTime.Now;

        await _orderRepository.UpdateOrderAsync(order, ct)
            .ConfigureAwait(false);

        _memoryCache.Remove(uniqueId.ToString());

        _logger.LogDebug(
            "Update Paid Date {OrderNumber}",
            order.OrderNumber);
    }

    /// <summary>
    /// Add order line to cart asynchronously.
    /// </summary>
    /// <exception cref="ArgumentException">productKey</exception>
    /// <exception cref="OrderLineNegativeException">Can indicate a request to modify lines to negative values f.x. </exception>
    /// <exception cref="ProductNotFoundException"></exception>
    /// <exception cref="VariantRequiredException"></exception>
    /// <exception cref="VariantNotFoundException"></exception>
    /// <exception cref="NotEnoughStockException"></exception>
    public async Task<OrderInfo> AddOrderLineAsync(
        Guid productKey,
        decimal quantity,
        string storeAlias,
        AddOrderSettings? settings = null,
        CancellationToken ct = default
    )
    {
        if (productKey == Guid.Empty)
        {
            throw new ArgumentException("Empty product key", nameof(productKey));
        }

        IProduct? product = await Catalog.Instance.GetProductAsync(productKey, storeAlias, ct: ct);

        if (product == null)
        {
            throw new ProductNotFoundException("Unable to find product with key " + productKey);
        }

        IVariant? variant = null;
        if (settings?.VariantKey != null && settings?.VariantKey != Guid.Empty)
        {
            variant = Catalog.Instance.GetVariant(settings.VariantKey.Value, storeAlias);

            if (variant == null)
            {
                throw new VariantNotFoundException("Unable to find variant with key " + settings.VariantKey);
            }

            if (variant.ProductKey != productKey)
            {
                throw new EkomException("Mismatch between product and variant. Ensure chosen variant is a child of given Product");
            }
        }

        OrderLineVariantValidator.Validate(product, variant);

        IStore? store = _storeSvc.GetStoreByAlias(storeAlias);

        return await AddOrderLineAsync(
            product,
            quantity,
            store,
            settings?.OrderAction,
            variant,
            settings,
            ct: ct
        ).ConfigureAwait(false);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="OrderLineNegativeException">Can indicate a request to modify lines to negative values f.x. </exception>
    /// <exception cref="VariantRequiredException"></exception>
    public async Task<OrderInfo> AddOrderLineAsync(
        IProduct product,
        decimal quantity,
        IStore? store,
        OrderAction? action = null,
        IVariant? variant = null,
        OrderSettings? settings = null,
        CancellationToken ct = default
    )
    {
        if (settings == null)
        {
            settings = new OrderSettings();
        }

        // If cart action is null then AddOrUpdate is the default state
        OrderAction cartAction = action != null ? action.Value : OrderAction.AddOrUpdate;

        OrderInfo? orderInfo;
        if (settings.OrderInfo == null)
        {
            orderInfo = await GetOrderAsync(store, ct).ConfigureAwait(false);
        }
        else
        {
            orderInfo = settings.OrderInfo as OrderInfo;
        }

        if (orderInfo == null)
        {
            orderInfo = await CreateEmptyOrderAsync(store.Alias, ct).ConfigureAwait(false);
        }

        _logger.LogDebug("ProductId: {ProductId}" +
            " variantId: {VariantId}" +
            " qty: {Quantity}" +
            " Action: {Action}" +
            " Order: {OrderNumber}" +
            " Store: {Store}" +
            " Cart action {CartAction}",
            product.Id,
            variant?.Key,
            quantity,
            action,
            orderInfo.OrderNumber,
            store.Alias,
            cartAction
        );

        await AddOrderLineToOrderInfoAsync(
            orderInfo,
            product,
            quantity,
            cartAction,
            variant,
            settings, 
            ct: ct).ConfigureAwait(false);

        return orderInfo;
    }

    public async Task<OrderInfo> RemoveOrderLineProductAsync(
        Guid productKey,
        string storeAlias,
        RemoveOrderSettings? settings = null,
        CancellationToken ct = default)
    {
        OrderInfo? orderInfo;
        if (settings?.OrderInfo == null)
        {
            orderInfo = await GetOrderAsync(storeAlias, ct).ConfigureAwait(false);
        }
        else
        {
            orderInfo = settings.OrderInfo as OrderInfo;
        }

        if (orderInfo == null)
        {
            throw new OrderInfoNotFoundException();
        }

        OrderLine? existingOrderLine = null;

        SemaphoreSlim semaphore = GetOrderLock(orderInfo);
        if (!(settings?.IsEventHandler ?? false) && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
        }
        try
        {
            if (orderInfo.OrderLines != null)
            {
                if (settings?.VariantKey != null)
                {
                    existingOrderLine
                        = orderInfo.OrderLines
                            .FirstOrDefault(
                                x => x.Product.Key == productKey
                                && x.Product.VariantGroups
                                    .Any(b => b.Variants.Any(z => z.Key == settings?.VariantKey)))
                            as OrderLine;
                }
                else
                {
                    existingOrderLine
                        = orderInfo.OrderLines.FirstOrDefault(x => x.Product.Key == productKey)
                        as OrderLine;
                }
            }
        }
        finally
        {
            if (!(settings?.IsEventHandler ?? false) && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
            {
                semaphore.Release();
            }
        }

        if (existingOrderLine == null)
        {
            throw new OrderLineNotFoundException("Could not find order line with the given product or variant");
        }

        return await RemoveOrderLineAsync(existingOrderLine.Key, storeAlias, settings, ct)
            .ConfigureAwait(false);
    }

    public async Task<OrderInfo> RemoveOrderLineAsync(
        Guid lineId,
        string storeAlias,
        OrderSettings? settings = null,
        CancellationToken ct = default)
    {
        _logger.LogDebug("Remove OrderLine... LineId: " + lineId);

        if (settings == null)
        {
            settings = new OrderSettings();
        }
        OrderInfo? orderInfo;
        if (settings.OrderInfo == null)
        {
            orderInfo = await GetOrderAsync(storeAlias, ct).ConfigureAwait(false);
        }
        else
        {
            orderInfo = settings.OrderInfo as OrderInfo;
        }

        if (orderInfo == null)
        {
            throw new OrderInfoNotFoundException();
        }

        SemaphoreSlim semaphore = GetOrderLock(orderInfo);
        if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
        }
        try
        {
            await using var operation = await BeginCartEditAsync(orderInfo, "line-remove", ct).ConfigureAwait(false);
            using var capability = operation?.Enter();
            OrderLine? orderLine = orderInfo.OrderLines.FirstOrDefault(x => x.Key == lineId) as OrderLine;

            if (orderLine != null)
            {
                RemoveOrderLine(orderInfo, orderLine);
            }
            else
            {
                throw new OrderLineNotFoundException("Could not find order line with key: " + lineId);
            }

            var updatedEventArgs = new UpdatedOrderlineEventArgs()
            {
                OrderInfo = orderInfo
            };

            if (settings.FireEvents)
            {
                OrderEvents.OnUpdatedOrderline(this, updatedEventArgs);
                await OrderEvents.OnUpdatedOrderlineAsync(this, updatedEventArgs, ct);
                await OrderEvents.OnRemovedOrderlineAsync(this, new RemovedOrderlineEventArgs
                {
                    OrderInfo = orderInfo,
                    OrderLine = orderLine
                }, ct);
            }

            await _orderActivityLogService.AddOrderLogAsync(
                    orderInfo.UniqueId,
                    $"Order line removed. Product: {orderLine.Product.Title} - {orderLine.Product.SKU} {(orderLine.Variant != null ? " Variant: " + orderLine.Variant.SKU : "")}",
                    ct: ct)
                .ConfigureAwait(false);

            return await UpdateOrderAndOrderInfoAsync(updatedEventArgs.OrderInfo, settings.FireOnOrderUpdatedEvent, ct: ct)
                .ConfigureAwait(false);
        }
        finally
        {
            if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
            {
                semaphore.Release();
            }
        }
    }

    //public async Task<OrderInfo> RemoveOrderLinesAsync(
    //    Guid[] lineIds,
    //    string storeAlias,
    //    OrderSettings? settings = null,
    //    CancellationToken ct = default)
    //{
    //    _logger.LogDebug("Remove OrderLines... LineId: " + string.Join(',', lineIds));

    //    if (settings == null)
    //    {
    //        settings = new OrderSettings();
    //    }
    //    OrderInfo? orderInfo;
    //    if (settings.OrderInfo == null)
    //    {
    //        orderInfo = await GetOrderAsync(storeAlias).ConfigureAwait(false);
    //    }
    //    else
    //    {
    //        orderInfo = settings.OrderInfo as OrderInfo;
    //    }

    //    if (orderInfo == null)
    //    {
    //        throw new OrderInfoNotFoundException();
    //    }

    //    SemaphoreSlim semaphore = GetOrderLock(orderInfo);

    //    if (!settings.IsEventHandler)
    //    {
    //        await semaphore.WaitAsync().ConfigureAwait(false);
    //    }
    //    try
    //    {
    //        IEnumerable<IOrderLine> orderLines = orderInfo.OrderLines.Where(x => lineIds.Contains(x.Key));


    //        if (orderLines != null && orderLines.Any())
    //        {
    //            foreach (IOrderLine? orderline in orderLines)
    //            {
    //                RemoveOrderLine(orderInfo, orderline as OrderLine);
    //            }

    //            var updatedEventArgs = new UpdatedOrderlineEventArgs()
    //            {
    //                OrderInfo = orderInfo
    //            };

    //            OrderEvents.OnUpdatedOrderline(this, updatedEventArgs);
    //            await OrderEvents.OnUpdatedOrderlineAsync(this, updatedEventArgs);

    //            return await UpdateOrderAndOrderInfoAsync(orderInfo, settings.FireOnOrderUpdatedEvent, ct: ct)
    //                .ConfigureAwait(false);
    //        }

    //        return orderInfo;

    //    }
    //    finally
    //    {
    //        if (!settings.IsEventHandler)
    //        {
    //            semaphore.Release();
    //        }
    //    }
    //}

    private void RemoveOrderLine(OrderInfo orderInfo, OrderLine orderLine)
    {
        try
        {
            for (int i = orderInfo.orderLines.Count - 1; i >= 0; i--)
            {
                OrderLine linkedLine = orderInfo.orderLines[i];
                if (linkedLine.Settings != null && linkedLine.Settings.Link == orderLine.Key)
                {
                    orderInfo.orderLines.RemoveAt(i);
                }
            }

            orderInfo.orderLines.Remove(orderLine);
        }
        catch (Exception)
        {
            throw new Exception("Failed to remove orderLine");
        }
    }

    public async Task<OrderInfo> ReInitializeOrderLinesAsync(
        string storeAlias,
        OrderSettings? settings = null,
        CancellationToken ct = default)
    {
        _logger.LogDebug("ReInitializeOrderLinesAsync...");

        if (settings == null)
        {
            settings = new OrderSettings();
        }
        OrderInfo? orderInfo;
        if (settings.OrderInfo == null)
        {
            orderInfo = await GetOrderAsync(storeAlias, ct).ConfigureAwait(false);
        }
        else
        {
            orderInfo = settings.OrderInfo as OrderInfo;
        }

        if (orderInfo == null)
        {
            throw new OrderInfoNotFoundException();
        }

        SemaphoreSlim semaphore = GetOrderLock(orderInfo);

        if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
        }
        try
        {
            var previousOrderInfo = orderInfo;
            if (!settings.IsEventHandler
                && _memoryCache.TryGetValue(orderInfo.UniqueId.ToString(), out OrderInfo? latestOrder)
                && latestOrder != null)
            {
                // A staged mutation may have replaced the cache while this refresh waited for the lock.
                orderInfo = latestOrder;
            }

            if (orderInfo.OrderLines.Count == 0)
            {
                return orderInfo;
            }

            await using var operation = await BeginCartEditAsync(orderInfo, "price-refresh", ct).ConfigureAwait(false);
            using var capability = operation?.Enter();

            // Stage pricing changes without clearing the basket or mutating its cached instance.
            // Refreshing an existing quantity is not an add-to-cart stock validation.
            var refreshedOrder = CloneOrderInfo(orderInfo);
            for (var i = 0; i < refreshedOrder.orderLines.Count; i++)
            {
                refreshedOrder.orderLines[i].Coupon = orderInfo.orderLines[i].Coupon;
            }
            var originalLines = refreshedOrder.orderLines.Select(line => new ReinitializeLineState(line)).ToArray();
            var linesByKey = refreshedOrder.orderLines.ToDictionary(line => line.Key);
            foreach (var originalLine in originalLines)
            {
                ct.ThrowIfCancellationRequested();
                var updatedOrder = await RefreshOrderLinePricingAsync(refreshedOrder, linesByKey[originalLine.Key], storeAlias, settings, ct)
                    .ConfigureAwait(false);
                if (!ReferenceEquals(refreshedOrder, updatedOrder))
                {
                    ValidateReinitializedOrder(orderInfo, updatedOrder, originalLines);
                    linesByKey = updatedOrder.orderLines.ToDictionary(line => line.Key);
                }
                refreshedOrder = updatedOrder;
            }

            if (settings.FireOnOrderUpdatedEvent)
            {
                var updatingArgs = new OrderUpdatingEventArgs { OrderInfo = refreshedOrder };
                OrderEvents.OnOrderUpdating(this, updatingArgs);
                await OrderEvents.OnOrderUpdatingAsync(this, updatingArgs, ct).ConfigureAwait(false);
                refreshedOrder = updatingArgs.OrderInfo as OrderInfo
                    ?? throw new InvalidOperationException("Pricing refresh requires an Ekom order snapshot.");
            }

            ct.ThrowIfCancellationRequested();
            ValidateReinitializedOrder(orderInfo, refreshedOrder, originalLines);
            var persistedOrder = await UpdateOrderAndOrderInfoAsync(refreshedOrder, fireOnOrderUpdatedEvents: false, ct: ct,
                    cacheTarget: orderInfo, previousOrderInfo: previousOrderInfo)
                .ConfigureAwait(false);

            if (settings.FireOnOrderUpdatedEvent)
            {
                await OrderPersistenceNotifications.RunAsync(persistedOrder.UniqueId, _logger,
                    () =>
                    {
                        OrderEvents.OnOrderUpdated(this, new OrderUpdatedEventArgs { OrderInfo = persistedOrder });
                        return Task.CompletedTask;
                    },
                    () => OrderEvents.OnOrderUpdatedAsync(this, new OrderUpdatedEventArgs { OrderInfo = persistedOrder }, ct))
                    .ConfigureAwait(false);
            }
            return persistedOrder;

        }
        finally
        {
            if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
            {
                semaphore.Release();
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="OrderLineNegativeException"></exception>
    private async Task<OrderInfo> AddOrderLineToOrderInfoAsync(
        OrderInfo orderInfo,
        IProduct product,
        decimal quantity,
        OrderAction action,
        IVariant? variant,
        OrderSettings settings,
        CancellationToken ct = default
    )
    {
        SemaphoreSlim semaphore = GetOrderLock(orderInfo);
        if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
        }
        var ownsSemaphore = !settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId;
        try
        {
            await using var operation = await BeginCartEditAsync(orderInfo, "line-add", ct).ConfigureAwait(false);
            using var capability = operation?.Enter();
            ApplyConsentAndTracking(orderInfo, settings.Consent, settings.Tracking, replaceExisting: settings.Tracking?.HasData() == true || settings.Consent != null);
            var addingOrderlineEventArgs = new AddingOrderlineEventArgs()
            {
                Product = product,
                Variant = variant,
                Quantity = quantity,
                Settings = settings,
                Action = action,
                OrderInfo = orderInfo
            };

            if (settings.FireEvents)
            {
                OrderEvents.OnAddingOrderline(this, addingOrderlineEventArgs);
                await OrderEvents.OnAddingOrderlineAsync(this, addingOrderlineEventArgs, ct);
            }

            if (settings.CustomData.Any())
            {
                orderInfo = (OrderInfo)(await UpdateCustomerInformationInProvidersAsync(settings.CustomData, orderInfo, ct));
            }

            var filteredOrderlineData = settings.CustomData.Where(kvp =>
                kvp.Key.StartsWith("orderline", StringComparison.OrdinalIgnoreCase)).ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value,
                    StringComparer.OrdinalIgnoreCase
                );

            quantity = addingOrderlineEventArgs.Quantity;
            product = addingOrderlineEventArgs.Product;
            variant = addingOrderlineEventArgs.Variant;
            settings = addingOrderlineEventArgs.Settings;
            action = addingOrderlineEventArgs.Action;

            OrderLineVariantValidator.Validate(product, variant);
            if (variant != null && variant.ProductKey != product.Key)
                throw new EkomException("Mismatch between product and variant. Ensure chosen variant is a child of given Product");

            if (quantity == 0)
            {
                // Use remove orderline instead
                throw new ArgumentException("Quantity can not be 0", nameof(quantity));
            }
            if (action == OrderAction.Set && quantity <= 0)
            {
                throw new ArgumentException("Quantity can not be set to 0 or less", nameof(quantity));
            }

            Guid lineId = Guid.NewGuid();

            _logger.LogDebug(
                "Order: {OrderNumber} Product Key: {ProductKey} Variant: {VariantKey} Action: {Action}",
                orderInfo.OrderNumber,
                product.Key,
                variant?.Key,
                action);

            OrderLine? orderLine;
            decimal existingStock;
            var orderLineLink = settings.OrderDynamicRequest?.OrderLineLink ?? Guid.Empty;
            // A parent has an empty Link too; identify parents through their children.
            var parentLineKeys = orderInfo.OrderLines
                .Select(x => x.Settings.Link)
                .Where(link => link != Guid.Empty)
                .ToHashSet();

            if (variant != null)
            {
                existingStock = variant.Stock;

                orderLine = orderInfo.OrderLines
                    .OfType<OrderLine>()
                    .FirstOrDefault(x =>
                        x.Settings.Link == orderLineLink && !parentLineKeys.Contains(x.Key) &&
                        x.Product.Key == product.Key &&
                        x.Product.VariantGroups.Any(g => g.Variants.Any(v => v.Key == variant.Key)));
            }
            else
            {
                existingStock = product.Stock;

                orderLine = orderInfo.OrderLines
                    .OfType<OrderLine>()
                    .FirstOrDefault(x => x.Product.Key == product.Key && x.Settings.Link == orderLineLink && !parentLineKeys.Contains(x.Key));
            }

            var isNewOrderLine = false;

            if (orderLine != null && action != OrderAction.New)
            {
                _logger.LogDebug("AddOrderLineToOrderInfo: existingOrderLine Found");

                // Update orderline quantity with value
                if (action == OrderAction.Set)
                {
                    VerifyStock(quantity, existingStock, product, variant, orderInfo, orderLine);
                    orderLine.Quantity = quantity;
                }
                else
                {
                    if (orderLine.Quantity + quantity < 0)
                    {
                        throw new OrderLineNegativeException("OrderLines cannot be updated to negative quantity");
                    }

                    VerifyStock(quantity + orderLine.Quantity, existingStock, product, variant, orderInfo, orderLine);

                    orderLine.Quantity += quantity;

                    // If the update action ends up setting quantity to zero we remove the order line
                    if (orderLine.Quantity == 0)
                    {
                        RemoveOrderLine(orderInfo, orderLine);
                    }
                }

                foreach (var kvp in filteredOrderlineData)
                {
                    orderLine.OrderLineInfo.Properties[kvp.Key] = kvp.Value;
                }

                // Re-snapshot the product when the caller supplies its own prices.
                // Previously an OrderDynamicRequest was honoured only when the line was
                // first created and silently dropped on every subsequent update, so a
                // line kept the prices it was born with for the lifetime of the cart.
                // Gated on the caller having supplied a request, so callers that pass
                // none - which is every caller that could observe the old behaviour -
                // are unaffected. OrderLineSettings is deliberately left alone: Link
                // identifies existing child lines and must not change under them.
                if (settings.OrderDynamicRequest != null && orderInfo.orderLines.Contains(orderLine))
                {
                    orderLine.Product = new OrderedProduct(
                        product,
                        variant,
                        orderInfo.StoreInfo,
                        settings.OrderDynamicRequest);

                    orderLine.Discount = orderLine.Product.DisableDiscounts
                        ? null
                        : orderLine.Variant?.Price.Discount ?? orderLine.Product.Price.Discount;
                    if (orderLine.Product.DisableDiscounts)
                    {
                        orderLine.Coupon = null;
                    }
                }
            }
            else
            {
                if (quantity < 0)
                {
                    throw new OrderLineNegativeException("OrderLines cannot be created with negative quantity");
                }

                // Update orderline when adding product to orderline

                _logger.LogDebug("AddOrderLineToOrderInfo: existingOrderLine Not Found");

                orderLine = new OrderLine(
                    product,
                    quantity,
                    lineId,
                    orderInfo,
                    filteredOrderlineData,
                    variant,
                    settings.OrderDynamicRequest
                );

                // The stock policy decides per line, so the line is checked before it joins the order.
                VerifyStock(quantity, existingStock, product, variant, orderInfo, orderLine);

                orderInfo.orderLines.Add(orderLine);
                isNewOrderLine = true;
            }

            var productDiscount = await product.ProductDiscountAsync(ct: ct);

            // Product discounts do not contain constraints that change with quantity updates or order modifications
            // It's therefore enough to only check on OrderLine creation
            if (productDiscount != null
            // Make sure that the current OrderInfo discount, if there is one, is inclusive
            // Meaning you can apply this discount while having a separate discount 
            // affecting other OrderLines
            && (orderInfo.Discount == null || orderInfo.Discount.Stackable))
            {
                _logger.LogDebug(
                    "Discount {ProductDiscountKey} found on product, applying to OrderLine",
                    productDiscount.Key);

                await ApplyDiscountToOrderLineAsync(
                    orderLine,
                    productDiscount,
                    orderInfo,
                    new DiscountOrderSettings
                    {
                        UpdateOrder = false,
                    },
                    ct: ct
                ).ConfigureAwait(false);
            }

            var addedEventArgs = new AddedOrderlineEventArgs()
            {
                OrderInfo = orderInfo,
                OrderLine = orderLine,
                Settings = settings
            };

            if (settings.FireEvents)
            {
                OrderEvents.OnAddedOrderline(this, addedEventArgs);
                await OrderEvents.OnAddedOrderlineAsync(this, addedEventArgs, ct);

                var updatedEventArgs = new UpdatedOrderlineEventArgs()
                {
                    OrderInfo = addedEventArgs.OrderInfo
                };

                OrderEvents.OnUpdatedOrderline(this, updatedEventArgs);
                await OrderEvents.OnUpdatedOrderlineAsync(this, updatedEventArgs, ct);

                addedEventArgs.OrderInfo = updatedEventArgs.OrderInfo;
            }

            var updatedOrderInfo = await UpdateOrderAndOrderInfoAsync(addedEventArgs.OrderInfo, settings.FireOnOrderUpdatedEvent, ct: ct)
                .ConfigureAwait(false);

            if (isNewOrderLine)
            {
                await _orderActivityLogService.AddOrderLogAsync(
                        updatedOrderInfo.UniqueId,
                        $"Order line added. Product: {orderLine.Product.Title} - {orderLine.Product.SKU} {(orderLine.Variant != null ? " Variant: " + orderLine.Variant.SKU : "")}",
                        ct: ct)
                    .ConfigureAwait(false);
            }

            return updatedOrderInfo;
        }
        finally
        {
            if (ownsSemaphore)
            {
                semaphore.Release();
            }
        }
    }

    private Task<CheckoutPaymentOperationScope?> BeginCartEditAsync(OrderInfo orderInfo, string reason, CancellationToken ct)
    {
        var paymentAttempts = _paymentAttempts;
        var ambient = CheckoutPaymentOperationScope.Current;
        if (ambient?.OrderId == orderInfo.UniqueId && ambient.IsInformationOnly
            && !(ambient.AllowsCustomerProviderUpdates && reason is "shipping" or "payment-provider"))
        {
            throw new CheckoutConflictException(CheckoutConflictReason.Busy,
                "An information update cannot authorize a cart edit.");
        }
        if (paymentAttempts == null || orderInfo.PaidDate != null || IsFinalCartStatus(orderInfo.OrderStatus)
            || CheckoutPaymentOperationScope.Current?.OrderId == orderInfo.UniqueId)
        {
            return Task.FromResult<CheckoutPaymentOperationScope?>(null);
        }

        return BeginAsync();

        async Task<CheckoutPaymentOperationScope?> BeginAsync()
        {
            var operation = await paymentAttempts.BeginEditAsync(orderInfo, "cart-edit: " + reason, ct).ConfigureAwait(false);
            try
            {
                // Other nodes may have edited an already released cart since this instance was cached.
                // Refresh while holding ownership, never after the caller has begun its mutation.
                // Beginning the edit has already read the row under ownership and applied it to orderInfo.
                var applied = operation.PersistedOrder;
                var persisted = applied
                    ?? await _orderRepository.GetOrderAsync(orderInfo.UniqueId, ct).ConfigureAwait(false)
                    ?? throw new OrderInfoNotFoundException();
                if (persisted.PaidDate != null || IsFinalCartStatus(persisted.OrderStatus))
                    throw new InvalidOperationException("The order became final before the cart edit began.");
                if (applied == null && !string.IsNullOrWhiteSpace(persisted.OrderInfo))
                {
                    orderInfo.ApplyPersistedSnapshot(new OrderInfo(persisted), persisted);
                }
                return operation;
            }
            catch
            {
                await operation.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }
    }

    // Pending is a legacy receipt status, but it can still represent an unpaid submitted attempt.
    private static bool IsFinalCartStatus(OrderStatus status)
        => status != OrderStatus.Pending && Order.IsOrderFinal(status);

    private async Task<CheckoutPaymentOperationScope?> BeginReservationUpdateAsync(OrderInfo orderInfo, CancellationToken ct)
    {
        var ambient = CheckoutPaymentOperationScope.Current;
        if (ambient?.OrderId == orderInfo.UniqueId && ambient.IsInformationOnly)
        {
            throw new CheckoutConflictException(CheckoutConflictReason.Busy,
                "An information update cannot authorize reservation changes.");
        }
        if (_paymentAttempts == null || CheckoutPaymentOperationScope.Current?.OrderId == orderInfo.UniqueId)
        {
            return null;
        }

        // Attaching or clearing reservation metadata is not a cart edit: never release incoming holds.
        return await _paymentAttempts.BeginReservationUpdateAsync(orderInfo, ct).ConfigureAwait(false);
    }

    private async Task<CheckoutPaymentOperationScope?> BeginOrderInformationUpdateAsync(OrderInfo orderInfo, CancellationToken ct)
    {
        return _paymentAttempts == null ? null
            : await _paymentAttempts.BeginOrderInformationUpdateAsync(orderInfo, ct).ConfigureAwait(false);
    }

    private async Task<OrderInfo> UpdateOrderAndOrderInfoAsync(
        OrderInfo orderInfo,
        bool fireOnOrderUpdatedEvents = true,
        CancellationToken ct = default,
        bool reservationPersistence = false,
        bool verifyProviders = true,
        OrderInfo? cacheTarget = null,
        OrderInfo? previousOrderInfo = null)
    {
        try
        {
            if (_paymentAttempts != null && orderInfo.PaidDate == null && !IsFinalCartStatus(orderInfo.OrderStatus)
                && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
            {
                throw new InvalidOperationException("Cart persistence requires a checkout payment operation lease.");
            }
            _logger.LogDebug("Update Order with new OrderInfo");

            VerifyDiscounts(orderInfo);
            AddGlobalDiscounts(orderInfo);

            OrderData orderData = CheckoutPaymentOperationScope.TakePersistedOrder(orderInfo.UniqueId)
                ?? await _orderRepository.GetOrderAsync(orderInfo.UniqueId, ct).ConfigureAwait(false);

            string? removedShippingProviderMessage = null;
            if (verifyProviders && orderData.OrderStatus == OrderStatus.Incomplete)
            {
                var previousShippingProvider = orderInfo.ShippingProvider;
                VerifyProviders(orderInfo);
                if (previousShippingProvider != null && orderInfo.ShippingProvider == null)
                {
                    removedShippingProviderMessage = $"Shipping provider removed (invalid or unavailable). Provider: {previousShippingProvider.Title} ({previousShippingProvider.Key})";
                }
            }

            orderInfo.Culture = ResolveOrderCulture(orderInfo);

            if (!string.IsNullOrWhiteSpace(_ekmRequest?.IPAddress))
            {
                orderInfo.CustomerInformation.CustomerIpAddress = _ekmRequest.IPAddress;
            }

            if (orderInfo.Consent == null || orderInfo.Tracking?.HasData() != true)
            {
                ApplyConsentAndTracking(orderInfo, null, null, replaceExisting: false);
            }

            if (orderData.OrderStatus == OrderStatus.Incomplete
                && _ekmRequest?.User != null
                && !string.IsNullOrEmpty(_ekmRequest.User.Username))
            {
                orderInfo.CustomerInformation.Customer.UserId = _ekmRequest.User.UserId;
                orderInfo.CustomerInformation.Customer.UserName = _ekmRequest.User.Username;
                orderData.CustomerUsername = _ekmRequest.User.Username;
                orderData.CustomerId = _ekmRequest.User.UserId;
            }

            string serializedOrderInfo;
            using (OrderPricingCalculationScope.Enter(orderInfo))
            {
                serializedOrderInfo = JsonConvert.SerializeObject(orderInfo, EkomJsonDotNet.Settings);
            }

            orderData.CustomerEmail = orderInfo.CustomerInformation.Customer.Email;
            orderData.CustomerName = orderInfo.CustomerInformation.Customer.Name;

            orderData.ShippingCountry = orderInfo.CustomerInformation.Shipping != null
                && !string.IsNullOrEmpty(orderInfo.CustomerInformation.Shipping.Country)
                ? orderInfo.CustomerInformation.Shipping.Country : orderInfo.CustomerInformation.Customer.Country;

            if (fireOnOrderUpdatedEvents)
            {
                OrderEvents.OnOrderUpdating(this, new OrderUpdatingEventArgs
                {
                    OrderInfo = orderInfo,
                });

                await OrderEvents.OnOrderUpdatingAsync(this, new OrderUpdatingEventArgs
                {
                    OrderInfo = orderInfo,
                }, ct);
            }

            orderData.OrderInfo = serializedOrderInfo;
            orderData.UpdateDate = DateTime.Now;
            orderData.TotalAmount = orderInfo.ChargedAmount.Value;

            //Backwards compatability for old currency storeinfo 
            try
            {
                var culture = new CultureInfo(orderInfo.StoreInfo.Currency.CurrencyValue);

                if (culture.TwoLetterISOLanguageName == "is")
                {
                    culture = Configuration.IsCultureInfo;
                }

                orderData.Currency = orderInfo.StoreInfo.Currency.ISOCurrencySymbol;
            }
            catch (ArgumentException)
            {
                orderData.Currency = orderInfo.StoreInfo.Currency.ISOCurrencySymbol;
            }

            foreach (var line in orderInfo.orderLines)
            {
                line.InvalidateAmount();
            }

            await _orderRepository.UpdateOrderAsync(orderData, reservationPersistence, ct)
                .ConfigureAwait(false);

            if (cacheTarget != null)
            {
                // Publish to the existing instance before notifications or releasing the order lock.
                // Queued ordinary mutations may still hold this reference from before the refresh.
                cacheTarget.ApplyPersistedSnapshot(orderInfo, orderData);
                if (previousOrderInfo != null && !ReferenceEquals(previousOrderInfo, cacheTarget))
                {
                    previousOrderInfo.ApplyPersistedSnapshot(orderInfo, orderData);
                }
                orderInfo = cacheTarget;
            }
            else
            {
                // The save bumps the status revision. Carry the persisted status so the cached and
                // returned order does not make the next manager status change look stale.
                orderInfo.ApplyPersistedStatus(orderData);
            }

            if (removedShippingProviderMessage != null)
            {
                await OrderPersistenceNotifications.RunAsync(orderInfo.UniqueId, _logger,
                    () => _orderActivityLogService.AddOrderLogAsync(orderInfo.UniqueId, removedShippingProviderMessage,
                        logType: OrderActivityLogType.Info, ct: ct)).ConfigureAwait(false);
            }

            if (reservationPersistence)
            {
                await OrderPersistenceNotifications.RunAsync(orderInfo.UniqueId, _logger,
                    () => { UpdateOrderInfoInCache(orderInfo); return Task.CompletedTask; },
                    () =>
                    {
                        if (fireOnOrderUpdatedEvents)
                            OrderEvents.OnOrderUpdated(this, new OrderUpdatedEventArgs { OrderInfo = orderInfo });
                        return Task.CompletedTask;
                    },
                    () => fireOnOrderUpdatedEvents
                        ? OrderEvents.OnOrderUpdatedAsync(this, new OrderUpdatedEventArgs { OrderInfo = orderInfo }, ct)
                        : Task.CompletedTask).ConfigureAwait(false);
                return orderInfo;
            }

            UpdateOrderInfoInCache(orderInfo);

            if (fireOnOrderUpdatedEvents)
            {
                OrderEvents.OnOrderUpdated(this, new OrderUpdatedEventArgs
                {
                    OrderInfo = orderInfo
                });

                await OrderEvents.OnOrderUpdatedAsync(this, new OrderUpdatedEventArgs
                {
                    OrderInfo = orderInfo
                }, ct);
            }

            return orderInfo;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UpdateOrderAndOrderInfoAsync Failed. {OrderId} Message: {Message}", orderInfo.UniqueId, ex.Message);
            throw;
        }

    }

    private string ResolveOrderCulture(OrderInfo orderInfo)
    {
        var store = _storeSvc.GetStoreByAlias(orderInfo.StoreInfo.Alias);
        var storeCultures = store?.Cultures ?? [];

        if (IsStoreCulture(orderInfo.Culture, storeCultures))
        {
            return orderInfo.Culture;
        }

        return store?.Culture.Name ?? orderInfo.StoreInfo.Culture;
    }

    private static bool IsStoreCulture(string? culture, IEnumerable<CultureInfoDto> storeCultures)
    {
        return !string.IsNullOrWhiteSpace(culture)
            && storeCultures.Any(x => string.Equals(x.Name, culture, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Is this necessary?
    /// Likely not, but is cheap.
    /// 
    /// See above for notes on GetOrder and caching
    /// </summary>
    /// <param name="orderInfo"></param>
    private void UpdateOrderInfoInCache(OrderInfo orderInfo)
    {
        IStore? store = API.Store.Instance.GetStore(orderInfo.StoreInfo.Alias);

        string key = CreateKey(store);

        _memoryCache.Set<OrderInfo>(
            orderInfo.UniqueId.ToString(),
            orderInfo,
            Configuration.orderInfoCacheTime);
    }

    public Task AddHangfireJobsToOrderAsync(string storeAlias, IEnumerable<string> hangfireJobs, OrderInfo orderInfo, CancellationToken ct = default)
        => AddReservationsToOrderAsync(storeAlias, hangfireJobs, orderInfo, ct);

    public async Task AddReservationsToOrderAsync(string storeAlias, IEnumerable<string> reservationIds, OrderInfo orderInfo, CancellationToken ct = default)
    {
        if (orderInfo == null)
        {
            throw new OrderInfoNotFoundException();
        }

        var reservations = Configuration.Resolver.GetRequiredService<CheckoutReservationService>();
        if (!string.Equals(storeAlias, orderInfo.StoreInfo.Alias, StringComparison.Ordinal))
            throw new StockException("Reservation store does not match the order.");
        var scope = CheckoutPreparationScope.Current;
        if (scope != null && scope.Order.UniqueId != orderInfo.UniqueId)
            throw new StockException("Cannot attach another order during checkout preparation.");
        SemaphoreSlim semaphore = GetOrderLock(orderInfo);
        var ownsSemaphore = CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId;
        if (ownsSemaphore) await semaphore.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await using var operation = await BeginReservationUpdateAsync(orderInfo, ct).ConfigureAwait(false);
            using var capability = operation?.Enter();
            var ownership = scope?.Ownership ?? await reservations.AcquirePreparationAsync(orderInfo.UniqueId, ct).ConfigureAwait(false);
            var unlock = true;
            try
            {
                var requested = reservationIds.Concat(System.Text.Json.JsonSerializer.Deserialize<string[]>(ownership.ProtectedIds)!)
                    .Distinct(StringComparer.Ordinal).ToArray();
                await reservations.AssociateAsync(orderInfo, requested, ownership, ct).ConfigureAwait(false);
                var added = requested.Except(orderInfo.ReservationIds, StringComparer.Ordinal).ToArray();
                orderInfo._hangfireJobs.AddRange(added);
                try
                {
                    unlock = false;
                    await UpdateOrderAndOrderInfoAsync(orderInfo, ct: ct, reservationPersistence: true).ConfigureAwait(false);
                    if (scope != null && scope.CompensationSaves.Count == 0)
                    {
                        scope.CompensationSaves.Add(async () =>
                        {
                            orderInfo._hangfireJobs.RemoveAll(scope.Created.Contains);
                            await UpdateOrderAndOrderInfoAsync(orderInfo, ct: CancellationToken.None, reservationPersistence: true).ConfigureAwait(false);
                        });
                    }
                    else if (scope == null)
                    {
                        await reservations.ProtectPreparationAsync(ownership, orderInfo.ReservationIds, CancellationToken.None).ConfigureAwait(false);
                        unlock = true;
                    }
                }
                catch
                {
                    if (scope != null) scope.UncertainSave = true;
                    orderInfo._hangfireJobs.RemoveAll(added.Contains);
                    throw;
                }
            }
            finally
            {
                if (scope == null && unlock)
                    await reservations.ReleasePreparationAsync(ownership, CancellationToken.None).ConfigureAwait(false);
            }
        }
        finally
        {
            if (ownsSemaphore) semaphore.Release();
        }
    }

    public Task RemoveHangfireJobsToOrderAsync(string storeAlias, CancellationToken ct)
        => RemoveReservationsFromOrderAsync(storeAlias, ct);

    public async Task RemoveReservationsFromOrderAsync(string storeAlias, CancellationToken ct)
    {
        var orderInfo = await GetOrderAsync(storeAlias, ct).ConfigureAwait(false);

        if (orderInfo == null)
        {
            throw new OrderInfoNotFoundException();
        }

        SemaphoreSlim semaphore = GetOrderLock(orderInfo);
        var ownsSemaphore = CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId;
        if (ownsSemaphore) await semaphore.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await using var operation = await BeginReservationUpdateAsync(orderInfo, ct).ConfigureAwait(false);
            using var capability = operation?.Enter();
            orderInfo._hangfireJobs.Clear();

            await UpdateOrderAndOrderInfoAsync(orderInfo, ct: ct)
                .ConfigureAwait(false);
        }
        finally
        {
            if (ownsSemaphore) semaphore.Release();
        }
    }

    private async Task<OrderInfo> CreateEmptyOrderAsync(string storeAlias, CancellationToken ct = default)
    {
        _logger.LogDebug("CreateEmptyOrderAsync..");

        IStore? store = _storeSvc.GetStoreByAlias(storeAlias);

        Guid orderUniqueId;

        if (store.UserBasket && _httpCtx.User.Identity.IsAuthenticated)
        {
            orderUniqueId = Guid.NewGuid();

            _memberService.Save(new Dictionary<string, object>() {
                    { "orderId", orderUniqueId.ToString() }
            }, _httpCtx.User.Identity.Name);
        }
        else
        {
            orderUniqueId = CreateOrderIdCookie(CreateKey(store));
        }

        OrderData orderdata = await SaveEmptyOrderDataAsync(orderUniqueId, store, ct)
            .ConfigureAwait(false);

        return new OrderInfo(orderdata, store);
    }
    private async Task<OrderData> SaveEmptyOrderDataAsync(Guid uniqueId, IStore store, CancellationToken ct)
    {
        _logger.LogDebug("SaveEmptyOrderDataAsync Store: {Store}", store.Alias);

        var orderData = new OrderData
        {
            UniqueId = uniqueId,
            CreateDate = _date,
            StoreAlias = store.Alias,
            OrderStatus = OrderStatus.Incomplete,
            Currency = store.Currency.ISOCurrencySymbol,
            UpdateDate = DateTime.Now
        };

        if (_ekmRequest?.User != null && !string.IsNullOrEmpty(_ekmRequest.User.Username))
        {
            orderData.CustomerEmail = _ekmRequest.User.Email;
            orderData.CustomerUsername = _ekmRequest.User.Username;
            orderData.CustomerId = _ekmRequest.User.UserId;
            orderData.CustomerName = _ekmRequest.User.Name?.Trim();
        }

        await _orderRepository.InsertOrderAsync(orderData, ct)
            .ConfigureAwait(false);

        orderData.OrderNumber = GenerateOrderNumberTemplate(orderData.ReferenceId, store);

        await _orderRepository.UpdateOrderAsync(orderData, ct)
            .ConfigureAwait(false);

        return orderData;
    }

    public async Task<OrderInfo> UpdateCustomerInformationAsync(
        Dictionary<string, string> form,
        OrderSettings? settings = null,
        CancellationToken ct = default)
    {

        ct.ThrowIfCancellationRequested();

        _logger.LogDebug("UpdateCustomerInformation...");

        if (settings == null)
        {
            settings = new OrderSettings();
        }

        if (!form.TryGetValue("storeAlias", out string? storeAlias))
            throw new ArgumentException("storeAlias parameter missing from form", nameof(form));

        OrderInfo? orderInfo;

        if (settings.OrderInfo == null)
        {
            orderInfo = await GetOrderAsync(storeAlias, ct).ConfigureAwait(false);
        }
        else
        {
            orderInfo = settings.OrderInfo as OrderInfo;
        }

        if (orderInfo == null)
        {
            throw new ArgumentException("Orderinfo is missing", nameof(orderInfo));
        }

        var semaphore = GetOrderLock(orderInfo);
        var ownsSemaphore = !settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId;
        if (ownsSemaphore)
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
        }
        try
        {
            await using var operation = await BeginOrderInformationUpdateAsync(orderInfo, ct).ConfigureAwait(false);
            using var capability = operation?.Enter();
            return await UpdateCustomerInformationCoreAsync(form, settings, storeAlias, orderInfo, ct).ConfigureAwait(false);
        }
        finally
        {
            if (ownsSemaphore) semaphore.Release();
        }
    }

    internal static void ValidateCustomerInformation(Dictionary<string, string> form, Customer customer)
    {
        OrderFieldLimits.EnsureGroupWithinCap(
            customer.Properties,
            form.Keys.Where(key => key.StartsWith("customer", StringComparison.InvariantCulture)),
            "customer");

        // Validate the effective values before mutating the cached order or invoking providers.
        var candidate = new Customer
        {
            Properties = new Dictionary<string, string>(customer.Properties, customer.Properties.Comparer),
        };
        foreach (var field in form)
        {
            if (!field.Key.StartsWith("customer", StringComparison.InvariantCulture)) continue;
            if (field.Key == "customerEmail" && !string.IsNullOrEmpty(field.Value) && !field.Value.IsValidEmail())
                throw new InvalidCustomerEmailException();
            candidate.Properties[field.Key] = field.Value;
        }

        if (candidate.Name.Length > OrderData.CustomerFieldMaxLength)
            throw new CustomerInformationValidationException($"Customer name must not exceed {OrderData.CustomerFieldMaxLength} characters.");
        if (candidate.Email.Length > OrderData.CustomerFieldMaxLength)
            throw new CustomerInformationValidationException($"Customer email must not exceed {OrderData.CustomerFieldMaxLength} characters.");
    }

    private async Task<OrderInfo> UpdateCustomerInformationCoreAsync(
        Dictionary<string, string> form,
        OrderSettings settings,
        string storeAlias,
        OrderInfo orderInfo,
        CancellationToken ct)
    {
        ValidateCustomerInformation(form, orderInfo.CustomerInformation.Customer);
        OrderFieldLimits.EnsureGroupWithinCap(
            orderInfo.CustomerInformation.Shipping.Properties,
            form.Keys.Where(key => key.StartsWith("shipping", StringComparison.InvariantCulture)),
            "shipping");
        OrderFieldLimits.EnsureGroupWithinCap(orderInfo.CustomData, OrderCustomData.ReadFields(form).Keys, "custom data");

        OrderCustomData.Merge(orderInfo.CustomData, OrderCustomData.ReadFields(form));

        // Metadata-only edits should not invalidate an already selected provider.
        var verifyProviders = HasProviderRelevantCustomerChanges(form, orderInfo);
        var previousCustomerCountry = orderInfo.CustomerInformation.Customer.Country;
        var previousShippingCountry = orderInfo.CustomerInformation.Shipping.Country;
        var previousShippingProviderKey = orderInfo.ShippingProvider?.Key;
        var previousPaymentProviderKey = orderInfo.PaymentProvider?.Key;
        var previousCustomerEmail = orderInfo.CustomerInformation.Customer.Email;

        if (settings.Tracking?.HasData() == true || settings.Consent != null)
        {
            _orderTrackingService.ValidateManualReplacement(orderInfo);
            ApplyConsentAndTracking(orderInfo, settings.Consent, settings.Tracking, replaceExisting: true);
        }

        string? shippingProviderKey = null;
        string? shippingProviderValue = null;
        string? paymentProviderKey = null;
        string? paymentProviderValue = null;
        Dictionary<string, string>? customShippingData = null;
        Dictionary<string, string>? customPaymentData = null;

        foreach (var kvp in form)
        {
            string key = kvp.Key;
            string value = kvp.Value;

            if (shippingProviderKey == null && string.Equals(key, "ShippingProvider", StringComparison.OrdinalIgnoreCase))
            {
                shippingProviderKey = key;
                shippingProviderValue = value;
                continue;
            }

            if (paymentProviderKey == null && string.Equals(key, "PaymentProvider", StringComparison.OrdinalIgnoreCase))
            {
                paymentProviderKey = key;
                paymentProviderValue = value;
                continue;
            }

            // Provider custom data is HTML-encoded once, by the ordered provider that stores it.
            if (key.StartsWith("customshipping", StringComparison.OrdinalIgnoreCase))
            {
                customShippingData ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                customShippingData[key] = value;
                continue;
            }

            if (key.StartsWith("custompayment", StringComparison.OrdinalIgnoreCase))
            {
                customPaymentData ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                customPaymentData[key] = value;
                continue;
            }

            if (key.StartsWith("customer", StringComparison.InvariantCulture))
            {
                orderInfo.CustomerInformation.Customer.Properties[key] = value;
                continue;
            }

            if (key.StartsWith("shipping", StringComparison.InvariantCulture))
            {
                orderInfo.CustomerInformation.Shipping.Properties[key] = value;
            }
        }

        if (settings.FireEvents)
        {
            var customerInformationUpdatingArgs = new CustomerInformationUpdatingEventArgs
            {
                OrderInfo = orderInfo,
                Form = form
            };

            await OrderEvents.OnCustomerInformationUpdatingAsync(this, customerInformationUpdatingArgs, ct)
                .ConfigureAwait(false);
        }

        var operation = CheckoutPaymentOperationScope.Current;
        var previouslyAllowedProviderUpdates = operation?.AllowsCustomerProviderUpdates ?? false;
        if (operation != null) operation.AllowsCustomerProviderUpdates = true;
        var previousSettingsOrder = settings.OrderInfo;
        var previousEventHandler = settings.IsEventHandler;
        settings.OrderInfo = orderInfo;
        // The customer update already holds this order's lock; nested provider updates must not reacquire it.
        settings.IsEventHandler = true;
        try
        {
            if (shippingProviderKey != null && shippingProviderValue != null)
            {
                if (Guid.TryParse(shippingProviderValue, out Guid _providerKey) && (orderInfo.ShippingProvider?.Key ?? Guid.Empty) != _providerKey)
                {
                    orderInfo = await UpdateShippingInformationAsync(_providerKey, storeAlias, customShippingData, settings, ct).ConfigureAwait(false);
                }
            }

            if (paymentProviderKey != null && paymentProviderValue != null)
            {
                if (Guid.TryParse(paymentProviderValue, out Guid _providerKey) && (orderInfo.PaymentProvider?.Key ?? Guid.Empty) != _providerKey)
                {
                    settings.OrderInfo = orderInfo;
                    orderInfo = await UpdatePaymentInformationAsync(_providerKey, storeAlias, customPaymentData ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), settings, ct).ConfigureAwait(false);
                }
            }
        }
        finally
        {
            settings.OrderInfo = previousSettingsOrder;
            settings.IsEventHandler = previousEventHandler;
            if (operation != null) operation.AllowsCustomerProviderUpdates = previouslyAllowedProviderUpdates;
        }

        verifyProviders |= !string.Equals(previousCustomerCountry, orderInfo.CustomerInformation.Customer.Country, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(previousShippingCountry, orderInfo.CustomerInformation.Shipping.Country, StringComparison.OrdinalIgnoreCase)
            || previousShippingProviderKey != orderInfo.ShippingProvider?.Key
            || previousPaymentProviderKey != orderInfo.PaymentProvider?.Key;

        orderInfo = await UpdateOrderAndOrderInfoAsync(orderInfo, settings.FireOnOrderUpdatedEvent, ct: ct, verifyProviders: verifyProviders)
            .ConfigureAwait(false);

        var newCustomerEmail = orderInfo.CustomerInformation.Customer.Email;
        if (settings.FireOnOrderUpdatedEvent
            && string.IsNullOrWhiteSpace(previousCustomerEmail)
            && !string.IsNullOrWhiteSpace(newCustomerEmail))
        {
            await OrderEvents.OnCustomerEmailAddedAsync(this, new CustomerEmailAddedEventArgs
            {
                OrderInfo = orderInfo,
                PreviousCustomerEmail = previousCustomerEmail,
                NewCustomerEmail = newCustomerEmail
            }, ct);
        }

        if (settings.FireEvents)
        {
            var customerInformationUpdatedArgs = new CustomerInformationUpdatedEventArgs
            {
                OrderInfo = orderInfo,
                Form = form
            };

            await OrderEvents.OnCustomerInformationUpdatedAsync(this, customerInformationUpdatedArgs, ct)
                .ConfigureAwait(false);
        }

        return orderInfo;

    }

    internal static bool HasProviderRelevantCustomerChanges(IReadOnlyDictionary<string, string> form, IOrderInfo orderInfo)
    {
        foreach (var (key, value) in form)
        {
            if (key.Equals("customerCountry", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, orderInfo.CustomerInformation.Customer.Country, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (key.Equals("shippingCountry", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, orderInfo.CustomerInformation.Shipping.Country, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (key.Equals("ShippingProvider", StringComparison.OrdinalIgnoreCase)
                && Guid.TryParse(value, out var shippingProviderKey)
                && shippingProviderKey != (orderInfo.ShippingProvider?.Key ?? Guid.Empty))
            {
                return true;
            }

            if (key.Equals("PaymentProvider", StringComparison.OrdinalIgnoreCase)
                && Guid.TryParse(value, out var paymentProviderKey)
                && paymentProviderKey != (orderInfo.PaymentProvider?.Key ?? Guid.Empty))
            {
                return true;
            }
        }

        return false;
    }

    public async Task<OrderInfo> UpdateTrackingAsync(
        string storeAlias,
        OrderTracking tracking,
        OrderSettings? settings = null,
        CancellationToken ct = default)
    {
        if (tracking == null)
        {
            throw new ArgumentNullException(nameof(tracking));
        }

        settings ??= new OrderSettings();

        OrderInfo? orderInfo;
        if (settings.OrderInfo == null)
        {
            orderInfo = await GetOrderAsync(storeAlias, ct).ConfigureAwait(false);
        }
        else
        {
            orderInfo = settings.OrderInfo as OrderInfo;
        }

        if (orderInfo == null)
        {
            throw new OrderInfoNotFoundException();
        }

        _orderTrackingService.ValidateManualReplacement(orderInfo);
        var semaphore = GetOrderLock(orderInfo);
        var ownsSemaphore = !settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId;
        if (ownsSemaphore) await semaphore.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await using var operation = await BeginCartEditAsync(orderInfo, "tracking", ct).ConfigureAwait(false);
            using var capability = operation?.Enter();
            ApplyConsentAndTracking(orderInfo, settings.Consent, tracking, replaceExisting: true);
            return await UpdateOrderAndOrderInfoAsync(orderInfo, settings.FireOnOrderUpdatedEvent, ct: ct)
                .ConfigureAwait(false);
        }
        finally
        {
            if (ownsSemaphore) semaphore.Release();
        }
    }

    public async Task<OrderInfo> UpdateShippingInformationAsync(
        Guid shippingProviderId,
        string storeAlias,
        Dictionary<string, string>? allData,
        OrderSettings? settings = null,
        CancellationToken ct = default)
    {
        _logger.LogDebug("UpdateShippingInformation...");

        var customData = OrderCustomData.ReadFields(allData);

        IStore? store = _storeSvc.GetStoreByAlias(storeAlias);

        if (settings == null)
        {
            settings = new OrderSettings();
        }
        OrderInfo? orderInfo;
        if (settings.OrderInfo == null)
        {
            orderInfo = await GetOrderAsync(storeAlias, ct).ConfigureAwait(false);
        }
        else
        {
            orderInfo = settings.OrderInfo as OrderInfo;
        }
        if (orderInfo == null)
        {
            throw new OrderInfoNotFoundException();
        }

        SemaphoreSlim semaphore = GetOrderLock(orderInfo);
        if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
        }
        try
        {
            await using var operation = await BeginCartEditAsync(orderInfo, "shipping", ct).ConfigureAwait(false);
            using var capability = operation?.Enter();
            if (shippingProviderId == Guid.Empty)
            {
                if (!settings.ClearShippingProvider) return orderInfo;

                orderInfo.ShippingProvider = null;
                orderInfo.ShippingProviderInvalidation = null;
                OrderCustomData.Merge(orderInfo.CustomData, customData);
                return await UpdateOrderAndOrderInfoAsync(orderInfo, settings.FireOnOrderUpdatedEvent, ct: ct)
                    .ConfigureAwait(false);
            }

            Guid previousShippingProviderId = orderInfo.ShippingProvider?.Key ?? Guid.Empty;

            IShippingProvider? provider = await Providers.Instance.GetShippingProviderAsync(shippingProviderId, store, ct).ConfigureAwait(false);

            if (provider == null) return orderInfo;

            var orderedShippingProvider = new OrderedShippingProvider(provider, orderInfo.StoreInfo, allData, settings);

            if (string.IsNullOrWhiteSpace(settings.OrderDynamicRequest?.Title))
            {
                orderedShippingProvider.Title = OrderProviderTitleResolver.Resolve(provider.Properties, storeAlias, ResolveOrderCulture(orderInfo));
            }

            orderInfo.ShippingProvider = orderedShippingProvider;
            OrderCustomData.Merge(orderInfo.CustomData, customData);
            orderInfo.ShippingProviderInvalidation = null;

            await UpdateCustomerInformationInProvidersAsync(allData, orderInfo, ct);

            OrderInfo updatedOrderInfo = await UpdateOrderAndOrderInfoAsync(orderInfo, settings.FireOnOrderUpdatedEvent, ct: ct)
                .ConfigureAwait(false);

            if (previousShippingProviderId != provider.Key)
            {
                await _orderActivityLogService.AddOrderLogAsync(
                        updatedOrderInfo.UniqueId,
                        $"Shipping provider added. Provider: {orderedShippingProvider.Title}",
                        logType: OrderActivityLogType.Info,
                        ct: ct)
                    .ConfigureAwait(false);

                if (settings.FireEvents)
                {
                    await OrderEvents.OnShippingProviderAddedAsync(this, new ShippingProviderAddedEventArgs
                    {
                        OrderInfo = updatedOrderInfo
                    }, ct);
                }
            }

            return updatedOrderInfo;

        }
        finally
        {
            if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
            {
                semaphore.Release();
            }
        }
    }

    public async Task<OrderInfo> UpdatePaymentInformationAsync(
        Guid paymentProviderId,
        string storeAlias,
        Dictionary<string, string> allData,
        OrderSettings? settings = null,
        CancellationToken ct = default)
    {
        _logger.LogDebug("UpdatePaymentInformation...");

        var customData = OrderCustomData.ReadFields(allData);

        IStore? store = _storeSvc.GetStoreByAlias(storeAlias);

        if (settings == null)
        {
            settings = new OrderSettings();
        }
        OrderInfo? orderInfo;
        if (settings.OrderInfo == null)
        {
            orderInfo = await GetOrderAsync(storeAlias, ct).ConfigureAwait(false);
        }
        else
        {
            orderInfo = settings.OrderInfo as OrderInfo;
        }
        if (orderInfo == null)
        {
            throw new OrderInfoNotFoundException();
        }

        SemaphoreSlim semaphore = GetOrderLock(orderInfo);
        if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
        }
        try
        {
            await using var operation = await BeginCartEditAsync(orderInfo, "payment-provider", ct).ConfigureAwait(false);
            using var capability = operation?.Enter();
            if (paymentProviderId == Guid.Empty) return orderInfo;

            Guid previousPaymentProviderId = orderInfo.PaymentProvider?.Key ?? Guid.Empty;

            IPaymentProvider? provider = Providers.Instance.GetPaymentProvider(paymentProviderId, store);

            if (provider == null) return orderInfo;

            OrderedPaymentProvider orderedPaymentProvider = new OrderedPaymentProvider(provider, orderInfo.StoreInfo, allData);

            orderedPaymentProvider.Title = OrderProviderTitleResolver.Resolve(provider.Properties, storeAlias, ResolveOrderCulture(orderInfo));

            orderInfo.PaymentProvider = orderedPaymentProvider;
            OrderCustomData.Merge(orderInfo.CustomData, customData);

            await UpdateCustomerInformationInProvidersAsync(allData, orderInfo, ct);

            OrderInfo updatedOrderInfo = await UpdateOrderAndOrderInfoAsync(orderInfo, settings.FireOnOrderUpdatedEvent, ct: ct)
                .ConfigureAwait(false);

            if (previousPaymentProviderId != provider.Key)
            {
                await _orderActivityLogService.AddOrderLogAsync(
                        updatedOrderInfo.UniqueId,
                        $"Payment provider added. Provider: {orderedPaymentProvider.Title}",
                        logType: OrderActivityLogType.Info,
                        ct: ct)
                    .ConfigureAwait(false);

                if (settings.FireEvents)
                {
                    await OrderEvents.OnPaymentProviderAddedAsync(this, new PaymentProviderAddedEventArgs
                    {
                        OrderInfo = updatedOrderInfo
                    }, ct);
                }
            }

            return updatedOrderInfo;

        }
        finally
        {
            if (!settings.IsEventHandler && CheckoutPaymentOperationScope.Current?.OrderId != orderInfo.UniqueId)
            {
                semaphore.Release();
            }
        }
    }
    public async Task<List<OrderInfo>> GetCompleteCustomerOrdersAsync(string userName, CancellationToken ct = default, string? storeAlias = null)
    {
        bool filterStore = !string.IsNullOrEmpty(storeAlias);
        List<OrderData> orders = await _orderRepository.GetStatusOrdersAsync(
            x => x.CustomerUsername == userName && (!filterStore || x.StoreAlias == storeAlias),
            ct,
            OrderStatus.ReadyForDispatch,
            OrderStatus.ReadyForPickup,
            OrderStatus.ReadyForDispatchWhenStockArrives,
            OrderStatus.OfflinePayment,
            OrderStatus.Dispatched

        ).ConfigureAwait(false);

        var result = new List<OrderInfo>(orders.Count);
        if (string.IsNullOrEmpty(storeAlias))
        {
            foreach (OrderData order in orders)
            {
                result.Add(new OrderInfo(order));
            }

            return result;
        }

        // SQL equality is only a prefilter: SQL Server can ignore case and trailing spaces.
        // Keep the ordinal in-memory comparison to preserve exact store alias matching.
        foreach (OrderData order in orders)
        {
            if (order.StoreAlias == storeAlias)
            {
                result.Add(new OrderInfo(order));
            }
        }

        return result;
    }
    public async Task<List<OrderInfo>> GetCompleteCustomerOrdersAsync(int customerId, CancellationToken ct = default, string? storeAlias = null)
    {
        bool filterStore = !string.IsNullOrEmpty(storeAlias);
        List<OrderData> orders = await _orderRepository.GetStatusOrdersAsync(
            x => x.CustomerId == customerId && (!filterStore || x.StoreAlias == storeAlias),
            ct,
            OrderStatus.ReadyForDispatch,
            OrderStatus.ReadyForPickup,
            OrderStatus.ReadyForDispatchWhenStockArrives,
            OrderStatus.OfflinePayment,
            OrderStatus.Dispatched

        ).ConfigureAwait(false);

        if (!string.IsNullOrEmpty(storeAlias))
        {
            // SQL Server equality can ignore case and trailing spaces; retain the exact guard.
            orders = orders.Where(x => x.StoreAlias == storeAlias).ToList();
        }


        return orders.Select(x => new OrderInfo(x)).ToList();
    }

    public async Task<List<OrderInfo>> GetStatusOrdersAsync(CancellationToken ct = default, params OrderStatus[] orderStatuses)
    {
        return (await _orderRepository.GetStatusOrdersAsync(null, ct, orderStatuses).ConfigureAwait(false))
            .Select(x => new OrderInfo(x))
            .ToList();
    }
    public Task<List<OrderInfo>> GetStatusOrdersByCustomerIdAsync(CancellationToken ct = default, params OrderStatus[] orderStatuses)
    {
        if (_ekmRequest?.User?.UserId == null)
        {
            return Task.FromResult(new List<OrderInfo>());
        }

        return GetStatusOrdersByCustomerIdAsync(_ekmRequest.User.UserId, ct, orderStatuses);
    }
    public async Task<List<OrderInfo>> GetStatusOrdersByCustomerIdAsync(int customerId, CancellationToken ct = default, params OrderStatus[] orderStatuses)
    {
        List<OrderData> orders = await _orderRepository.GetStatusOrdersAsync(
            x => x.CustomerId == customerId,
            ct,
            orderStatuses

        ).ConfigureAwait(false);

        return orders.Select(x => new OrderInfo(x)).ToList();
    }
    public async Task<List<OrderInfo>> GetStatusOrdersByCustomerUsernameAsync(string customerUsername, CancellationToken ct = default, params OrderStatus[] orderStatuses)
    {
        List<OrderData> orders = await _orderRepository.GetStatusOrdersAsync(
            x => x.CustomerUsername == customerUsername,
            ct,
            orderStatuses
        ).ConfigureAwait(false);

        return orders.Select(x => new OrderInfo(x)).ToList();
    }

    [Obsolete("This assumes the OrderInfo has been modified already, " +
        "not useful for order modifications since on errors you would have to roll back")]
    private bool CheckStockAvailability(IOrderInfo orderInfo)
    {
        foreach (IOrderLine line in orderInfo.OrderLines)
        {
            if (!line.Product.Backorder)
            {
                if (line.Product.VariantGroups.Any())
                {
                    IProduct? product = Catalog.Instance.GetProduct(line.ProductKey, orderInfo.StoreInfo.Alias, raiseEvent: false);

                    if (product == null)
                    {
                        return false;
                    }

                    foreach (OrderedVariant? variant in line.Product.VariantGroups.SelectMany(x => x.Variants))
                    {
                        IVariant? catalogVariant = Catalog.Instance.GetVariant(variant.Key, orderInfo.StoreInfo.Alias);

                        if (catalogVariant == null)
                        {
                            return false;
                        }

                        decimal variantStock = StockBufferHelper.GetEffectiveStock(
                            Stock.Instance.GetStock(variant.Key, orderInfo.StoreInfo.Alias),
                            product,
                            catalogVariant);

                        if (variantStock < line.Quantity)
                        {
                            return false;
                        }
                    }
                }
                else
                {
                    IProduct? product = Catalog.Instance.GetProduct(line.ProductKey, orderInfo.StoreInfo.Alias, raiseEvent: false);

                    if (product == null)
                    {
                        return false;
                    }

                    decimal productStock = StockBufferHelper.GetEffectiveStock(
                        Stock.Instance.GetStock(line.ProductKey, orderInfo.StoreInfo.Alias),
                        product);

                    if (productStock < line.Quantity)
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    private void VerifyStock(decimal quantity, decimal existingStock, IProduct product, IVariant? variant, IOrderInfo order, IOrderLine line)
    {
        var bufferStock = StockBufferHelper.GetConfiguredStockBuffer(product, variant);
        existingStock = StockBufferHelper.GetEffectiveStock(existingStock, product, variant);

        // The same policy answers here and at checkout, so a line the basket accepts is not refused later
        // for a different reason. The line holds the product as it was when it was added.
        if (!_config.DisableStock
        && _stockPolicy.RequiresStock(order, line)
        && existingStock < quantity)
        {
            throw new NotEnoughStockException(
                $"Stock not available for product {product.Key} and variant {variant?.Key}. ExistingStock: {existingStock}. Quantity: {quantity} BufferStock: {bufferStock}");
        }
    }

    /// <summary>
    /// Verifies all providers match their constraints.
    /// Removes non-compliant providers
    /// 
    /// Gets called on OrderInfo updates, constraints may become invalid if the order total changes.
    /// </summary>
    private void VerifyProviders(OrderInfo orderInfo)
    {
        if (orderInfo.PaymentProvider == null && orderInfo.ShippingProvider == null) return;

        decimal total = GetProviderConstraintAmount(orderInfo);
        string countryCode = orderInfo.CustomerInformation.Customer.Country;

        IStore? store = _storeSvc.GetStoreByAlias(orderInfo.StoreInfo.Alias);

        // Verify paymentProvider constraints
        if (orderInfo.PaymentProvider != null)
        {
            IPaymentProvider? paymentProvider = Providers.Instance.GetPaymentProvider(orderInfo.PaymentProvider.Key, store);

            if (paymentProvider == null)
            {
                _logger.LogError(
                    "Unable to find matching shipping provider {PaymentProviderKey} for Order {UniqueId} ",
                    orderInfo.PaymentProvider.Key,
                    orderInfo.UniqueId);
            }

            // In case of deletion
            if (paymentProvider == null
                || !paymentProvider.Constraints.IsValid(countryCode, total))
            {
                _logger.LogDebug(
                    "Removing invalid payment provider {PaymentProviderKey} from Order {UniqueId}",
                    orderInfo.PaymentProvider.Key,
                    orderInfo.UniqueId);

                orderInfo.PaymentProvider = null;
            }
        }

        // Verify shipping provider constraints
        if (orderInfo.ShippingProvider == null) return;

        IShippingProvider? shippingProvider = Providers.Instance.GetShippingProvider(orderInfo.ShippingProvider.Key, store);

        if (shippingProvider == null)
        {
            _logger.LogError(
                "Unable to find matching shipping provider {ShippingProviderKey} for Order {UniqueId} ",
                orderInfo.ShippingProvider.Key,
                orderInfo.UniqueId);
        }

        // Keep the selection visible when cart changes invalidate its constraints.
        // Checkout revalidates it before payment; only unavailable providers are removed here.
        if (shippingProvider != null) return;

        _logger.LogDebug(
            "Removing invalid shipping provider {ShippingProviderKey} from Order {UniqueId}",
            orderInfo.ShippingProvider.Key,
            orderInfo.UniqueId);
        orderInfo.ShippingProviderInvalidation = new ShippingProviderInvalidation
        {
            ProviderKey = orderInfo.ShippingProvider.Key,
            ProviderName = orderInfo.ShippingProvider.Title ?? string.Empty,
        };
        orderInfo.ShippingProvider = null;
    }

    internal static decimal GetProviderConstraintAmount(IOrderInfo orderInfo)
    {
        decimal amount = orderInfo.ChargedAmount.Value - (orderInfo.ChargedAmountRounding?.Value ?? 0);

        if (orderInfo.ShippingProvider != null)
        {
            amount -= orderInfo.ShippingProvider.Price.Value;
        }

        if (orderInfo.PaymentProvider != null)
        {
            amount -= orderInfo.PaymentProvider.Price.Value;
        }

        return Math.Max(0, amount);
    }

    protected virtual async Task<IOrderInfo> UpdateCustomerInformationInProvidersAsync(Dictionary<string, string>? collection, IOrderInfo order, CancellationToken ct = default)
    {
        Dictionary<string, string> formCollection = collection ?? new Dictionary<string, string>();

        if (formCollection.Keys.Contains("ekomUpdateInformation", StringComparer.OrdinalIgnoreCase))
        {
            bool saveCustomerData = false;

            // Ensure storeAlias is present
            if (!formCollection.ContainsKey("storeAlias"))
            {
                formCollection.Add("storeAlias", order.StoreInfo.Alias);
                saveCustomerData = true;
            }

            // Try to prefill customerName and customerEmail from member if missing
            bool needsCustomerName = !formCollection.ContainsKey("customerName") && string.IsNullOrEmpty(order.CustomerInformation.Customer.Name);
            bool needsCustomerEmail = !formCollection.ContainsKey("customerEmail") && string.IsNullOrEmpty(order.CustomerInformation.Customer.Email);

            if ((needsCustomerName || needsCustomerEmail) && order.CustomerInformation.Customer.UserId != 0)
            {
                var member = _memberService.GetByUsername(order.CustomerInformation.Customer.UserName);

                if (member != null)
                {
                    if (needsCustomerName && !string.IsNullOrEmpty(member.Name))
                    {
                        formCollection.Add("customerName", member.Name);
                    }

                    if (needsCustomerEmail && !string.IsNullOrEmpty(member.Email))
                    {
                        formCollection.Add("customerEmail", member.Email);
                    }
                }
            }

            // Check if any customer or shipping fields were submitted
            if (formCollection.Keys.Any(k =>
                    k.StartsWith("customer", StringComparison.OrdinalIgnoreCase) ||
                    k.StartsWith("shipping", StringComparison.OrdinalIgnoreCase)))
            {
                saveCustomerData = true;
            }

            if (saveCustomerData)
            {
                var filteredFormCollection = formCollection
                    .Where(kvp =>
                        !kvp.Key.Equals("shippingProvider", StringComparison.OrdinalIgnoreCase) &&
                        !kvp.Key.Equals("paymentProvider", StringComparison.OrdinalIgnoreCase))
                    .ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value,
                        StringComparer.OrdinalIgnoreCase
                    );

                order = await Order.Instance.UpdateCustomerInformationAsync(filteredFormCollection, ct: ct).ConfigureAwait(false);
            }
        }

        return order;
    }

    private void ApplyConsentAndTracking(OrderInfo orderInfo, OrderConsent? manualConsent, OrderTracking? manualTracking, bool replaceExisting)
    {
        OrderConsent? consent = _orderTrackingService.ResolveConsent(manualConsent, orderInfo.StoreInfo.Alias);
        if (consent != null)
        {
            _orderTrackingService.ApplyConsent(orderInfo, consent, replaceExisting);
        }

        OrderTracking? tracking = manualTracking?.HasData() == true
            ? manualTracking
            : (!replaceExisting ? _orderTrackingService.ResolveTracking(null) : null);

        if (tracking?.HasData() != true)
        {
            return;
        }

        _orderTrackingService.ApplyTracking(orderInfo, tracking, replaceExisting);
    }


    private Guid GetOrderIdFromCookie(string key)
    {
        if (_httpCtx == null)
        {
            return Guid.Empty;
        }

        // Try to get the cookie value from the response headers first
        string? cookieValue = _httpCtx.Response.GetTypedHeaders()
            .SetCookie.FirstOrDefault(x => x.Name == key)?.Value.ToString()
            ?? _httpCtx.Request.Cookies[key];  // Fallback to request cookies

        if (string.IsNullOrEmpty(cookieValue))
        {
            return Guid.Empty;
        }

        if (Guid.TryParse(cookieValue, out Guid orderId))
        {
            return orderId;
        }

        _logger.LogError($"Failed to parse order id from cookie. Value: {cookieValue}");

        return Guid.Empty;
    }

    private Guid CreateOrderIdCookie(string key)
    {
        var guid = Guid.NewGuid();

        SetOrderIdCookie(key, guid);

        return guid;
    }

    private void SetOrderIdCookie(string key, Guid orderId)
    {

        _httpCtx.Response.Cookies.Append(
            key,
            orderId.ToString(),
            new CookieOptions
            {
                Path = "/",
                Expires = DateTimeOffset.UtcNow.AddDays(_config.BasketCookieLifetime),
                SameSite = SameSiteMode.Lax,
                Secure = _httpCtx.Request.IsHttps,
                HttpOnly = false
            });

    }

    public void DeleteOrderCookie(IStore store)
    {
        if (_httpCtx?.Request?.Cookies == null || _httpCtx.Response?.Cookies == null)
            return;

        string key = CreateKey(store);

        if (_httpCtx.Request.Cookies.ContainsKey(key))
        {
            _httpCtx.Response.Cookies.Delete(key);
        }
    }

    public void EnsureOrderCookie(IStore store, Guid orderId)
    {
        if (_httpCtx?.Request?.Cookies == null || _httpCtx.Response?.Cookies == null)
            return;

        if (store.UserBasket)
        {
            return;
        }

        string key = CreateKey(store);
        Guid cookieOrderId = GetOrderIdFromCookie(key);

        if (cookieOrderId == orderId)
        {
            return;
        }

        // Only set the cookie when it is currently empty to avoid
        // unintentionally switching the active order in multi-tab scenarios.
        if (cookieOrderId == Guid.Empty && orderId != Guid.Empty)
        {
            SetOrderIdCookie(key, orderId);
        }
    }


    private string GenerateOrderNumberTemplate(int referenceId, IStore store)
    {
        string _referenceId = referenceId.ToString();

        if (string.IsNullOrEmpty(store.OrderNumberTemplate))
        {
            return $"{store.OrderNumberPrefix}{referenceId:0000}";
        }

        string template = store.OrderNumberTemplate;

        return template
            .Replace("#orderId#", _referenceId, StringComparison.InvariantCultureIgnoreCase)
            .Replace("#orderIdPadded#", referenceId.ToString("0000"), StringComparison.InvariantCultureIgnoreCase)
            .Replace("#storeAlias#", store.Alias, StringComparison.InvariantCultureIgnoreCase)
            .Replace("#day#", _date.Day.ToString(), StringComparison.InvariantCultureIgnoreCase)
            .Replace("#month#", _date.Month.ToString(), StringComparison.InvariantCultureIgnoreCase)
            .Replace("#year#", _date.Year.ToString(), StringComparison.InvariantCultureIgnoreCase);
    }

    private string CreateKey(IStore? store)
    {
        string key = "ekmOrder";

        if (store != null && !store.ShareBasketBetweenStores)
        {
            key += "-" + store.Alias;
        }

        return key;
    }

    /// See comments for service and under <see cref="OrderSettings"/>
    private SemaphoreSlim GetOrderLock(IOrderInfo orderInfo)
        => _orderLocks.Get(orderInfo.UniqueId);

    /// See comments for service and under <see cref="OrderSettings"/>
    private static readonly OrderLockRegistry _orderLocks = new();
}
