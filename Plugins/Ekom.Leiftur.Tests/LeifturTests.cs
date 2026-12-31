using Ekom.Events;
using Ekom.Leiftur.Events;
using Ekom.Leiftur.Models;
using Ekom.Leiftur.Services;
using Ekom.Models;
using global::Leiftur.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json.Nodes;
using Xunit;

namespace Ekom.Leiftur.Tests;

public sealed class LeifturTests
{
    private const string Secret = "shop-signing-secret";
    private const string Url = "https://api.leiftur.example/v1/shops/019b2c40-0000-7000-8000-000000000002/events";

    internal static IHost CreateHost(RecordingHandler handler, Action<LeifturOptions>? configure = null)
        => Host.CreateDefaultBuilder().ConfigureLogging(x => x.ClearProviders()).ConfigureServices(services =>
        {
            services.AddLeiftur(options =>
            {
                options.Enabled = true;
                options.Url = new Uri(Url);
                options.Secret = Secret;
                options.Dispatching.InitialRetryDelaySeconds = 1;
                configure?.Invoke(options);
            });
            services.AddHttpClient("Ekom.Leiftur").ConfigurePrimaryHttpMessageHandler(() => handler);
        }).Build();

    internal static Mock<IOrderInfo> Order(string? phone = "780 1512", string? consent = null)
    {
        var currency = new CurrencyModel { CurrencyValue = "is-IS", CurrencyFormat = "C" };
        var store = new StoreInfo(Guid.NewGuid(), currency, [currency], "is-IS", "shop", true, 24, true);
        var total = new Mock<ICalculatedPrice>();
        total.SetupGet(x => x.Value).Returns(12990m);
        var order = new Mock<IOrderInfo>();
        order.SetupGet(x => x.UniqueId).Returns(Guid.Parse("bc86b90b-18cb-4a9f-99a8-d61fd86d3470"));
        order.SetupGet(x => x.StoreInfo).Returns(store);
        order.SetupGet(x => x.OrderNumber).Returns("IS0123");
        order.SetupGet(x => x.GrandTotal).Returns(total.Object);
        order.SetupGet(x => x.CreateDate).Returns(new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));
        order.SetupGet(x => x.PaidDate).Returns(new DateTime(2026, 11, 1, 12, 5, 0, DateTimeKind.Utc));
        var properties = new Dictionary<string, string>
        {
            ["customerEmail"] = "customer@example.com",
            ["customerFirstName"] = "Anna",
            ["customerLastName"] = "Jonsdottir",
        };
        if (phone != null) properties["customerPhone"] = phone;
        if (consent != null) properties["customerLeifturConsentToSms"] = consent;
        order.SetupGet(x => x.CustomerInformation).Returns(new CustomerInfo { Customer = new Customer { Properties = properties } });
        return order;
    }

    internal static async Task<LeifturDeliveryResult> Complete(LeifturSubmission submission)
    {
        Assert.Equal(LeifturSubmissionStatus.Queued, submission.Status);
        Assert.NotNull(submission.Completion);
        return await submission.Completion.WaitAsync(TimeSpan.FromSeconds(20));
    }

    private static async Task CheckoutAsync(IHost host, IOrderInfo order)
    {
        var component = new LeifturEkomEvents(host.Services.GetRequiredService<IServiceScopeFactory>(), NullLogger<LeifturEkomEvents>.Instance);
        await component.OnCompleteCheckoutAsync(host, new CompleteCheckoutEventArgs { OrderInfo = order, OrderData = new() }, CancellationToken.None);
    }

    private static async Task<RecordedRequest> OnlyRequestAsync(RecordingHandler handler)
    {
        for (int i = 0; i < 200 && handler.Requests.Count == 0; i++) await Task.Delay(25);
        return Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task CheckoutWithConsentReportsTheOrderAndTheBuyerSignedWithTheSecret()
    {
        using var handler = new RecordingHandler();
        using var host = CreateHost(handler);
        await host.StartAsync();
        await CheckoutAsync(host, Order(consent: "on").Object);
        var request = await OnlyRequestAsync(handler);
        await host.StopAsync();

        Assert.Equal(new Uri(Url), request.Url);
        // The signature is over the bytes that were sent, worked out here independently of the sender.
        Assert.Equal(ShopEventSender.Sign(Secret, request.Raw), request.Signature);
        var body = request.Body;
        Assert.Equal("780 1512", body["phone"]!.GetValue<string>());
        Assert.Equal("Anna", body["firstName"]!.GetValue<string>());
        Assert.Equal("Jonsdottir", body["lastName"]!.GetValue<string>());
        Assert.Equal("customer@example.com", body["email"]!.GetValue<string>());
        Assert.True(body["smsConsent"]!.GetValue<bool>());
        Assert.NotNull(body["consentAt"]);
        Assert.Equal("SHOP:bc86b90b18cb4a9f99a8d61fd86d3470", body["order"]!["id"]!.GetValue<string>());
        Assert.Equal("IS0123", body["order"]!["number"]!.GetValue<string>());
        Assert.Equal(12990m, body["order"]!["total"]!.GetValue<decimal>());
        Assert.Equal("ISK", body["order"]!["currency"]!.GetValue<string>());
        Assert.Equal(new DateTimeOffset(2026, 11, 1, 12, 5, 0, TimeSpan.Zero), body["order"]!["placedAt"]!.GetValue<DateTimeOffset>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    [InlineData("")]
    public async Task CheckoutWithoutConsentReportsOnlyTheNumberAndTheOrder(string? consent)
    {
        using var handler = new RecordingHandler();
        using var host = CreateHost(handler);
        await host.StartAsync();
        await CheckoutAsync(host, Order(consent: consent).Object);
        var body = (await OnlyRequestAsync(handler)).Body;
        await host.StopAsync();

        Assert.Equal(["order", "phone"], body.Select(x => x.Key).Order());
        // Nothing is said about consent, so consent given earlier is left alone.
        Assert.False(body.ContainsKey("smsConsent"));
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("TRUE", true)]
    [InlineData("on", true)]
    [InlineData("1", true)]
    [InlineData("false", false)]
    [InlineData("yes", false)]
    [InlineData("0", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void CheckoutConsentRequiresExplicitOptIn(string? value, bool expected)
        => Assert.Equal(expected, LeifturEkomEvents.HasConsent(value));

    [Fact]
    public async Task ConsentIsReadFromTheConfiguredProperty()
    {
        using var handler = new RecordingHandler();
        using var host = CreateHost(handler, o => o.ConsentProperty = "customerSmsClub");
        await host.StartAsync();
        var order = Order(consent: "true").Object;
        await CheckoutAsync(host, order);
        Assert.False((await OnlyRequestAsync(handler)).Body.ContainsKey("smsConsent"));
        order.CustomerInformation.Customer.Properties["customerSmsClub"] = "true";
        await CheckoutAsync(host, order);
        for (int i = 0; i < 200 && handler.Requests.Count < 2; i++) await Task.Delay(25);
        await host.StopAsync();
        Assert.True(handler.Requests[1].Body["smsConsent"]!.GetValue<bool>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task ABuyerWithoutAPhoneNumberIsNotReported(string? phone)
    {
        using var handler = new RecordingHandler();
        using var host = CreateHost(handler);
        await host.StartAsync();
        var service = host.Services.GetRequiredService<ILeifturShopService>();
        Assert.Equal(LeifturSubmissionStatus.NoPhone, (await service.TrackOrderAsync(Order(phone, "true").Object, true)).Status);
        await CheckoutAsync(host, Order(phone, "true").Object);
        await host.StopAsync();
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(true, true, true, true, true)]     // everything on, consent: the order and the buyer
    [InlineData(true, false, true, false, true)]   // orders off, consent: the buyer alone
    [InlineData(true, false, false, false, false)] // orders off, no consent: nothing to say
    [InlineData(false, true, true, true, false)]   // subscriptions off: the order, and no consent passed on
    public async Task OrdersAndSubscriptionsAreSwitchedIndependently(bool subscriptions, bool orders, bool consent, bool expectOrder, bool expectConsent)
    {
        using var handler = new RecordingHandler();
        using var host = CreateHost(handler, o =>
        {
            o.Subscriptions.Enabled = subscriptions;
            o.Orders.Enabled = orders;
        });
        await host.StartAsync();
        await CheckoutAsync(host, Order(consent: consent ? "true" : "false").Object);
        await Task.Delay(expectOrder || expectConsent ? 0 : 200);
        if (!expectOrder && !expectConsent)
        {
            await host.StopAsync();
            Assert.Empty(handler.Requests);
            return;
        }
        var body = (await OnlyRequestAsync(handler)).Body;
        await host.StopAsync();
        Assert.Equal(expectOrder, body.ContainsKey("order"));
        Assert.Equal(expectConsent, body.ContainsKey("smsConsent"));
    }

    [Fact]
    public async Task NothingIsSentWhileThePluginIsSwitchedOffOrHasNoConnection()
    {
        using var handler = new RecordingHandler();
        using (var off = CreateHost(handler, o => o.Enabled = false))
        {
            await off.StartAsync();
            var service = off.Services.GetRequiredService<ILeifturShopService>();
            Assert.Equal(LeifturSubmissionStatus.Disabled, (await service.TrackOrderAsync(Order().Object)).Status);
            await CheckoutAsync(off, Order(consent: "true").Object);
            await off.StopAsync();
        }
        using (var unset = CreateHost(handler, o => o.Secret = null))
        {
            await unset.StartAsync();
            var service = unset.Services.GetRequiredService<ILeifturShopService>();
            Assert.Equal(LeifturSubmissionStatus.ConfigurationMissing, (await service.TrackOrderAsync(Order().Object)).Status);
            await CheckoutAsync(unset, Order(consent: "true").Object);
            await unset.StopAsync();
        }
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task ACheckoutCompletesWhenThePackageIsInstalledButNotRegistered()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var component = new LeifturEkomEvents(provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<LeifturEkomEvents>.Instance);
        await component.OnCompleteCheckoutAsync(this, new CompleteCheckoutEventArgs { OrderInfo = Order(consent: "true").Object, OrderData = new() }, CancellationToken.None);
    }

    [Fact]
    public async Task AStoreWithItsOwnConnectionUsesItsOwnAddressAndSecret()
    {
        using var handler = new RecordingHandler();
        var other = new Uri("https://api.leiftur.example/v1/shops/019b2c40-0000-7000-8000-000000000009/events");
        using var host = CreateHost(handler, o =>
        {
            o.Stores.Add(new LeifturStoreOptions { Alias = "SHOP", Url = other, Secret = "store-secret" });
            o.Stores.Add(new LeifturStoreOptions { Alias = "halfway", Url = other });
        });
        await host.StartAsync();
        var service = host.Services.GetRequiredService<ILeifturShopService>();
        Assert.Equal(LeifturDeliveryStatus.Accepted, (await Complete(await service.TrackOrderAsync(Order().Object))).Status);
        // A store's own address is never signed with the shared secret.
        Assert.Equal(LeifturSubmissionStatus.ConfigurationMissing,
            (await service.UnsubscribeAsync("halfway", "7801512")).Status);
        await host.StopAsync();

        var request = Assert.Single(handler.Requests);
        Assert.Equal(other, request.Url);
        Assert.Equal(ShopEventSender.Sign("store-secret", request.Raw), request.Signature);
    }

    [Fact]
    public async Task SubscribingAndUnsubscribingByHandSayWhatWasAskedAndNothingMore()
    {
        using var handler = new RecordingHandler();
        using var host = CreateHost(handler, o => o.Subscriptions.Enabled = false);
        await host.StartAsync();
        var service = host.Services.GetRequiredService<ILeifturShopService>();
        var contact = new LeifturContact { StoreAlias = "shop", Phone = " 7801512 ", FirstName = "Anna" };
        Assert.Equal(LeifturSubmissionStatus.Disabled, (await service.SubscribeAsync(contact)).Status);
        // A withdrawal goes through even with subscriptions switched off.
        Assert.Equal(LeifturDeliveryStatus.Accepted, (await Complete(await service.UnsubscribeAsync("shop", "7801512"))).Status);
        await host.StopAsync();
        var body = Assert.Single(handler.Requests).Body;
        Assert.Equal(["phone", "smsConsent"], body.Select(x => x.Key).Order());
        Assert.False(body["smsConsent"]!.GetValue<bool>());

        using var second = new RecordingHandler();
        using var on = CreateHost(second);
        await on.StartAsync();
        Assert.Equal(LeifturDeliveryStatus.Accepted,
            (await Complete(await on.Services.GetRequiredService<ILeifturShopService>().SubscribeAsync(contact))).Status);
        await on.StopAsync();
        body = Assert.Single(second.Requests).Body;
        Assert.Equal(("7801512", "Anna", true), (body["phone"]!.GetValue<string>(), body["firstName"]!.GetValue<string>(), body["smsConsent"]!.GetValue<bool>()));
        Assert.False(body.ContainsKey("order"));
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task AnEventLeifturCouldNotTakeIsSentAgain(HttpStatusCode first)
    {
        int attempt = 0;
        using var handler = new RecordingHandler(_ => new(++attempt == 1 ? first : HttpStatusCode.OK));
        using var host = CreateHost(handler);
        await host.StartAsync();
        var result = await Complete(await host.Services.GetRequiredService<ILeifturShopService>().TrackOrderAsync(Order().Object));
        await host.StopAsync();
        Assert.Equal(LeifturDeliveryStatus.Accepted, result.Status);
        Assert.Equal(2, handler.Requests.Count);
        // The second attempt is the same event, byte for byte.
        Assert.Equal(handler.Requests[0].Signature, handler.Requests[1].Signature);
    }

    [Fact]
    public async Task AnUnreachableLeifturIsRetriedAndThenGivenUpOnWithoutFailingAnything()
    {
        using var handler = new RecordingHandler(_ => throw new HttpRequestException("no route"));
        using var host = CreateHost(handler, o => o.Dispatching.MaxAttempts = 2);
        await host.StartAsync();
        var result = await Complete(await host.Services.GetRequiredService<ILeifturShopService>().TrackOrderAsync(Order().Object));
        await host.StopAsync();
        Assert.Equal(LeifturDeliveryStatus.Unknown, result.Status);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task AnEventLeifturRefusesIsNotSentAgain(HttpStatusCode status)
    {
        using var handler = new RecordingHandler(_ => new(status));
        using var host = CreateHost(handler);
        await host.StartAsync();
        var result = await Complete(await host.Services.GetRequiredService<ILeifturShopService>().TrackOrderAsync(Order().Object));
        await host.StopAsync();
        Assert.Equal((LeifturDeliveryStatus.Failed, (int)status), (result.Status, result.HttpStatus));
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task AFullQueueTurnsEventsAwayInsteadOfHoldingUpTheCheckout()
    {
        using var handler = new RecordingHandler();
        using var host = CreateHost(handler, o => o.Dispatching.MaxQueueSize = 1);
        var service = host.Services.GetRequiredService<ILeifturShopService>();
        // The dispatcher is not started, so the one place in the queue stays taken.
        Assert.Equal(LeifturSubmissionStatus.Queued, (await service.TrackOrderAsync(Order().Object)).Status);
        Assert.Equal(LeifturSubmissionStatus.QueueFull, (await service.TrackOrderAsync(Order().Object)).Status);
        await CheckoutAsync(host, Order(consent: "true").Object);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    [SuppressMessage("Usage", "CA2234", Justification = "Uri strings keep the cases readable.")]
    public void SettingsThatWouldSendBuyersSomewhereUnsafeAreRefused()
    {
        var validator = new LeifturOptionsValidator();
        static LeifturOptions With(Action<LeifturOptions> change)
        {
            var options = new LeifturOptions { Url = new Uri(Url), Secret = Secret };
            change(options);
            return options;
        }

        Assert.True(validator.Validate(null, With(_ => { })).Succeeded);
        Assert.True(validator.Validate(null, With(o => o.Url = null)).Succeeded);
        Assert.True(validator.Validate(null, With(o => o.Url = new Uri("http://localhost:5198/v1/shops/x/events"))).Succeeded);
        Assert.True(validator.Validate(null, With(o => o.Url = new Uri("http://api.leiftur.example/v1/shops/x/events"))).Failed);
        Assert.True(validator.Validate(null, With(o => o.Url = new Uri("https://user:pw@api.leiftur.example/e"))).Failed);
        Assert.True(validator.Validate(null, With(o => o.Url = new Uri("https://api.leiftur.example/e?x=1"))).Failed);
        Assert.True(validator.Validate(null, With(o => o.Secret = "line\nbreak")).Failed);
        Assert.True(validator.Validate(null, With(o => o.ConsentProperty = " ")).Failed);
        Assert.True(validator.Validate(null, With(o => o.Dispatching.MaxAttempts = 0)).Failed);
        Assert.True(validator.Validate(null, With(o => o.Stores.Add(new LeifturStoreOptions { Alias = "" }))).Failed);
        Assert.True(validator.Validate(null, With(o =>
        {
            o.Stores.Add(new LeifturStoreOptions { Alias = "shop" });
            o.Stores.Add(new LeifturStoreOptions { Alias = "SHOP" });
        })).Failed);
        Assert.True(validator.Validate(null, With(o => o.Stores.Add(new LeifturStoreOptions { Alias = "a", Url = new Uri("http://evil.example/e") }))).Failed);
    }
}

internal sealed record RecordedRequest(Uri Url, string Signature, byte[] Raw)
{
    public JsonObject Body => JsonNode.Parse(Raw)!.AsObject();
}

internal sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage>? respond = null) : HttpMessageHandler
{
    private readonly List<RecordedRequest> _requests = [];
    public IReadOnlyList<RecordedRequest> Requests { get { lock (_requests) return _requests.ToArray(); } }

    [SuppressMessage("Reliability", "CA2000", Justification = "Response ownership transfers to the HTTP client caller.")]
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        byte[] raw = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
        lock (_requests) _requests.Add(new(request.RequestUri!, request.Headers.GetValues(ShopEventSender.SignatureHeader).Single(), raw));
        return respond?.Invoke(request) ?? new HttpResponseMessage(HttpStatusCode.OK);
    }
}
