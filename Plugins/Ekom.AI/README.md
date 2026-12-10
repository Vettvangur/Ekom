# Ekom.AI

Read-only Ekom order tools for [Umbraco AI](https://docs.umbraco.com/umbraco-ai). Backoffice staff can ask an Umbraco AI agent, for example in Copilot, to search a store's orders and to read an order's details and activity log. The tools never change an order.

| Umbraco | Package | Depends on |
| --- | --- | --- |
| 17 | `Ekom.AI.U17` | `Ekom.U17`, `Umbraco.AI.Core` 17.x, `Umbraco.AI.Agent.Core` 17.x |
| 18 | `Ekom.AI.U18` | `Ekom.U18`, `Umbraco.AI.Core` 18.x, `Umbraco.AI.Agent.Core` 18.x |
| 19 | `Ekom.AI.U19` | `Ekom.U19`, `Umbraco.AI.Core` 19.x, `Umbraco.AI.Agent.Core` 19.x |

Install the package that matches the Ekom runtime package on your site. Umbraco AI itself, with a provider and a profile, must already be set up.

## Register

Installing the package is not enough. Call `AddEkomAI` on the Umbraco builder in `Program.cs`:

```csharp
using Ekom.AI;

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddComposers()
    .AddEkomAI(options =>
    {
        options.AllowedStores.Add("MyStore");
        options.IncludeActivityLog = true;
    })
    .Build();
```

Without `AddEkomAI` the tools are still discovered by Umbraco AI, but every call answers that they are not enabled.

## Tools

All tools belong to the `ekom-orders-read` scope and are not destructive.

| Tool id | What it returns |
| --- | --- |
| `ekom-search-orders` | One page of a store's orders. Search by exact identifier (order number, reference number or order UUID, across all dates and statuses), or by date range with optional free text, status and SKU. |
| `ekom-order-details` | One order's status, dates, total and currency, and its first 100 lines (SKU, title, quantity, total with VAT). |
| `ekom-order-activity` | One page of an order's activity log, newest first. Only available when `IncludeActivityLog` is on. |

Every tool takes a store alias. The search rules are:

- Without dates, the last 30 days are searched, today included. `today` is resolved by the server, using its local date.
- A range covers at most 93 days, both end days included.
- `ReadyForDispatch` and `Dispatched` searches filter on the paid date; every other search filters on the creation date. The result says which (`DateField`), or `None` for an identifier lookup.
- A query that is only digits or a UUID is looked up as an identifier.
- Pages are 1 to 10000, page sizes 1 to 50.

Activity messages longer than 2000 characters are cut, and `MessageTruncated` says so.

## Access

Every call is checked, and nothing is read before the check passes:

1. The request must be an authenticated backoffice request. Copilot calls the tools on the Umbraco management API with a bearer token; Ekom's `ISecurityService` resolves that user (Ekom 1.4.24 or later).
2. The user must pass Ekom's manager access check (`Ekom:Manager:SectionAccessGroup`, `StoreGroupPermissions`) and have access to the requested store.
3. When `AllowedStores` is not empty, the store must be listed. The list narrows access; it never grants it.

Each read is filtered by store in SQL, and the returned rows are checked again. A search that ever returns another store's row fails instead of answering. An order that does not exist and an order of another store both answer "Order not found." The activity log is only read after the order's store is confirmed.

Agent visibility is not a security boundary: a user who can see an agent but lacks store access receives no order data.

## What is never returned

The raw order snapshot, custom data, gift card codes, payment provider data, addresses and identity numbers. Customer name and email are only returned when `IncludeCustomerContact` is on.

Tool results are sent to the AI model configured in Umbraco AI. Activity log messages are free text and can contain customer or integration data; leave `IncludeActivityLog` off unless that is acceptable for your model provider.

## Options

Settings are read from `Ekom:AI` and then from the delegate passed to `AddEkomAI`.

| Option | Default | Meaning |
| --- | --- | --- |
| `AllowedStores` | empty | Store aliases the tools may read. Empty means any store the user can access in the Ekom manager. |
| `IncludeCustomerContact` | `false` | Return the customer's name and email. |
| `IncludeActivityLog` | `false` | Register `ekom-order-activity`. |
| `ToolDescriptions` | empty | Replacement tool descriptions keyed by tool id, for example to describe the tools in the site's language. |
| `ProvisionAgent` | `false` | Create an orders assistant agent at startup. Requires `AgentProfileId`. An existing agent with the alias is never changed. |
| `AgentProfileId` | none | The Umbraco AI profile the agent uses. |
| `AgentAlias` | `ekom-orders-assistant` | Alias of the agent. |
| `AgentName`, `AgentDescription` | English defaults | Shown in the backoffice. |
| `AgentInstructions` | built-in English instructions | Replaces the agent's instructions. |
| `AgentSurfaceIds` | `copilot` | Surfaces the agent is offered on. |

```json
{
  "Ekom": {
    "AI": {
      "AllowedStores": [ "MyStore" ],
      "IncludeActivityLog": true,
      "ProvisionAgent": true,
      "AgentProfileId": "00000000-0000-0000-0000-000000000000",
      "ToolDescriptions": {
        "ekom-search-orders": "Search the orders of MyStore."
      }
    }
  }
}
```

The provisioned agent may use only the enabled Ekom tools. You can also create an agent yourself in **AI > Agents** and allow the `ekom-*` tools or the `ekom-orders-read` scope.

## Extending

`IEkomOrdersAuthorization` and `IEkomOrdersRepository` are registered with `TryAdd`, so a site can register its own implementation before calling `AddEkomAI`.
