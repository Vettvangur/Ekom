# Ekom AI

Read-only Ekom order tools for Umbraco AI. Backoffice staff can ask an Umbraco AI agent, for example in Copilot, to search orders and to read an order's details and activity log. Every tool call checks the user's own Ekom manager access to the store.

## Install

Install the package that matches your Umbraco version. Ekom and Umbraco AI must already be installed on the site.

| Umbraco | Package |
| --- | --- |
| 17 | `Ekom.AI.U17` |
| 18 | `Ekom.AI.U18` |
| 19 | `Ekom.AI.U19` |

```bash
dotnet add package Ekom.AI.U19
```

Then enable the tools at startup:

```csharp
umbracoBuilder.AddEkomAI();
```

Customer contact details, the activity log and the ready-made agent are off until you turn them on.

## Documentation

- [Configuration reference](https://github.com/Vettvangur/Ekom/tree/Ekom/Plugins/Ekom.AI)
- [Ekom integrations](https://vettvangur.gitbook.io/ekom/integrations)
- [Ekom documentation](https://vettvangur.gitbook.io/ekom)

## Help

Report bugs and ask questions in [GitHub issues](https://github.com/Vettvangur/Ekom/issues).
