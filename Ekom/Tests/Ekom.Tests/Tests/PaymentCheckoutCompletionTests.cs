using Ekom.Models;
using Ekom.Payments;
using Ekom.Umb.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json;
using System.Reflection;
using Xunit;

namespace Ekom.Tests.Tests;

[Collection("Reservations")]
public sealed class PaymentCheckoutCompletionTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StandalonePaymentDoesNotResolveShopServices(bool donation)
    {
        // A standalone payment has no shop services or Ekom order. SOS uses its own orderId.
        using var services = new ServiceCollection().BuildServiceProvider();
        var settings = new PaymentSettings { OrderUniqueId = Guid.NewGuid(), OrderNumber = "DONATION-1", Store = "SOS", Currency = "ISK", Language = "is-IS" };
        if (donation) settings.OrderCustomData["orderId"] = settings.OrderUniqueId.ToString();

        await InvokeHandlerAsync(services, settings);
        await InvokeHandlerAsync(services, settings); // Repeated callbacks also remain a no-op.
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task InvalidShopReferenceIsNotTreatedAsStandalone(string reference)
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var settings = new PaymentSettings { OrderUniqueId = Guid.NewGuid(), OrderNumber = "IS-1234", Store = "main", Currency = "ISK", Language = "is-IS" };
        settings.OrderCustomData["orderId"] = Guid.NewGuid().ToString();
        settings.OrderCustomData["ekomOrderUniqueId"] = reference;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => InvokeHandlerAsync(services, settings));
        Assert.Equal("Payment has an invalid Ekom order reference for checkout completion.", error.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ShopPaymentCompletesThroughStartupHandlerAndDuplicateDoesNotConsumeStockAgain(bool reservations)
    {
        using var fixture = new CheckoutPaymentWindowFixture(reservations);
        await fixture.PayAsync();
        var attempt = await fixture.CurrentAttemptIdAsync();

        await fixture.ProviderConfirmsPaymentAsync(throughPaymentHandler: true);
        await fixture.ProviderConfirmsPaymentAsync(throughPaymentHandler: true);

        Assert.True(await fixture.StockCompletedAsync());
        Assert.Equal(9, await fixture.StockAsync());
        Assert.Equal(CheckoutPaymentAttemptState.Completed, await fixture.AttemptStateAsync(attempt));
    }

    internal static Task InvokeHandlerAsync(IServiceProvider services, PaymentSettings settings)
    {
        // net8 exercises U10 (Umbraco 13); net10 exercises U17, also shared by U18.
        var startupType = typeof(ImportService).Assembly.GetType("Ekom.Umb.EkomStartup", throwOnError: true)!;
        var logger = typeof(NullLogger<>).MakeGenericType(startupType).GetField("Instance")!.GetValue(null);
        var startup = Activator.CreateInstance(startupType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null, args: [logger, services, null, null, null], culture: null)!;
        var args = new SuccessEventArgs
        {
            OrderStatus = new Ekom.Payments.OrderStatus { EkomPaymentSettingsData = JsonConvert.SerializeObject(settings) },
        };
        var handler = startupType.GetMethod("RetryCheckoutCompletionAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (Task)handler.Invoke(startup, [null, args])!;
    }
}
