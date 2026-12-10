# Changelog

## [1.1.0](https://github.com/Vettvangur/Ekom/compare/Ekom.AI.U17-v1.0.0...Ekom.AI.U17-v1.1.0) (2026-12-10)


### Miscellaneous Chores

* **Ekom.AI.U17:** Synchronize Ekom.AI versions

## 1.0.0 (2026-12-10)


### Features

* **ai:** add read-only Ekom order tools for Umbraco AI ([#1324](https://github.com/Vettvangur/Ekom/issues/1324)) ([cc195aa](https://github.com/Vettvangur/Ekom/commit/cc195aa1c3a0d579a4c44d7cf429d362379b2f80))

## Changelog

## Unreleased

- Add read-only Umbraco AI tools for Ekom orders: `ekom-search-orders`, `ekom-order-details` and `ekom-order-activity` in the `ekom-orders-read` scope, for Umbraco 17, 18 and 19.
- Check the backoffice user's Ekom manager and store access on every call before any order is read.
- Add `AddEkomAI` with `AllowedStores`, `IncludeCustomerContact`, `IncludeActivityLog`, overridable tool descriptions and opt-in agent provisioning.
