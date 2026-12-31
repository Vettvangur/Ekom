# Ekom.Leiftur

Sends completed orders and SMS marketing consent from an Ekom store to [Leiftur](https://leiftur.is), so the store's buyers can join its SMS list at checkout, orders are credited to the campaign that led to them, and Leiftur's order automations run.

| Package | Umbraco | Framework |
| --- | --- | --- |
| Ekom.Leiftur | 17 | .NET 10 |
| Ekom.Leiftur.U18 | 18 | .NET 10 |
| Ekom.Leiftur.U19 | 19 | .NET 11 |

## Set up

1. In Leiftur, create a shop connection with the platform `Custom` and the contact list buyers should join. Leiftur returns the connection's address and, once, its signing secret.
2. Install the package and call `builder.Services.AddLeiftur()` (`using Ekom.Leiftur;`). The Umbraco composer attaches the checkout handler; the services still need this call.
3. Add the settings:

```json
{
  "Ekom": {
    "Leiftur": {
      "Enabled": true,
      "Url": "https://api.leiftur.is/v1/shops/<connection id>/events",
      "Secret": "use-environment-variables-or-secret-storage"
    }
  }
}
```

4. Add the consent box to the checkout form (see below).

`Enabled` defaults to false. A missing `Url` or `Secret` returns `ConfigurationMissing` and logs a warning for each checkout; it does not prevent host startup. An address that is not HTTPS, has a query or carries credentials fails options validation, as do duplicate or blank store aliases and invalid queue settings. Plain HTTP is accepted only for an address on the same machine, for development against a local Leiftur. Use `Ekom__Leiftur__Secret` and `Ekom__Leiftur__Stores__0__Secret` for environment secrets.

### More than one store

Stores report to the shared connection unless they name their own:

```json
"Stores": [
  { "Alias": "iceland", "Url": "https://api.leiftur.is/v1/shops/<another id>/events", "Secret": "store-secret" }
]
```

Store aliases match case-insensitively. A store that names its own `Url` must also name its own `Secret`; it is never signed with the shared one. Order ids are the uppercased store alias plus the Ekom order GUID, so stores sharing a connection cannot overwrite each other's orders. Keep store aliases stable.

## What is sent, and when

One event is sent for each completed checkout, from a background queue:

| The buyer | Leiftur receives |
| --- | --- |
| Ticked the SMS consent box | Phone number, first and last name, email, consent with the time it was given, and the order |
| Did not tick it | Phone number and the order, nothing else |
| Gave no phone number | Nothing |

The order is its id, order number, grand total, currency and the time it was paid (or created). No order lines, addresses or payment details are sent.

A buyer who did not tick the box is still reported with their number and order. Leiftur needs both to credit an order to a text the buyer was sent earlier; the buyer may have joined the list at a previous purchase. They are not added to the list, and the event says nothing about consent, so it never withdraws consent given before. To send nothing at all for such buyers, set `Orders:Enabled` to false; orders are then not credited to campaigns and order automations do not run.

| Setting | Default | Effect when false |
| --- | --- | --- |
| `Orders:Enabled` | true | Orders are not reported. A buyer who ticked the box is still added to the list. |
| `Subscriptions:Enabled` | true | Consent is not reported and nobody is added to a list. Orders are still reported. |

## The consent box

On completed checkout the customer property `customerLeifturConsentToSms` is read; the values `true`, `1` and `on` count as consent. Anything else, or no value, does not. Ordinary purchases do not opt customers into marketing.

```html
<input type="hidden" name="customerLeifturConsentToSms" value="false" />
<input type="checkbox" name="customerLeifturConsentToSms" value="true" />
```

Submit false for an unticked box so that a value from an earlier cart is cleared. The box must not be ticked in advance. Set the wording buyers agree to as the shop connection's consent text in Leiftur; it is stored with every contact the store adds. To read another property, set `ConsentProperty`.

## Subscribing and unsubscribing from your own code

Inject `ILeifturShopService` from `Ekom.Leiftur.Services`:

```csharp
// Only after explicit consent to marketing by SMS:
await leiftur.SubscribeAsync(new LeifturContact
{
    StoreAlias = "iceland",
    Phone = "780 1512",
    FirstName = "Anna",
}, cancellationToken);

// When a customer withdraws, for example on their account page:
await leiftur.UnsubscribeAsync("iceland", "780 1512", cancellationToken);

// An order outside the checkout event:
await leiftur.TrackOrderAsync(order, smsConsent: false, cancellationToken);
```

A withdrawal is sent even when `Subscriptions:Enabled` is false. Phone numbers are sent as typed; Leiftur normalizes them and ignores numbers it cannot use. Public sign-up endpoints must apply their own authentication and anti-abuse controls.

Each call returns a `LeifturSubmission`: `Queued`, `Disabled`, `ConfigurationMissing`, `QueueFull` or `NoPhone`. For queued work, `Completion` resolves when Leiftur has answered: `Accepted`, `Failed` (Leiftur refused it, for example for a wrong secret; not tried again), `Unknown` (Leiftur could not be reached within the attempts) or `Cancelled`. `Accepted` means Leiftur took the event, not that a text was sent.

## Delivery and failure

A checkout never waits for Leiftur and never fails because of it. Events are queued in memory and sent by a background service.

- An event Leiftur could not take (no connection, a timeout, HTTP 429 or 5xx) is sent again, up to `Dispatching:MaxAttempts` times (default 5) with a growing delay from `InitialRetryDelaySeconds` (2) to `MaxRetryDelaySeconds` (120). Leiftur takes the same event twice without harm: an order replaces itself and a person is added once.
- An event Leiftur refuses (HTTP 400, 401, 404) is not sent again. A warning is logged with the store alias and the HTTP status. Leiftur also records the refusal on the shop connection and, if asked, announces it with its `shop.failing` webhook event.
- The queue holds `Dispatching:MaxQueueSize` events (default 1000). When it is full, new events are turned away with `QueueFull` and a warning.
- The queue is not durable. Events still waiting when the site stops or restarts are lost; there is no outbox. An order missed this way is not credited to a campaign, and a consent missed this way is not recorded: the buyer has to be added again.

Logs carry the store alias, a correlation id and the outcome. Phone numbers, names and emails are not logged.

## Not included

- Refunds and cancellations are not reported.
- Abandoned carts are not reported; Leiftur has no automation for them yet.
- There is no settings screen in the backoffice. Configuration is in app settings.

## Validation

```shell
dotnet test Plugins/Ekom.Leiftur.Tests/Ekom.Leiftur.Tests.csproj
dotnet test Plugins/Ekom.Leiftur.Tests/Ekom.Leiftur.Tests.csproj -p:LeifturUmbracoVersion=18
dotnet test Plugins/Ekom.Leiftur.Tests/Ekom.Leiftur.Tests.csproj -p:LeifturUmbracoVersion=19
```

No Leiftur account is needed for the automated tests. Before production, use a test shop connection to verify a checkout with and without the consent box ticked, and a withdrawal.

## Releases

Release automation uses `Ekom.Leiftur-v*`, `Ekom.Leiftur.U18-v*` and `Ekom.Leiftur.U19-v*` tags. Configure NuGet trusted publishing for the three package IDs and workflows before the first release; without it the publishing workflows fail at the NuGet login.

The three packages share one version through the same linked-version configuration as Brevo. The first release is 1.0.0. Conventional commits that touch `Plugins/Ekom.Leiftur` are picked up by release-please into the shared `chore: release Ekom` PR; merging that PR creates the tags, and the tags trigger the matching publishing workflows. No manual tag push is needed.
