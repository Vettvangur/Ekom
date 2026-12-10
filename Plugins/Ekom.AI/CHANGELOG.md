# Changelog

## Unreleased

- Add read-only Umbraco AI tools for Ekom orders: `ekom-search-orders`, `ekom-order-details` and `ekom-order-activity` in the `ekom-orders-read` scope, for Umbraco 17, 18 and 19.
- Check the backoffice user's Ekom manager and store access on every call before any order is read.
- Add `AddEkomAI` with `AllowedStores`, `IncludeCustomerContact`, `IncludeActivityLog`, overridable tool descriptions and opt-in agent provisioning.
