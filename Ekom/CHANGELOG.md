# Changelog

## Unreleased

- Manager shows the recorded user or process on each order activity entry.
- Completing fulfillment in Manager now follows `AutoClosePaidAndFulfilledOrders`, including store overrides. By default, this closes paid, open orders unless they were reopened.

## [1.6.6](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.6.5...Ekom-v1.6.6) (2026-12-27)


### Bug Fixes

* **checkout:** finish paid orders after disconnects and log callback outcomes ([#1376](https://github.com/Vettvangur/Ekom/issues/1376)) ([56a833f](https://github.com/Vettvangur/Ekom/commit/56a833fa14ebcaa091a49a679ef2a0a810cd9746))

## [1.6.5](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.6.4...Ekom-v1.6.5) (2026-12-18)


### Bug Fixes

* **orders:** move historical total repairs out of application startup ([#1374](https://github.com/Vettvangur/Ekom/issues/1374)) ([45fc7c3](https://github.com/Vettvangur/Ekom/commit/45fc7c3bdd100bce6906eb167c23619904738c0d))

## [1.6.4](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.6.3...Ekom-v1.6.4) (2026-12-18)


### Bug Fixes

* **orders:** preserve fractional totals and repair rounded SQL Server orders ([#1372](https://github.com/Vettvangur/Ekom/issues/1372)) ([d629b8c](https://github.com/Vettvangur/Ekom/commit/d629b8c0c2751754331e0a246dc3a08a2b003efc))

## [1.6.3](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.6.2...Ekom-v1.6.3) (2026-12-17)


### Bug Fixes

* **manager:** honor auto-close on fulfillment and show activity actors ([#1370](https://github.com/Vettvangur/Ekom/issues/1370)) ([b36229a](https://github.com/Vettvangur/Ekom/commit/b36229a8721e73f9ffce839b2d25dc25411370ef))

## [1.6.2](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.6.1...Ekom-v1.6.2) (2026-12-17)


### Bug Fixes

* **manager:** speed up order searches and cancel superseded requests ([#1368](https://github.com/Vettvangur/Ekom/issues/1368)) ([16612fd](https://github.com/Vettvangur/Ekom/commit/16612fd3abc84f7493e9ed506a2398467ec536da))

## [1.6.1](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.6.0...Ekom-v1.6.1) (2026-12-16)


### Bug Fixes

* **manager:** order views by status, search across all statuses, and payment and fulfillment column filters ([#1366](https://github.com/Vettvangur/Ekom/issues/1366)) ([298e9a5](https://github.com/Vettvangur/Ekom/commit/298e9a53908c8f05b15630a8512309a0511fdc49))

## [1.6.0](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.5.3...Ekom-v1.6.0) (2026-12-16)


### Features

* **search:** improve catalog pickers and built-in storefront search on Umbraco 19 ([#1362](https://github.com/Vettvangur/Ekom/issues/1362)) ([8bd231e](https://github.com/Vettvangur/Ekom/commit/8bd231eae7b9f68df71f853fbd56df6d7686f165))

## [1.5.3](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.5.2...Ekom-v1.5.3) (2026-12-16)


### Features

* **orders:** add opt-in per-line VAT rounding and charged amount rounding ([#1363](https://github.com/Vettvangur/Ekom/issues/1363)) ([f6b5ed9](https://github.com/Vettvangur/Ekom/commit/f6b5ed99d07b71a20ea1cc6031b82740b29438a5))

## [1.5.2](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.5.1...Ekom-v1.5.2) (2026-12-15)


### Bug Fixes

* **umbraco:** resolve localized link and media pickers on Umbraco 17–19 ([#1360](https://github.com/Vettvangur/Ekom/issues/1360)) ([5b657e1](https://github.com/Vettvangur/Ekom/commit/5b657e15ff91a640fe866b96a5e29db68cf41f71))

## [1.5.1](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.5.0...Ekom-v1.5.1) (2026-12-15)


### Bug Fixes

* **payments:** compare captured and order totals at currency precision ([#1358](https://github.com/Vettvangur/Ekom/issues/1358)) ([1e4d972](https://github.com/Vettvangur/Ekom/commit/1e4d9727ea8cf58e81d9d98fa21bbb4c4b42ef14))

## [1.5.0](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.36...Ekom-v1.5.0) (2026-12-15)


### Features

* **manager:** change order, payment and fulfillment statuses independently on drafts and on open, closed or cancelled orders. Manual changes no longer auto-close orders. Checkout locks and payment history are preserved. ([#1355](https://github.com/Vettvangur/Ekom/issues/1355)) ([490a3cd](https://github.com/Vettvangur/Ekom/commit/490a3cdcd89982a9995c47508b863c02c8ccf4b0))

## [1.4.36](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.35...Ekom-v1.4.36) (2026-12-15)


### Bug Fixes

* **backoffice:** preserve Umbraco JSON values in data type responses ([#1353](https://github.com/Vettvangur/Ekom/issues/1353)) ([646486a](https://github.com/Vettvangur/Ekom/commit/646486abd3ccd1dd7e837bd8b437c75802c3e3fc))

<details>
<summary>Details</summary>

* **backoffice:** fix HTTP 500 errors when loading image pickers with configured crops in Umbraco 19.

</details>

## [1.4.35](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.34...Ekom-v1.4.35) (2026-12-15)


### Bug Fixes

* **checkout:** show the failing handler, completion stage and exception type in the order activity log when a checkout handler fails. Full exception details stay in the application log. ([#1351](https://github.com/Vettvangur/Ekom/issues/1351)) ([c52671c](https://github.com/Vettvangur/Ekom/commit/c52671c9a94ed247286dc5f7d23b9e44bca554b3))

## [1.4.34](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.33...Ekom-v1.4.34) (2026-12-15)


### Bug Fixes

* **metafields:** sort numeric facet values consistently across cultures ([#1347](https://github.com/Vettvangur/Ekom/issues/1347)) ([404aa8e](https://github.com/Vettvangur/Ekom/commit/404aa8ebb762afe36cab7c01655b509b57e1ac63))

## [1.4.33](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.32...Ekom-v1.4.33) (2026-12-15)


### Bug Fixes

* **import:** load catalog descendants in pages of 500 instead of 2,000 to reduce the risk of SQL timeouts during large imports. ([#1348](https://github.com/Vettvangur/Ekom/issues/1348)) ([8074f15](https://github.com/Vettvangur/Ekom/commit/8074f15383440e9caf477060fc62e3d0adad90f5))

## [1.4.32](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.31...Ekom-v1.4.32) (2026-12-14)


### Bug Fixes

* **manager:** keep focus, cursor position and selected text in the order search field while results refresh in Umbraco 17, 18 and 19. ([#1345](https://github.com/Vettvangur/Ekom/issues/1345)) ([22653a2](https://github.com/Vettvangur/Ekom/commit/22653a2046d510a2f62479de688494f14ab26119))

## [1.4.31](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.30...Ekom-v1.4.31) (2026-12-14)


### Bug Fixes

* **manager:** distinguish fulfillment stages and preserve order list scroll ([#1341](https://github.com/Vettvangur/Ekom/issues/1341)) ([0eee9b9](https://github.com/Vettvangur/Ekom/commit/0eee9b9013ab8280de6cef38c92ce562355c1184))

<details>
<summary>2 changes in detail</summary>

* **manager:** keep the order list at its scroll position while the order details drawer opens and closes.
* **manager:** show Picking in orange, Picked in blue, Packed in purple and Partially Fulfilled in teal in the order table and order details. Unfulfilled stays gray.

</details>

## [1.4.30](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.29...Ekom-v1.4.30) (2026-12-13)


### Bug Fixes

* **core:** update Microsoft.Data.Sqlite to 8.0.34 for CVE-2025-6965 ([#1338](https://github.com/Vettvangur/Ekom/issues/1338)) ([d2fcf3c](https://github.com/Vettvangur/Ekom/commit/d2fcf3c83a33a24152d4b8b063184eff591058f8))

## [1.4.29](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.28...Ekom-v1.4.29) (2026-12-13)


### Bug Fixes

* **manager:** add **Open order** for Draft / Paid orders in Umbraco 17, 18 and 19. After a failed checkout, staff can accept the matching captured payment and continue fulfillment without replaying checkout. Active checkout locks and separate reconciliation holds still block the change. ([#1336](https://github.com/Vettvangur/Ekom/issues/1336)) ([101e011](https://github.com/Vettvangur/Ekom/commit/101e01164d8d359e4afbd0dcd4b89b5bd060e07a))

## [1.4.28](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.27...Ekom-v1.4.28) (2026-12-11)


### Bug Fixes

* **umbraco:** ensure Umbraco 19 search and backoffice compatibility ([#1334](https://github.com/Vettvangur/Ekom/issues/1334)) ([f992d7f](https://github.com/Vettvangur/Ekom/commit/f992d7f1ddb97e5aac9fd3c195cf4849bee27519))

<details>
<summary>3 changes in detail</summary>

* **backoffice:** restore required-field validation for language/store property wrappers on Umbraco 17/18/19. Publishing is blocked when every configured tab is empty, while a value in any tab satisfies the requirement.
* **umbraco 19:** index text from Ekom language/store property wrappers, including rich text. Clear cached U19 index documents and rebuild both content indexes after upgrading; see the U19 upgrade guide.
* **umbraco 19:** type-check shared backoffice sources against U19 dependencies during asset builds, forward search cancellation, and align Mailchimp Microsoft.Extensions dependencies.

</details>

## [1.4.27](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.26...Ekom-v1.4.27) (2026-12-10)


### Bug Fixes

* **orders:** reset a pending Draft checkout to Not Started when returning from the payment provider to an Incomplete basket. Persist the independent statuses during direct checkout cancellation writes while preserving payment history and financial statuses. ([#1331](https://github.com/Vettvangur/Ekom/issues/1331)) ([b4296ee](https://github.com/Vettvangur/Ekom/commit/b4296eeb12091d6c69e70151f6f7a6c80f4ce5ce))

## [1.4.26](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.25...Ekom-v1.4.26) (2026-12-10)


### Bug Fixes

* **orders:** run startup payment status repair only once ([#1329](https://github.com/Vettvangur/Ekom/issues/1329)) ([b45842a](https://github.com/Vettvangur/Ekom/commit/b45842aa903982cdc273b8d8808d0f82236ea640))

<details>
<summary>Details</summary>

* **orders:** distinguish Incomplete baskets (Draft / Not Started) from WaitingForPayment (Draft / Pending). Startup automatically repairs previously mapped incomplete orders without payment evidence once after importing legacy payments. A durable completion marker prevents repair scans on later startups; failed or interrupted runs retry. The status migration preview/apply remains available. Checkout attempts, payment records and active locks preserve Pending.

</details>

## [1.4.25](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.24...Ekom-v1.4.25) (2026-12-10)


### Bug Fixes

* **orders:** separate unstarted payments and repair drafts on startup ([#1327](https://github.com/Vettvangur/Ekom/issues/1327)) ([2de2dfd](https://github.com/Vettvangur/Ekom/commit/2de2dfd1b845fd9782bf1ff7854895dbaf3f9e78))

## [1.4.24](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.23...Ekom-v1.4.24) (2026-12-10)


### Bug Fixes

* build Umbraco 19 packages against 19.0.0 and resolve backoffice users on management API requests ([#1322](https://github.com/Vettvangur/Ekom/issues/1322)) ([5e58002](https://github.com/Vettvangur/Ekom/commit/5e580021125b9020d1b71cce10ade3e351ff8f72))

## [1.4.23](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.22...Ekom-v1.4.23) (2026-12-08)


### Performance Improvements

* **manager:** make SearchOrders totals and view counts fast on large stores ([#1318](https://github.com/Vettvangur/Ekom/issues/1318)) ([7eae26d](https://github.com/Vettvangur/Ekom/commit/7eae26daa2380283065e0289a988eac16c8c7c62))

<details>
<summary>2 changes in detail</summary>

* **manager:** make `SearchOrders` fast again on large stores on SQL Server. Its totals and view counts statement spent most of its time waiting on tempdb: it counted the distinct currencies beside the other totals and looked up an open review for every order of the period. The totals now tell one currency from several with a minimum and a maximum, and the count of orders that need review is its own statement, which starts from the open reviews. `OrderViewCounts` counts that view the same way. The counts and totals are unchanged.
* **manager:** make the status filters of the Orders, Customers and Analytics queries cheap for orders that have not been migrated to the three statuses. Each filter mapped the legacy status to a state in SQL before comparing it, which cost hundreds of string comparisons per order and per filter, and `SearchOrders` applies eight of them to every order of the period. They now compare the stored columns directly and select the same orders.

</details>

## [1.4.22](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.21...Ekom-v1.4.22) (2026-12-08)


### Performance Improvements

* **manager:** load customer insights separately and speed up Analytics and Orders queries ([#1314](https://github.com/Vettvangur/Ekom/issues/1314)) ([514cb1e](https://github.com/Vettvangur/Ekom/commit/514cb1e17c09bcf506148acf4e9fe686075ef62f))

<details>
<summary>5 changes in detail</summary>

* **manager:** stop a slow customer insights query from failing the whole Analytics view in Umbraco 13/17/18/19. The buyer figures and the weekday and hour counts are now loaded by their own request, `GET /ekom/manager/customerInsights`, beside the charts: the sales figures show as soon as they are ready, and if the insights fail they show an error with a retry instead of taking the charts down. `GET /ekom/manager/charts` no longer returns `customerInsights`. The insights are no longer polled.
* **manager:** stop Analytics ranking a store's whole order history to tell first purchases from repeat ones. It now reads the period's orders and looks up one earlier order per customer. On SQL Server the lookup uses a new index on the store and the customer's email or username, `IX_EkomOrders_StoreAlias_CustomerEmail` (or `...CustomerUsername`), created at startup, online where the edition allows it. Analytics falls back to copying the store's orders per request if it cannot be created. The lookup compares the saved email, so an order whose email was saved with a leading space, or in a different case on a case-sensitive database, is counted as a first purchase. See [Query cost](../docs/analytics.md#query-cost).
* **manager:** speed up the Orders view and a customer's page on large stores. `SearchOrders` takes `views` and returns the view counts with its totals, so the Orders view reads the orders once for both instead of calling `OrderViewCounts` separately. A new SQL Server index on the store and the creation date, `IX_EkomOrders_StoreAlias_CreateDate`, serves the totals, the view counts, the charts and a text search. A customer's page in the Customers view seeks to that customer with the store and email index. A text search converts the reference ID and customer ID to text only when the query consists of digits. `store-currencies` keeps each store's recorded currencies for five minutes.
* **manager:** send the order export as it is read, 500 orders at a time, instead of building the whole file in memory. The file is unchanged; the response no longer has a `Content-Length`.
* **manager:** remove `GET /ekom/manager/AllOrders` and `ManagerRepository.GetOrdersAsync`, which returned every order of the user's stores with its full content in one response. Nothing in Ekom called them. Use `SearchOrders`, or `ExportOrders` for a whole period.

</details>

## [1.4.21](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.20...Ekom-v1.4.21) (2026-12-08)


### Bug Fixes

* **backoffice:** resolve SKU product picker selections within the document's store in Umbraco 17/18/19, so the same SKU in separate IS/FI catalogs is retained. Preserve saved selections and display an error for missing or ambiguous products instead of silently removing them. ([#1312](https://github.com/Vettvangur/Ekom/issues/1312)) ([34feeed](https://github.com/Vettvangur/Ekom/commit/34feeed39936644746500c571998389f89a73a44))

## [1.4.20](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.19...Ekom-v1.4.20) (2026-12-08)


### Bug Fixes

* show full order numbers and restore slug generation and cache initialization ([#1310](https://github.com/Vettvangur/Ekom/issues/1310)) ([693c998](https://github.com/Vettvangur/Ekom/commit/693c99820eecfe79a0b0194a474c4072901574aa))

<details>
<summary>3 changes in detail</summary>

* **backoffice:** restore the Update Slug save action for products and categories in Umbraco 17/18/19. Checking it fills missing slug values from titles, normalizes existing slugs and resets the checkbox to false in the same save.
* **cache:** skip products with missing slugs during cache initialization instead of failing the rebuild; log the product ID, GUID and store alias.
* **manager:** show the full order number, including its prefix, in the Orders column in Umbraco 13/17/18/19. Fall back to the reference ID for orders without an order number.

</details>

## [1.4.19](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.18...Ekom-v1.4.19) (2026-12-08)


### Bug Fixes

* **manager:** stop the date range flickering on every render ([#1308](https://github.com/Vettvangur/Ekom/issues/1308)) ([94e8341](https://github.com/Vettvangur/Ekom/commit/94e8341eb018dc0da78b3061ee86c41ecfe853d9))

<details>
<summary>Details</summary>

* **manager:** stop the date range flickering in the Umbraco 17/18/19 manager. A view replaces its date range each time it renders, and since 1.4.18 a new date range stayed hidden until its stylesheet link had loaded, so it blinked on every refresh. Once the stylesheet has loaded, its rules are written inline in every later date range, so only the first one on a page waits for it.

</details>

## [1.4.18](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.17...Ekom-v1.4.18) (2026-12-07)


### Bug Fixes

* **manager:** keep a view hidden until its stylesheets apply ([6270c8a](https://github.com/Vettvangur/Ekom/commit/6270c8a03cfdcd26aa81ef4709bd3370b0c458b9))
* **manager:** leave cancelled orders out of All orders ([6270c8a](https://github.com/Vettvangur/Ekom/commit/6270c8a03cfdcd26aa81ef4709bd3370b0c458b9))
* **manager:** let a cancelled order be reopened ([6270c8a](https://github.com/Vettvangur/Ekom/commit/6270c8a03cfdcd26aa81ef4709bd3370b0c458b9))

<details>
<summary>3 changes in detail</summary>

* **manager:** let a cancelled order be reopened. The Order menu of a Cancelled order offered **Close order** and **Cancel order**, which both failed, and nothing that made it Open again. It now offers **Reopen order**, as a Closed order does: the order becomes Open with its payment and fulfillment unchanged, and it is not closed automatically. The `Reopen` action of the order status API accepts Cancelled orders too. Reopening does not restore stock, payments or anything else that cancelling did not change.
* **manager:** stop the flash of unstyled layout when a manager view opens. Orders, Analytics, Customers and Printing add their layout stylesheets with their own markup, so the content was painted for a few frames before the layout applied, also when the stylesheets came from cache. A view now stays hidden until the stylesheets it added have loaded or failed, for at most three seconds. Later renders, such as filter and status updates, are not hidden. Applies to Umbraco 17/18/19 and to the Printing view in Umbraco 13.
* **manager:** leave cancelled orders out of **All orders** in the Orders list, and out of its order count, order amount and average. They are listed, and counted, only when the Cancelled order status is asked for: a new **Cancelled** view in the Umbraco 17/18/19 manager, **Cancelled** or **All** in the Order status filter, or the Cancelled status in the Umbraco 13 manager. The filter's default is now named **Open and closed** instead of **Open, closed and cancelled**. The view counts, the CSV export and Analytics follow the same default, as Customers already did, also when only a payment or fulfillment status is filtered. **Needs review** still lists orders in every status.

</details>

## [1.4.17](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.16...Ekom-v1.4.17) (2026-12-04)


### Bug Fixes

* **analytics:** compare with the same calendar dates last year instead of shifting by the selected range length. Align chart, table and CSV comparisons by date, including leap years; February 29 falls back to February 28. ([#1300](https://github.com/Vettvangur/Ekom/issues/1300)) ([4edea96](https://github.com/Vettvangur/Ekom/commit/4edea9609d43e4fe13ca2f5f6e804202ba896a8d))

## [1.4.16](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.15...Ekom-v1.4.16) (2026-12-03)


### Bug Fixes

* **backoffice:** prevent Tiptap block updates from replacing the Ekom language/store wrapper in Umbraco 17/18/19, which could leave rich-text tabs empty after upgrading. ([#1298](https://github.com/Vettvangur/Ekom/issues/1298)) ([5f0fd9c](https://github.com/Vettvangur/Ekom/commit/5f0fd9c7b63c3a64a4f4ded37d482b06d873fad2))

## [1.4.15](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.14...Ekom-v1.4.15) (2026-12-02)


### Bug Fixes

* **payments:** wait briefly for concurrent callbacks completing the same payment attempt, then reuse completed checkout state instead of reporting a transient ownership conflict. Reconciliation requirements, cancellation and bounded timeout remain enforced. ([#1296](https://github.com/Vettvangur/Ekom/issues/1296)) ([fb2ef83](https://github.com/Vettvangur/Ekom/commit/fb2ef83ab2f4d8d5b0ece38098b8f9900f36488a))

## [1.4.14](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.13...Ekom-v1.4.14) (2026-12-01)


### Bug Fixes

* **import:** use a scoped `en-US` UI culture when background imports inherit an empty UI culture, preventing Umbraco localization warnings. Restore the caller's UI culture afterward; preserve existing UI cultures, product languages, numeric formatting, and process-wide defaults. Applies to Umbraco 13/17/18/19. ([#1292](https://github.com/Vettvangur/Ekom/issues/1292)) ([d83d3b7](https://github.com/Vettvangur/Ekom/commit/d83d3b73c4c898b77be81bb5bb0c84655763e183))

## [1.4.13](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.12...Ekom-v1.4.13) (2026-11-30)


### Bug Fixes

* **currency:** redesign the Ekom Currency editor ([#1287](https://github.com/Vettvangur/Ekom/issues/1287)) ([ecb0a66](https://github.com/Vettvangur/Ekom/commit/ecb0a667630fdb88074f5db8f22f0621d3985b75))

<details>
<summary>Details</summary>

* **backoffice:** redesign the Ekom Currency editor for Umbraco 13/17/18/19. Currencies are found by searching for a currency code, a country or a culture name instead of typing a culture and a format string, and each one is listed with its name, an example price, a decimals choice and controls to reorder or remove it. The first currency is marked as the default. The stored value is unchanged, and custom .NET format strings are kept and can still be edited.

</details>

## [1.4.12](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.11...Ekom-v1.4.12) (2026-11-30)


### Bug Fixes

* **urls:** use the store's Cultures to limit category and product URL languages, with relative URL fallbacks for cultures without hostnames. Empty Cultures falls back to the root node's domain cultures, then the default Umbraco language. Cultures is now required on new and existing store document types. ([#1283](https://github.com/Vettvangur/Ekom/issues/1283)) ([ab51072](https://github.com/Vettvangur/Ekom/commit/ab51072928de88b328c5a8532f5bbc87906d329f))

## [1.4.11](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.10...Ekom-v1.4.11) (2026-11-26)


### Bug Fixes

* **checkout:** accept the next Pay after a cancelled payment ([#1274](https://github.com/Vettvangur/Ekom/issues/1274)) ([4bc6deb](https://github.com/Vettvangur/Ekom/commit/4bc6deb03781d782799e03da225d968c1bee62f5))

## [1.4.10](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.9...Ekom-v1.4.10) (2026-11-26)


### Bug Fixes

* **properties:** read legacy toggle values in store and language properties ([#1269](https://github.com/Vettvangur/Ekom/issues/1269)) ([7927f43](https://github.com/Vettvangur/Ekom/commit/7927f4334ad14bc9f148a897495fac01e3b6c3f9))

## [1.4.9](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.8...Ekom-v1.4.9) (2026-11-24)


### Bug Fixes

* **checkout:** complete a paid order when only the customer details changed ([#1257](https://github.com/Vettvangur/Ekom/issues/1257)) ([e6656e2](https://github.com/Vettvangur/Ekom/commit/e6656e21867802b6e5be4c4668033c24dd75a0ea))

## [1.4.8](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.7...Ekom-v1.4.8) (2026-11-24)


### Bug Fixes

* **checkout:** replace an open payment attempt when the customer pays again ([#1253](https://github.com/Vettvangur/Ekom/issues/1253)) ([1aaa467](https://github.com/Vettvangur/Ekom/commit/1aaa467485f4472c48ff5e56363a5f642ddd6d4d))

## [1.4.7](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.6...Ekom-v1.4.7) (2026-11-24)


### Bug Fixes

* **checkout:** keep the order id in the payment return path ([#1249](https://github.com/Vettvangur/Ekom/issues/1249)) ([b852554](https://github.com/Vettvangur/Ekom/commit/b8525541a13e468f95664eb00afff1453588d037))

## [1.4.6](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.5...Ekom-v1.4.6) (2026-11-21)


### Bug Fixes

* **cache:** retry the startup cache build after any failure, not only after a content change. A database timeout while the caches were filled at startup left the store empty, with every request failing on `No store found in cache`, until the caches were rebuilt from the backoffice. A site with no Ekom root or store yet is not retried. ([#1245](https://github.com/Vettvangur/Ekom/issues/1245)) ([9289aeb](https://github.com/Vettvangur/Ekom/commit/9289aebd05555e21bc410abfff5c7f5c01adf412))

## [1.4.5](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.4...Ekom-v1.4.5) (2026-11-18)


### Bug Fixes

* **packaging:** prepare the Ekom packages for the Umbraco Marketplace ([#1240](https://github.com/Vettvangur/Ekom/issues/1240)) ([d531094](https://github.com/Vettvangur/Ekom/commit/d53109423f7d86b25345dea950fff144e7fa1be7))

## [1.4.4](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.3...Ekom-v1.4.4) (2026-11-18)


### Bug Fixes

* **checkout:** send the store's own currency to the payment provider ([#1236](https://github.com/Vettvangur/Ekom/issues/1236)) ([09299c4](https://github.com/Vettvangur/Ekom/commit/09299c453b43840f9289ab5813dfbbcfbe69684c))

## [1.4.3](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.2...Ekom-v1.4.3) (2026-11-18)


### Bug Fixes

* **checkout:** name the missing product when checkout is blocked ([#1230](https://github.com/Vettvangur/Ekom/issues/1230)) ([ac4f925](https://github.com/Vettvangur/Ekom/commit/ac4f9253f2116955bbf989afc13dfdc3a0ee6e8b))

## [1.4.2](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.1...Ekom-v1.4.2) (2026-11-18)


### Bug Fixes

* **checkout:** record how a payment cancel was triggered in the order log ([#1223](https://github.com/Vettvangur/Ekom/issues/1223)) ([864d8a8](https://github.com/Vettvangur/Ekom/commit/864d8a8fb4f323942434acc58b704f0dc124d784))

## [1.4.1](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.4.0...Ekom-v1.4.1) (2026-11-18)


### Bug Fixes

* checkout, import, stock and order fixes, and docs rewritten for Umbraco 17 and later ([#1221](https://github.com/Vettvangur/Ekom/issues/1221)) ([be2b627](https://github.com/Vettvangur/Ekom/commit/be2b627c3997febddb313faffced64d10c91a195))

## [1.4.0](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.3.5...Ekom-v1.4.0) (2026-11-17)


### ⚠ BREAKING CHANGES

* **orders:** BREAKING: each of an order's three statuses has its own change event: `OrderEvents.OrderStatusChangedAsync`, `PaymentStatusChangedAsync` and `FulfillmentStatusChangedAsync`. Each is raised every time its status changes, after the change is stored, whatever changed it (a manager action, a recorded payment, checkout completion, or the legacy status set in code), with the order and the status before and after. The manager's **Trigger status events** switch and `ChangeOrderSettings.FireEvents = false` keep a change quiet, as before. They replace `OrderStatusChanging`, `OrderStatusChanged` and their async variants, which reported the legacy order status; `OrderStatusEventArgs` and `ChangeOrderSettings.FireOnOrderStatusChangingEvent` are removed. A handler can no longer change the requested status or keep the customer's order reference. Move handlers to the new events and the statuses in `Ekom.Models.Orders`.

### Features

* **orders:** raise a clear event for each order, payment and fulfilment status change ([#1219](https://github.com/Vettvangur/Ekom/issues/1219)) ([f269ac8](https://github.com/Vettvangur/Ekom/commit/f269ac87d1d93207da932cd5ce4e1e38cca9e389))

## [1.3.5](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.3.4...Ekom-v1.3.5) (2026-11-17)


### Performance Improvements

* **manager:** make order and analytics polling cheap when nothing has changed ([#1217](https://github.com/Vettvangur/Ekom/issues/1217)) ([b2bb44c](https://github.com/Vettvangur/Ekom/commit/b2bb44ca975b2fe2d115913f9aa06ecedf84005d))

## [1.3.4](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.3.3...Ekom-v1.3.4) (2026-11-17)


### Performance Improvements

* **checkout:** cut database round trips on basket edits and stock completion ([#1214](https://github.com/Vettvangur/Ekom/issues/1214)) ([3d54c70](https://github.com/Vettvangur/Ekom/commit/3d54c70fbdea60fac0d79e5c6301f4d235a57063))

## [1.3.3](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.3.2...Ekom-v1.3.3) (2026-11-16)


### Bug Fixes

* **manager:** show stored customer values decoded in the Customers section ([#1209](https://github.com/Vettvangur/Ekom/issues/1209)) ([18d8a89](https://github.com/Vettvangur/Ekom/commit/18d8a8922ae65d866872cddd5e019ca4778c77ca))


### Performance Improvements

* **catalog:** compute price totals and parsed node values once per entity ([#1212](https://github.com/Vettvangur/Ekom/issues/1212)) ([fc9a7e4](https://github.com/Vettvangur/Ekom/commit/fc9a7e49450364b2cc6d833d7bc153e849cd9268))

## [1.3.2](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.3.1...Ekom-v1.3.2) (2026-11-16)


### Bug Fixes

* **manager:** show stored order values decoded in the order view ([#1207](https://github.com/Vettvangur/Ekom/issues/1207)) ([049dd65](https://github.com/Vettvangur/Ekom/commit/049dd654c25760624cfa1f605956db94caf2a2e1))

## [1.3.1](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.3.0...Ekom-v1.3.1) (2026-11-16)


### Bug Fixes

* **manager:** keep the status revision current after an order edit ([#1205](https://github.com/Vettvangur/Ekom/issues/1205)) ([e77c511](https://github.com/Vettvangur/Ekom/commit/e77c511b53db8dcf2ec4509f42dbbca799fa680a))

## [1.3.0](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.2.0...Ekom-v1.3.0) (2026-11-16)


### ⚠ BREAKING CHANGES

* **shipping:** the shipping framework is part of Ekom. The carrier contracts (`IShippingCarrier`, `IShippingFulfillmentCarrier`), checkout selection, the pickup-locations endpoint, shipment booking and the order's shipment actions were the `Ekom.Shipping`, `Ekom.Shipping.Core` and `Ekom.Shipping.U10`/`U17`/`U18` packages. Remove those packages; carrier packages (`Ekom.Shipping.Dropp`, `Ekom.Shipping.IcelandicPost`, `Ekom.Shipping.DhlExpress`, `Ekom.Shipping.DhlLocationFinder`) 1.0 reference Ekom. BREAKING for sites on the framework packages: types from the `Ekom.Shipping.Ekom` namespace are in `Ekom.Shipping`, `ShippingFulfillmentState` is `Ekom.Models.Shipments.ShipmentState`, and the site no longer calls `AddEkomShipping()`.

### Features

* **shipping:** record shipments on the order and own the shipping framework ([#1203](https://github.com/Vettvangur/Ekom/issues/1203)) ([157f2a6](https://github.com/Vettvangur/Ekom/commit/157f2a65e6abe3f0fa5d43c396b926238e6df8c9))

<details>
<summary>6 changes in detail</summary>

* **shipping:** Ekom now owns shipments. Every shipment of an order and what happened to it (booked, failed, retried, deleted, carrier progress, manual change) is recorded in the new `EkomOrderShipments` and `EkomOrderShipmentEvents` tables, created at startup. Tracking number, tracking link, carrier, service, pickup point, carrier status and dates are columns of their own instead of keys in the order's shipping custom data. `IOrderShipments` reads and records shipments, and `OrderEvents.ShipmentRecordedAsync` is raised for each event. See `docs/guides/shipping.md`.
* **shipping:** a shipment no longer rewrites the order's stored information on every step, and new shipments no longer write `customshippingShipment*` keys. A failed booking keeps its history when retried, and an order whose shipment was deleted at the carrier can be given a new one; the deleted shipment stays in the history.
* **shipping:** an order whose shipment is still on its shipping custom data has it copied to a shipment record the first time the order is opened in the manager or its shipment is read. The custom data is left as it is.
* **manager:** show the order's shipment in the Umbraco 17/18/19 order drawer from its shipment record: state, tracking number with a "Track at" link to the carrier, carrier, service, pickup point, carrier status, attempts and the reason a booking failed, the carrier's own details, and an expandable history of every event and every earlier shipment. Orders without a shipment record keep showing their shipping custom data.
* **manager:** set or correct a shipment's tracking number and tracking link from the Umbraco 17/18/19 order drawer. An order shipped with a courier Ekom does not book gets a shipment entered by hand. The change is recorded in the shipment history and the activity log with the user who made it.
* **manager:** find an order in the Orders search by a shipment's tracking number or the carrier's shipment ID.

</details>

## [1.2.0](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.1.6...Ekom-v1.2.0) (2026-11-16)


### ⚠ BREAKING CHANGES

* **payments:** BREAKING: Ekom no longer references the Ekom.Payments packages. `IPaymentProvider`, `PaymentSettings`, the provider registry and the Umbraco settings reader live in Ekom under the same `Ekom.Payments` namespace, and `IPaymentModule` lets an installed provider package register its services. Offline payments need Ekom alone; each online gateway is one `Ekom.Payments.<Provider>` package that the site references itself. Ekom.Payments 1.0 packages are not compatible. `Ekom.Payments.Events.SuccessAsync` no longer completes orders; follow payments with `OrderEvents.PaymentRecordedAsync`. See `docs/upgrading/payments.md`.

### Features

* **payments:** record payments on the order and own the provider contracts ([#1198](https://github.com/Vettvangur/Ekom/issues/1198)) ([963c8c0](https://github.com/Vettvangur/Ekom/commit/963c8c02be45d8ed2009ab0420fe3870e7068b4a))

<details>
<summary>12 changes in detail</summary>

* **payments:** Ekom now owns payments. Every payment attempt and what happened to it (requested, authorized, captured, failed, cancelled, voided, refunded, manual change, note) is recorded on its order in the new `EkomOrderPayments` and `EkomOrderPaymentTransactions` tables through `IOrderPayments`. The order's payment status is calculated from those records, so a provider's failure, authorization or refund now sets it. A late failure from an abandoned attempt does not downgrade a paid order, and a manual change is kept in the history and not undone by one. See `docs/guides/payments.md`.
* **payments:** a recorded capture or authorization completes the checkout of an order that is waiting for its payment. A repeated gateway callback is stored once and finishes a completion that did not run. An order completed by an authorization stays Authorized until the capture is recorded.
* **payments:** `CompleteCheckoutEventArgs.Payment` gives completion handlers the payment the order was paid with: provider, transaction ID, authorization code, card brand and masked number, payment method, the provider's own details and its response. The same payment is available from `Order.Instance.GetPaymentAsync(orderId)` and `IOrderPayments.GetCurrentPaymentAsync(orderId)`, so integrations such as ERP exports no longer read payment tables themselves.
* **payments:** flag a payment that does not match its order for review. A captured or authorized amount that differs from the order total, and a payment that arrives for a checkout that was changed before it arrived, each open an order review. The manager's **Needs review** view now also lists draft orders that have an open review, so a paid order whose checkout did not complete is seen.
* **manager:** make it clear where draft orders are in the Umbraco 17/18/19 Orders list. A **Drafts** view lists unfinished checkouts, and the Order status filter now starts on **Open, closed and cancelled** instead of **Any**, with **All** (drafts included) as a choice. The **All** view is renamed **All orders**. What each view lists is unchanged.
* **manager:** save the order's status from the Umbraco 17/18/19 order drawer as soon as an option is chosen in the Order, Payment or Fulfillment menu. The separate Save button is removed, and the **Trigger status events** switch moves into each menu, as in the Orders table.
* **manager:** record the signed-in backoffice user on status changes made from the Umbraco 17/18/19 order drawer. The activity entry had an empty user name, because the request identity of a token-authenticated backoffice carries none.
* **manager:** find an order in the Orders search by a payment gateway's transaction ID or by the payment id of one of its payment attempts.
* **manager:** add payment columns to the Orders CSV export, after the existing columns: payment status, provider, provider type, transaction ID, authorization code, card type, masked card number, payment method and captured date. They are loaded for all exported orders together.
* **payments:** payments made with Ekom.Payments 1.0 and earlier are copied onto their orders as payment history by a background job after startup. Only history is added, the old tables are left as they are, and payments without an order in the database are logged and left in place.
* **manager:** show the order's payment in the Umbraco 17/18/19 order drawer: provider, status, transaction ID, authorized and captured times, amount, authorization code, card and the provider's own details, with an expandable list of every payment attempt and of manual status changes. Loaded with the order drawer; also available from `GET /ekom/manager/orderPayments/{orderId}`.
* **logging:** payment log lines and activity entries lead with the order number and order id; the payment attempt's id is named `PaymentId`. `PaymentLog.BeginScope` gives providers the same fields.

</details>

## [1.1.6](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.1.5...Ekom-v1.1.6) (2026-11-12)


### Bug Fixes

* **payments:** reference Ekom.Payments 1.0.0 and use Ekom.Payments.U19 on Umbraco 19 ([#1195](https://github.com/Vettvangur/Ekom/issues/1195)) ([958b96c](https://github.com/Vettvangur/Ekom/commit/958b96cbf99274b9c8dd233c45f6bf77b32faaeb))

## [1.1.5](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.1.4...Ekom-v1.1.5) (2026-11-12)


### Bug Fixes

* **catalog:** redesign the catalog collection view and list linked products ([#1185](https://github.com/Vettvangur/Ekom/issues/1185)) ([5f0fcfe](https://github.com/Vettvangur/Ekom/commit/5f0fcfeaf64b2c4491c40d5473510b4234b01bfc))

<details>
<summary>Details</summary>

* **catalog:** redesign the Umbraco 17/18/19 Catalog collection view: light and dark tokens that follow the backoffice theme, status filter chips with counts, subcategory health, variant counts, stock levels, discounted prices and Umbraco's standard actions menu on each card. A category also lists products connected to it through their categories picker, marked **Linked**. Counts, filters and sorting are answered from narrow database rows, and content is loaded only for the visible page. New installs give the Category document type a collection with Catalog as its first layout and Umbraco's table as the second; existing installs are not changed.

</details>

## [1.1.4](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.1.3...Ekom-v1.1.4) (2026-11-12)


### Bug Fixes

* **install:** fix first-time installs that stopped before creating the Ekom root, Catalog and store nodes. The price save handler read Ekom's configuration while the installer was saving its first nodes, before Ekom had started, and the error ended the install on every startup. ([#1192](https://github.com/Vettvangur/Ekom/issues/1192)) ([eb55804](https://github.com/Vettvangur/Ekom/commit/eb5580476952d00a1cfe4856e0dc3496b6a24a27))

## [1.1.3](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.1.2...Ekom-v1.1.3) (2026-11-12)


### Bug Fixes

* **upgrade:** repair Ekom data types on sites upgraded from Umbraco 13 ([#1190](https://github.com/Vettvangur/Ekom/issues/1190)) ([4009750](https://github.com/Vettvangur/Ekom/commit/400975058472cb36219b4211fb3336c7e0298016))

<details>
<summary>Details</summary>

* **upgrade:** repair Ekom data types on sites upgraded from Umbraco 13. Every data type that uses an Ekom property editor now gets its editor UI on startup, matched on the editor instead of a fixed list of names, so Coupon, Range, Metafield, Metavalue, SKU Product Picker and renamed or site-created data types are covered. The Ekom Catalog, Product, Category and Variant Group pickers that still carry an XPath start node or an alias filter are moved to a dynamic root and a key-based filter.

</details>

## [1.1.2](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.1.1...Ekom-v1.1.2) (2026-11-12)


### Bug Fixes

* **orders:** exclude linked-group parents from order-line merging by checking child-to-parent references, keeping standalone additions separate even when the parent link is empty. ([#1187](https://github.com/Vettvangur/Ekom/issues/1187)) ([caeb097](https://github.com/Vettvangur/Ekom/commit/caeb09799f1e2a2f5b7828d42b837c2ed3f58014))

## [1.1.1](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.1.0...Ekom-v1.1.1) (2026-11-12)


### Bug Fixes

* **orders:** match the parent link when adding order lines, so standalone products do not merge into linked child lines with the same product or variant. ([#1181](https://github.com/Vettvangur/Ekom/issues/1181)) ([def6e50](https://github.com/Vettvangur/Ekom/commit/def6e50f3eee392e965a5d18873645446c32c2d0))

## [1.1.0](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.0.9...Ekom-v1.1.0) (2026-11-12)


### Features

* **u19:** add Umbraco 19 support ([#1170](https://github.com/Vettvangur/Ekom/issues/1170)) ([e724838](https://github.com/Vettvangur/Ekom/commit/e7248384f9161973955e5766bf7be8bea9e9711d))

## [1.0.9](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.0.8...Ekom-v1.0.9) (2026-11-12)


### Performance Improvements

* **manager:** faster Customers list, linkable orders and customers, store dropdown and filter count ([#1167](https://github.com/Vettvangur/Ekom/issues/1167)) ([fa3756d](https://github.com/Vettvangur/Ekom/commit/fa3756d21b908a0efa2dcecad66a39b79cd6d3dc))

## [1.0.8](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.0.7...Ekom-v1.0.8) (2026-11-12)


### Bug Fixes

* **manager:** page the Orders table with the Left and Right arrow keys ([edd5234](https://github.com/Vettvangur/Ekom/commit/edd5234f551465d89c3a1be3aa7d92eeb26d0429))
* **manager:** remove the Items column from the Orders table ([edd5234](https://github.com/Vettvangur/Ekom/commit/edd5234f551465d89c3a1be3aa7d92eeb26d0429))

<details>
<summary>2 changes in detail</summary>

* **manager:** remove the Items column from the Umbraco 17/18 Orders table. The list query no longer parses `OrderInfo` to total line quantities, and `OrderData.ItemQuantity` is removed.
* **manager:** page the Umbraco 17/18 Orders table with the Left and Right arrow keys. The keys are ignored while typing, loading, using a menu or viewing an overlay; in the order drawer they still move between orders.

</details>

## [1.0.7](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.0.6...Ekom-v1.0.7) (2026-11-11)


### Performance Improvements

* **manager:** open the order drawer with one request and look up the user once per request ([#1163](https://github.com/Vettvangur/Ekom/issues/1163)) ([954cf6e](https://github.com/Vettvangur/Ekom/commit/954cf6e379b22edc96c2ab0fb156db7eb04335f0))

<details>
<summary>2 changes in detail</summary>

* **manager:** open the order drawer with one request instead of six. A new `OrderDrawer` endpoint returns the order with its activity, actions, checkout lock, gift-card recovery and reviews after a single access check and order load; a section that fails to load is reported on its own and no longer hides the order.
* **manager:** look up the signed-in backoffice user once per request instead of on every permission check. Each Manager request made two to four identical user queries before doing any work.

</details>

## [1.0.6](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.0.5...Ekom-v1.0.6) (2026-11-11)


### Performance Improvements

* **database:** add indexes for lookups that scanned their table: coupons by code, by discount and code, and by key, and payment attempts and stock reservations by order. A migration adds them to existing databases; a table that cannot take one is logged and skipped. ([#1161](https://github.com/Vettvangur/Ekom/issues/1161)) ([a73bbec](https://github.com/Vettvangur/Ekom/commit/a73bbec57f02ce5ccebb8958cb8c9f9ec1be6060))

## [1.0.5](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.0.4...Ekom-v1.0.5) (2026-11-11)


### Performance Improvements

* **manager:** faster Customers list, store-culture dates and order drawer details ([#1159](https://github.com/Vettvangur/Ekom/issues/1159)) ([705b273](https://github.com/Vettvangur/Ekom/commit/705b273f5d99ca48d999014ef34d8e4b98e44e97))

<details>
<summary>7 changes in detail</summary>

* **manager:** show an "Esc close" hint beside the close button of the order and customer drawers.
* **manager:** link the customer on an order to their record: the name and an "Open customer" link in the order drawer open that customer in Customers.
* **manager:** format dates in Orders, Analytics, Customers, Printing and the date range picker as the culture configured on the selected store writes them, instead of the browser's locale. The patterns and month and day names come from the server because browsers lack some cultures.
* **manager:** restore details from the previous order view in the order drawer: shipping custom fields, VAT per order line, the variant SKU and the gift-card eligible total. Remove the copy button next to Paid date.
* **manager:** make the Customers list fast on large stores: the matching customers are worked out once per search, and names, contact details and spend are looked up only for the customers on the page instead of for every customer in the store.
* **manager:** open the customer drawer on a loader, like the order drawer.
* **manager:** show a dash in the order Payment summary when there is no discount code, and no minus sign on a zero discount.

</details>

## [1.0.4](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.0.3...Ekom-v1.0.4) (2026-11-11)


### Bug Fixes

* **manager:** open the order drawer on a loader and show the order once everything in it has loaded, instead of flashing gift-card recovery, checkout lock and action states as each request returns. ([#1157](https://github.com/Vettvangur/Ekom/issues/1157)) ([0608a95](https://github.com/Vettvangur/Ekom/commit/0608a95dbb12533b4cd875667849b3ac3bca143c))

## [1.0.3](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.0.2...Ekom-v1.0.3) (2026-11-11)


### Bug Fixes

* **manager:** SQL Server view counts, Analytics currency format and loading states ([#1155](https://github.com/Vettvangur/Ekom/issues/1155)) ([59b295a](https://github.com/Vettvangur/Ekom/commit/59b295a40bc4dccc85931b98836c33457b97fd93))

<details>
<summary>4 changes in detail</summary>

* **manager:** fix the Orders view counts failing on SQL Server ("Cannot perform an aggregate function on an expression containing an aggregate or a subquery"), which left the view tabs without counts in 1.0.2.
* **manager:** show the design's loading states in Orders, Analytics and Customers: shimmering placeholder rows and cards with a "Loading ... for ..." status line, in place of the plain loading text and spinners.
* **manager:** keep the page background behind the Customers list on wide screens after scrolling past the first screen.
* **manager:** format Analytics amounts as the culture configured on the store defines each currency, matching Orders (for example `24.774.950 kr.` instead of `ISK 24,774,950`). The format comes from the server because browsers lack number formats for some cultures, Icelandic among them.

</details>

## [1.0.2](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.0.1...Ekom-v1.0.2) (2026-11-11)


### Bug Fixes

* **manager:** stop Orders and Customers timing out on large stores ([#1153](https://github.com/Vettvangur/Ekom/issues/1153)) ([294fae4](https://github.com/Vettvangur/Ekom/commit/294fae45051a43aae808b888e8b73c0c7fc156c4))

<details>
<summary>2 changes in detail</summary>

* **manager:** read a store's order history once per Customers search instead of rescanning the orders table for every query, fixing slow or timed-out customer lists.
* **manager:** load the Orders view counts in one request and one database scan instead of running a full order search for every view, on each load and each polling refresh. Fixes slow or timed-out order lists on stores with many orders.

</details>

## [1.0.1](https://github.com/Vettvangur/Ekom/compare/Ekom-v1.0.0...Ekom-v1.0.1) (2026-11-11)


### Bug Fixes

* **release:** prepare 1.0.1 for the new manager and status migration because NuGet 1.0.0 is occupied by older unlisted packages. Validate package source commits before publishing and reject conflicting versions. ([#1151](https://github.com/Vettvangur/Ekom/issues/1151)) ([85bec85](https://github.com/Vettvangur/Ekom/commit/85bec8543e66acc82aa427efa9e2a49f1153e788))

## [1.0.0](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.378...Ekom-v1.0.0) (2026-11-11)


### Features

* prepare Ekom 1.0.0 with new manager and status migration ([#1148](https://github.com/Vettvangur/Ekom/issues/1148)) ([fef3419](https://github.com/Vettvangur/Ekom/commit/fef34190fce84f274666654478b5fa5688ad1c4c))

<details>
<summary>55 changes in detail</summary>

* **manager:** show the installed Ekom version when hovering over the Ekom logo.
* **manager:** preserve review drafts and cursor position during background refreshes; report a conflict when a note targets an alert that another user has already resolved.
* **manager:** display order-review badges, filtered orders and review dialogs with activity notes and resolution in Umbraco 17 and 18.
* **orders:** add order reviews and checkout failure alerts, including exhausted-coupon alerts without decrementing coupons below zero.
* **orders:** migrate legacy Cancelled orders with Pending / Unfulfilled defaults, preserve recorded status evidence, and flag conflicts for review while skipping active payments.
* **manager:** add Orders-style polling to Analytics with interval selection, a green spinning icon and refresh pulse; keep existing data visible during background updates.
* **orders:** migrate inactive WaitingForPayment orders to Draft / Pending / Unfulfilled while retaining checkout locks and active payment-attempt safeguards.
* **orders:** map legacy Closed orders to Closed / Paid / Fulfilled in projections, filters and migration. ReadyForPickup remains Packed and WaitingForPayment remains Draft / Pending / Unfulfilled.
* **orders:** map legacy OfflinePayment orders to Open / Paid / Unfulfilled, including status filters and migration; preserve explicit new statuses and payment records.
* **manager:** align the payment card with the reference design using descriptive total rows, payment status and gift-card details.
* **manager:** match the shipment design with shipment and method cards, a compact delivery address and collapsible provider data with copy controls.
* **manager:** fix order printing with text-only product rows, compact side-by-side addresses and the new order, payment and fulfillment statuses.
* **manager:** show the order ID in the order detail heading with a copy-to-clipboard button.
* **manager:** manually update non-refund payment statuses from the table and order detail menus, retaining revision checks, checkout locks, activity logging and Paid/Fulfilled auto-close. These changes do not execute provider operations or alter payment amounts.
* **manager:** use new order states for customers, including Open and Closed orders with Pending payment; keep draft orders opt-in and customer counts, spend, exports, history and analytics consistent.
* **manager:** align customer search, segment, sort and export controls along the bottom of the toolbar fields.
* **manager:** save fulfillment from order details without a second native browser confirmation, matching inline fulfillment updates.
* **manager:** dismiss table and order-detail fulfillment menus with Escape or an outside click; Escape returns focus to the control without closing the order.
* **manager:** allow manual correction to any fulfillment status on Open orders, including Unfulfilled; replacing a fulfillment summary clears previous fulfilled quantities. Closed orders still require reopening.
* **manager:** refresh cached Orders layout styles and position fulfillment menus above the row when space below is limited.
* **manager:** update fulfillment directly from the order table using colored options and a per-update status-events checkbox; refresh counts after saves and conflicts.
* **manager:** style order numbers as green links without filled hover backgrounds or redundant status tooltips.
* **manager:** add reference-style hover and keyboard help for Trigger status events.
* **manager:** support arrow-key previous/next order navigation without interrupting editors, status selection, or unsaved fulfillment changes.
* **manager:** align order detail controls with the design: previous/next navigation within the current result page, colored status menus, lifecycle header badge, and a print icon beside provider actions.
* **manager:** briefly pulse the polling control border after a successful refresh, including when order data is unchanged.
* **manager:** indicate active order polling with a green spinning reload icon, respecting reduced-motion preferences.
* **manager:** exclude drafts from All orders and unspecified order-status filters; include drafts only when explicitly selected, with consistent counts, totals, charts, and exports, including legacy incomplete orders.
* **manager:** improve Analytics card spacing, chart legend separation, product-table spacing, and weekday/hour chart proportions in light and dark themes.
* **manager:** restore Orders polling intervals and reference toolbar icons; refresh quietly without disrupting editing or redrawing unchanged results.
* **manager:** add the shared store/currency picker to Printing, scope jobs and stations to the selection, and align the full-width order search with the print-job filters.
* **manager:** remove the redundant Printing heading above the page description.
* **manager:** simplify the new/returning purchases card and highlight weekday/hour bars with exact-count tooltips on hover or keyboard focus.
* **manager:** remove the VAT text beneath product SKU and variant details in the modern order-line table.
* **manager:** show Tracking and Consent details directly in their dedicated order tab without extra expand/collapse controls.
* **manager:** use text-color hover feedback on order detail tabs, preserving the active underline without a filled box.
* **manager:** match editor field sizing to the HTML, add subtle hover/focus feedback, preserve drawer scroll, and avoid intermediate activity/action redraws during status saves.
* **manager:** prevent stylesheet flashes during filter and status updates, retain results while loading, align customer-history checkboxes, and keep printing confirmations compact.
* **manager:** keep status-filter checkboxes inline with their labels instead of inheriting stacked toolbar styles.
* **manager:** use the HTML's darker page, surface, border and accent palette when Umbraco Dark is selected; keep Light and High Contrast themes independent.
* **manager:** match the Analytics comparison toggle and icon-only refresh control to the HTML, aligned below the filters above the summary cards.
* **manager:** align Analytics, Customers and Printing typography and spacing with the HTML reference, use the bundled font in Printing, and inset native select arrows across the modern manager.
* **manager:** correct store/currency picker scale and order-row font sizes, weights and line heights to match the HTML typography in Umbraco 17/18.
* **manager:** add the grouped store/currency selector for Umbraco 17/18; scope orders, exports, analytics, products and customer history by recorded currency, including legacy culture-name currency values.
* **manager:** match order-line headings, thumbnails, item counts and discount columns to the HTML; contain wide tables and correct Printing action contrast in Umbraco 17 dark mode.
* **manager:** align grouped filters and compact CSV export dialogs with the HTML design; keep the two-month datepicker within the viewport and reset its position on mobile resize.
* **manager:** match order activity tables, tracking/consent cards and editing dialogs to the HTML design; keep dialog actions visible while long forms scroll, with Umbraco light/dark styling.
* **manager:** align Customers cards, avatars and detail sidebar, Orders drawer spacing, and Printing typography and controls with the supplied HTML; improve themed product-link contrast.
* **orders:** verify status backfill against isolated sample copies; align preview with configured auto-close, skip unknown and unsettled payment records, and fix .NET 10 store filtering.
* **manager:** match analytics area and hourly graphs to the supplied HTML, with compact date labels and live Umbraco theme redraw.
* **orders:** add independent order/payment/fulfillment statuses, evidence-aware legacy mappings, additive persistence, guarded transitions, configurable automatic closing, explicit reopening and a paginated migration API. Refund execution remains deferred.
* **manager:** use the supplied HTML design for the Umbraco 17/18 Orders list and three-tab detail drawer, with extracted assets and scoped light/dark theme styles. Retain editing, printing, plugin actions and checkout recovery. Extend the shared HTML-based layout to Analytics, Customers and Printing, with themed charts, customer segments and permission-aware queue controls.
* **printing:** use themed confirmation dialogs instead of native prompts and improve dark-theme status contrast. Enable explicit-capture printing in the U17/U18 samples with a placeholder station credential.
* **manager:** remove duplicate Umbraco navigation from the U17/U18 manager, populate item totals from saved line quantities, and display canonical order/payment/fulfillment badges in customer history.
* **manager:** match the exported date-range calendar and dropdown controls, package its fonts locally, improve host-theme contrast, correct initial section links and mixed-currency totals, and avoid exposing HTML error pages. Make SQLite status schema initialization repeatable.

</details>

## [0.2.378](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.377...Ekom-v0.2.378) (2026-11-11)


### Bug Fixes

* **properties:** normalize legacy rich text on content save ([#1146](https://github.com/Vettvangur/Ekom/issues/1146)) ([ad8e5e5](https://github.com/Vettvangur/Ekom/commit/ad8e5e570ff91825d200ab712271a0e2b232b717))

<details>
<summary>3 changes in detail</summary>

* **properties:** normalize unwrapped store rich text in the Umbraco 17/18 content save handler, preserving HTML and blocks without marking the editor changed on opening.
* **properties:** use unwrapped rich text as the default for store-based properties; preserve defaults for other stores when saving an override.
* **properties:** read serialized rich-text values as HTML and load legacy HTML/serialized rich text in the Umbraco 17/18 Ekom property editor, preserving block data.

</details>

## [0.2.377](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.376...Ekom-v0.2.377) (2026-11-11)


### Bug Fixes

* **orders:** keep one lock per order and reuse the loaded row in cart edits ([#1143](https://github.com/Vettvangur/Ekom/issues/1143)) ([3f5ddb6](https://github.com/Vettvangur/Ekom/commit/3f5ddb6d29fc7252acda5a28213c098d58869c4f))

## [0.2.376](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.375...Ekom-v0.2.376) (2026-11-10)


### Performance Improvements

* **import:** reduce CPU and database load in catalog imports ([#1141](https://github.com/Vettvangur/Ekom/issues/1141)) ([98d2989](https://github.com/Vettvangur/Ekom/commit/98d2989ba4e1eff529584c83bbfa208a93602133))

## [0.2.375](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.374...Ekom-v0.2.375) (2026-11-10)


### Features

* **orders:** add persistent order reviews, optional resolution comments, store-authorized manager endpoints, and indexed needs-review order filtering without UI changes. Automatically flag checkout completion failures and exhausted coupons for review. ([#1139](https://github.com/Vettvangur/Ekom/issues/1139)) ([81d8537](https://github.com/Vettvangur/Ekom/commit/81d85371d8526e8ecde11b88d174b0a96e11926a))

## [0.2.374](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.373...Ekom-v0.2.374) (2026-11-10)


### Bug Fixes

* **security:** limit request size and order fields on public routes ([#1137](https://github.com/Vettvangur/Ekom/issues/1137)) ([055d5bf](https://github.com/Vettvangur/Ekom/commit/055d5bf0f29a6556d47d6f67bcf7611b1ec20c62))

## [0.2.373](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.372...Ekom-v0.2.373) (2026-11-10)


### Bug Fixes

* **security:** harden gift cards, rate limits, search input and coupon use ([#1135](https://github.com/Vettvangur/Ekom/issues/1135)) ([5279f3e](https://github.com/Vettvangur/Ekom/commit/5279f3ecf50d461c835f4a6540a2edd394d6768d))

## [0.2.372](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.371...Ekom-v0.2.372) (2026-11-10)


### Performance Improvements

* faster cache build, product responses and metafields ([#1133](https://github.com/Vettvangur/Ekom/issues/1133)) ([ce7a189](https://github.com/Vettvangur/Ekom/commit/ce7a1892b1142cf8bb88b91d7a720c43b426d5f6))

## [0.2.371](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.370...Ekom-v0.2.371) (2026-11-09)


### Bug Fixes

* **cache:** build replacement caches and indexes in isolation, retaining the live cache on failure; reject empty stores and concurrent-update conflicts, and report manual rebuild failures to the backoffice. ([#1131](https://github.com/Vettvangur/Ekom/issues/1131)) ([5999d14](https://github.com/Vettvangur/Ekom/commit/5999d14131801047adfe6113ef56400ad7a74222))

## [0.2.370](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.369...Ekom-v0.2.370) (2026-11-09)


### Features

* add optional database price storage ([#1128](https://github.com/Vettvangur/Ekom/issues/1128)) ([98525c8](https://github.com/Vettvangur/Ekom/commit/98525c8e922bc949d4b158230a729c9439733930))

<details>
<summary>12 changes in detail</summary>

* **prices:** add repeatable node-to-table migration for published prices without an ERP, preserving existing overrides and supporting legacy price formats.
* **imports:** write imported product and variant prices to `EkomPrice` before content change detection when database prices are enabled; exclude prices from default content hashes so price-only changes do not save or publish nodes.
* **prices:** add opt-in `Ekom:UseDatabasePrices` storage in `EkomPrice`, direct ERP price updates, and database-aware price editors for Umbraco 13, 17, and 18. Node storage remains the default.
* **prices:** enlist document price edits in the content-save transaction to avoid SQLite lock waits; refresh the cache and notify subscribers only after commit.
* **prices:** use scoped security services during content saving and log price-save failures as well as showing the editor notification.
* **prices:** save datatype edits with the document, like stock, instead of writing live prices from individual fields.
* **prices:** read all cache-refresh chunks in one serializable transaction to prevent mixed versions during concurrent writes.
* **prices:** keep concurrent price calculations consistent, refresh caches asynchronously, and drain Algolia price backlogs without per-batch delays.
* **prices:** use a startup-filled shared cache for all price reads and refresh committed changes without per-request SQL queries.
* **prices:** block saves after document identity is cleared, batch catalog price reads, add scoped background snapshots, and defer/coalesce Algolia price refreshes.
* **prices:** reset editor state across documents, restore draft variant access without publish permission, validate forms before live price writes, and filter variant price baselines by store access.
* **prices:** enforce node/store permissions, commit validated import prices before publication, prevent stale variant edits from overwriting ERP changes, bound price caches, notify subscribers and Algolia after commit, and support removing/exporting overrides.

</details>

## [0.2.369](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.368...Ekom-v0.2.369) (2026-11-09)


### Bug Fixes

* **customers:** show a loading indicator while fetching customers instead of briefly showing an empty result. ([#1126](https://github.com/Vettvangur/Ekom/issues/1126)) ([62268d2](https://github.com/Vettvangur/Ekom/commit/62268d2a79a4d8b9804ad65544309d26d3bbffd1))

## [0.2.368](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.367...Ekom-v0.2.368) (2026-11-09)


### Bug Fixes

* version backoffice assets and preserve analytics date presets ([#1124](https://github.com/Vettvangur/Ekom/issues/1124)) ([2591793](https://github.com/Vettvangur/Ekom/commit/2591793e1a3cfa02f82164fd8454d4b2030f4e46))

<details>
<summary>2 changes in detail</summary>

* **analytics:** retain the selected date preset across redraws and recognize preset ranges shared from Orders and Customers.
* **web:** version Umbraco 17/18 asset URLs by package release, including manifests and shared chunks, to prevent stale CDN registrations.

</details>

## [0.2.367](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.366...Ekom-v0.2.367) (2026-11-09)


### Features

* add customer analytics and improve modal dismissal ([#1122](https://github.com/Vettvangur/Ekom/issues/1122)) ([f5df594](https://github.com/Vettvangur/Ekom/commit/f5df5946d07b88c164b6ba211b59c43b558fd517))

<details>
<summary>2 changes in detail</summary>

* **manager:** add unique buyers, first/repeat purchase breakdowns, returning customer rate and weekday/hour charts to Analytics using ordinary EkomOrders columns.
* **manager:** use explicit case-insensitive customer substring searches and allow Escape/backdrop dismissal of customer details and printer previews.

</details>

## [0.2.366](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.365...Ekom-v0.2.366) (2026-11-09)


### Bug Fixes

* **manager:** fix customer search inside backoffice forms and align Analytics with the Customers gray background, white cards, spacing and table styling. ([#1117](https://github.com/Vettvangur/Ekom/issues/1117)) ([d396771](https://github.com/Vettvangur/Ekom/commit/d396771691c66679c020ad6c53d1c9836230657b))

## [0.2.365](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.364...Ekom-v0.2.365) (2026-11-08)


### Features

* improve Analytics and fix Customers view loading ([#1115](https://github.com/Vettvangur/Ekom/issues/1115)) ([9b9d028](https://github.com/Vettvangur/Ekom/commit/9b9d02852fec522afad61758e6d6d1f3e02e4ef1))

<details>
<summary>2 changes in detail</summary>

* **manager:** add Analytics summary cards, period comparisons, calendar grouping, table/CSV views and order drill-through; align plotted dates with Orders, include empty days, prevent stale responses and load product details on demand.
* **manager:** export the Customers view constructor required by the Umbraco 17/18 extension loader so the Customers tab opens correctly.

</details>

## [0.2.364](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.363...Ekom-v0.2.364) (2026-11-08)


### Features

* **manager:** add Customers between Orders and Analytics in Umbraco 13/17/18, with shared store/date filters, configurable email/username grouping, lifetime and retention metrics, missing-identifier counts, CSV export, and customer order details. List queries avoid OrderInfo; customer details expose a labelled order snapshot. ([#1113](https://github.com/Vettvangur/Ekom/issues/1113)) ([8ebd5db](https://github.com/Vettvangur/Ekom/commit/8ebd5db3c39962e935927780abf83202d9d1ed8b))

## [0.2.363](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.362...Ekom-v0.2.363) (2026-11-08)


### Bug Fixes

* **manager:** format order custom-data keys as readable labels and render lazy-loaded product pictures with 56px/112px image widths and WebP output with white padding, while preserving other image query parameters. ([#1110](https://github.com/Vettvangur/Ekom/issues/1110)) ([17877a9](https://github.com/Vettvangur/Ekom/commit/17877a9f514d47591e0b52b3076510f8c4051a99))

## [0.2.362](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.361...Ekom-v0.2.362) (2026-11-08)


### Bug Fixes

* preserve manager product links across visibility filters and cultures ([#1108](https://github.com/Vettvangur/Ekom/issues/1108)) ([3252573](https://github.com/Vettvangur/Ekom/commit/325257359b547d6a30931165f500be70a99ced40))

<details>
<summary>2 changes in detail</summary>

* **manager:** serialize order details under the saved store culture so product URLs do not depend on the backoffice user culture; restore the request culture afterwards.
* **manager:** preserve historical order product links when storefront visibility filters exclude a product; normal catalog filtering is unchanged.

</details>

## [0.2.361](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.360...Ekom-v0.2.361) (2026-11-08)


### Bug Fixes

* **manager:** show variant or product thumbnails beside linked order-line titles, with a placeholder for missing or unavailable images, in Umbraco 13/17/18. ([#1106](https://github.com/Vettvangur/Ekom/issues/1106)) ([46c437e](https://github.com/Vettvangur/Ekom/commit/46c437e54e241c7edfecf3d10bd55a765d94a46b))

## [0.2.360](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.359...Ekom-v0.2.360) (2026-11-06)


### Features

* **printer:** add durable explicit capture with exclusive trigger modes ([#1101](https://github.com/Vettvangur/Ekom/issues/1101)) ([c818651](https://github.com/Vettvangur/Ekom/commit/c818651d6d4d545b8b5f2eaeec17c3644f9cbae0))

## [0.2.359](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.358...Ekom-v0.2.359) (2026-11-06)


### Bug Fixes

* **order:** validate customer emails and the 200-character customer name/email storage limits before changing the order; return HTTP 400 without error logs or submitted values, including names composed from first and last name. ([#1099](https://github.com/Vettvangur/Ekom/issues/1099)) ([2e7cbdc](https://github.com/Vettvangur/Ekom/commit/2e7cbdc80a5fedb5a653fb95f79bf6ee98434d14))

## [0.2.358](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.357...Ekom-v0.2.358) (2026-11-06)


### Features

* **printer:** resolve uncertain jobs and clarify connection diagnostics ([#1095](https://github.com/Vettvangur/Ekom/issues/1095)) ([ba8ba9a](https://github.com/Vettvangur/Ekom/commit/ba8ba9a951a51a85fff8a7c68113912ff4f87dfb))

## [0.2.357](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.356...Ekom-v0.2.357) (2026-11-06)


### Bug Fixes

* **printer:** label queued submissions as submitted to printer ([#1093](https://github.com/Vettvangur/Ekom/issues/1093)) ([1633a07](https://github.com/Vettvangur/Ekom/commit/1633a07f05719c36e74715b04e9f65506a74a3ca))

<details>
<summary>2 changes in detail</summary>

* Improve Printing manager layout, status contrast, attention filtering, station health cards and responsive controls.
* Rename the Printing status to "Submitted to printer" while retaining the print-queue explanation.

</details>

## [0.2.356](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.355...Ekom-v0.2.356) (2026-11-06)


### Bug Fixes

* **checkout:** Route rejected checkout return URLs to the configured local provider error page when available, before starting payment. ([59ec96b](https://github.com/Vettvangur/Ekom/commit/59ec96b49c228a2451c40a6c94af0e156141ccbe))

## [0.2.355](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.354...Ekom-v0.2.355) (2026-11-06)


### Bug Fixes

* **printer:** Fix the Printing tab context host in Umbraco 17/18 while retaining a standalone Umbraco 13 view. ([#1088](https://github.com/Vettvangur/Ekom/issues/1088)) ([8871aa2](https://github.com/Vettvangur/Ekom/commit/8871aa2f869f9af35a9a4bd30f6e68e893535d9c))

## [0.2.354](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.353...Ekom-v0.2.354) (2026-11-06)


### Bug Fixes

* **checkout:** validate MVC checkout return URLs before payment and on error redirects; accept only local or same-origin destinations, reject unsafe markup and duplicate inputs, and replace checkout result parameters instead of appending duplicate values. ([#1086](https://github.com/Vettvangur/Ekom/issues/1086)) ([953fa8e](https://github.com/Vettvangur/Ekom/commit/953fa8ed271b898bdfd53a34ff2dcf4bea5ea9ce))

## [0.2.353](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.352...Ekom-v0.2.353) (2026-11-06)


### Bug Fixes

* **printer:** declare required SQL Server columns non-nullable ([#1080](https://github.com/Vettvangur/Ekom/issues/1080)) ([552c3c7](https://github.com/Vettvangur/Ekom/commit/552c3c7a9133ac3ef3e1c9123406c2c245f0e680))

## [0.2.352](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.351...Ekom-v0.2.352) (2026-11-04)


### Features

* **printer:** add picking-slip printing and Windows agent ([#1075](https://github.com/Vettvangur/Ekom/issues/1075)) ([c8b723f](https://github.com/Vettvangur/Ekom/commit/c8b723f2a626269cd4930f109107c45d9cb841d2))

<details>
<summary>6 changes in detail</summary>

* **printer:** publish installer candidates from printer-agent version tags as draft GitHub pre-releases after Windows checks, with optional Authenticode signing, SHA-256 checksums, build provenance and protected published assets.
* **printer:** package the Windows agent with an NSIS installer EXE, replacing WiX. Include staged upgrades with failure recovery, a setup shortcut, silent deployment, retained station data, and Windows reinstall/uninstall smoke checks.
* **printer:** add a Windows agent and administrator setup prototype with encrypted station configuration, service-account printer selection/test printing, restricted HTML rendering, and journal-backed GDI spool submission. Add installer build/acceptance scripts; Windows installation and hardware validation remain pending.
* **printer:** add an optional Printing tab alongside Manager Analytics for Umbraco 13/17/18, with store-scoped jobs, protected HTML previews, station health, and authorized, audited retry/cancel/reprint actions. The printing package owns the audit migration and retention.
* **orders:** add an optional transactional status-persistence hook; Ekom.Printer uses package-owned capture records to recover eligible picking slips after restarts, including payment release/reset transitions.
* **printer:** add the optional Ekom.Printer foundation with configurable HTML picking slips, package-owned migrations, authenticated station delivery, heartbeat health and an agent submission journal. Windows printing remains under development.

</details>

## [0.2.351](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.350...Ekom-v0.2.351) (2026-11-03)


### Bug Fixes

* **manager:** add space above order custom-data badges to separate them from order action buttons. ([#1071](https://github.com/Vettvangur/Ekom/issues/1071)) ([21d4bb9](https://github.com/Vettvangur/Ekom/commit/21d4bb9a88dbf86011212bfb3dac67ce9871ed2b))

## [0.2.350](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.349...Ekom-v0.2.350) (2026-11-03)


### Bug Fixes

* **checkout:** consolidate payment reservation release into one activity entry updated to its confirmed outcome; keep request and per-reservation details in diagnostic logs, suppress repeated no-op release entries, and retain audit-before-release safeguards and failure alerts. ([#1069](https://github.com/Vettvangur/Ekom/issues/1069)) ([35eab13](https://github.com/Vettvangur/Ekom/commit/35eab13002c7ef0c02191c1bcf4a497ff93e94d7))

## [0.2.349](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.348...Ekom-v0.2.349) (2026-11-03)


### Bug Fixes

* **manager:** display custom order data and hide empty SKUs ([#1067](https://github.com/Vettvangur/Ekom/issues/1067)) ([17666cf](https://github.com/Vettvangur/Ekom/commit/17666cf572dbb2d8d31bcccca7bf40d3eaeb3506))

<details>
<summary>2 changes in detail</summary>

* **manager:** hide SKU parentheses on order lines when the product or variant SKU is missing, empty, or whitespace-only.
* **manager:** display order custom data as neutral, wrapping key/value badges below order actions and above billing, including printed orders, in Umbraco 13, 17, and 18.

</details>

## [0.2.348](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.347...Ekom-v0.2.348) (2026-11-02)


### Features

* **order:** persist case-insensitive order custom data, accept bracketed checkout form fields and nested JSON in customer/shipping/payment updates, and add C# merge/removal operations. ([#1065](https://github.com/Vettvangur/Ekom/issues/1065)) ([12dbff2](https://github.com/Vettvangur/Ekom/commit/12dbff2883a2a4ab025dd9b3a66350ded71cf66a))

## [0.2.347](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.346...Ekom-v0.2.347) (2026-11-02)


### Bug Fixes

* **manager:** print U17/U18 orders in an isolated, paginated document so backoffice navigation and overlay scrolling cannot clip order data. Include saved status, addresses, provider data, gift cards, all order lines and totals; omit editing/recovery controls, consent, tracking and activity logs. ([#1063](https://github.com/Vettvangur/Ekom/issues/1063)) ([4c03020](https://github.com/Vettvangur/Ekom/commit/4c0302058114fd12150b8e61a58fb5bf96bbcd02))

## [0.2.346](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.345...Ekom-v0.2.346) (2026-11-02)


### Bug Fixes

* **catalog:** exclude the custom catalog collection view from content pickers by default in U17/U18. Optional picker use delegates to Umbraco's native document table, preserving picker navigation and selection settings while retaining the normal workspace catalog. Keep a native view enabled in the collection layouts for the default picker fallback. ([#1061](https://github.com/Vettvangur/Ekom/issues/1061)) ([52de2c1](https://github.com/Vettvangur/Ekom/commit/52de2c18e0bfd903da70367d125ad90188b9eea4))

## [0.2.345](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.344...Ekom-v0.2.345) (2026-10-30)


### Bug Fixes

* **orders:** include pickup and awaiting-stock orders in history ([#1059](https://github.com/Vettvangur/Ekom/issues/1059)) ([64e2008](https://github.com/Vettvangur/Ekom/commit/64e2008cd2ea1a6ce9a141881b41c2f894d3fe3a))

## [0.2.344](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.343...Ekom-v0.2.344) (2026-10-30)


### Bug Fixes

* **order:** release the basket lock when an order save fails or is cancelled before its commit. Only a failed commit keeps the order locked. ([#1055](https://github.com/Vettvangur/Ekom/issues/1055)) ([9e97d29](https://github.com/Vettvangur/Ekom/commit/9e97d29b9e6e6b34868f618c7172ac56385d7b00))

## [0.2.343](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.342...Ekom-v0.2.343) (2026-10-30)


### Bug Fixes

* **manager:** restore analytics product quantities, add saved order-line totals, and show currency-aware chart date/value axes and point tooltips in U17/U18, with integer order counts and responsive redraws. Product totals use saved discounted line amounts including VAT, excluding shipping and payment fees. ([#1056](https://github.com/Vettvangur/Ekom/issues/1056)) ([7cc3a5f](https://github.com/Vettvangur/Ekom/commit/7cc3a5fd2fc56e44c0d8a36027fa3ddd1da0ed96))

## [0.2.342](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.341...Ekom-v0.2.342) (2026-10-28)


### Bug Fixes

* **manager:** prevent the backoffice router from intercepting CSV order downloads and attempting to navigate to a blob URL. ([#1053](https://github.com/Vettvangur/Ekom/issues/1053)) ([e9430fe](https://github.com/Vettvangur/Ekom/commit/e9430fe3954e1b155a4a14b69f293ab0d529f5a5))

## [0.2.341](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.340...Ekom-v0.2.341) (2026-10-27)


### Bug Fixes

* **checkout:** release basket ownership when acquisition connection disposal fails, retry owner-conditional cleanup on fresh connections, and allow failed disposal cleanup to be retried without repeating completed payment compensation. Uncertain payment outcomes remain blocked. ([#1049](https://github.com/Vettvangur/Ekom/issues/1049)) ([dc34c8c](https://github.com/Vettvangur/Ekom/commit/dc34c8c3e9bf4810e4a4b877d9be91f74f267b1c))

## [0.2.340](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.339...Ekom-v0.2.340) (2026-10-26)


### Bug Fixes

* **order:** preserve discounts and hide empty recovery history ([#1046](https://github.com/Vettvangur/Ekom/issues/1046)) ([7dd9f24](https://github.com/Vettvangur/Ekom/commit/7dd9f2417ac037fd112d642e4abeff198f032544))

<details>
<summary>2 changes in detail</summary>

* **manager:** hide the failed gift-card preparation section after successfully loading empty recovery history, while retaining actual history, recovery results, and error warnings in U17/U18 order views.
* **order:** retain the better product/customer discount in payable gross and net totals when a weaker non-stackable order discount is present; keep exclusive discount-candidate comparisons separate from payment totals and reuse quantity allocations across each calculation.

</details>

## [0.2.339](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.338...Ekom-v0.2.339) (2026-10-16)


### Bug Fixes

* **checkout:** recover failed giftcard preparation safely ([#1040](https://github.com/Vettvangur/Ekom/issues/1040)) ([398d8b2](https://github.com/Vettvangur/Ekom/commit/398d8b212751b3c57a3571682aa15cc23fe9ef81))

<details>
<summary>Details</summary>

* **checkout:** persist gift-card reservation intent and structured failed-preparation evidence independently of payment contributions; provide guarded, audited U17/U18 Manager recovery actions through an optional integration capability. Unknown effects remain blocked, including the generic Release Lock override. Integrations must adopt the recovery contract and authoritative provider correlation; existing historical holds are not automatically repaired.

</details>

## [0.2.338](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.337...Ekom-v0.2.338) (2026-10-16)


### Bug Fixes

* **cache:** serialize typed custom Umbraco Date/Time properties as invariant round-trip values to prevent culture-dependent day/month swaps in consumers such as Algolia; retain timezone information and leave date-like text unchanged. Rebuild the catalog cache and reindex dependent search indexes after upgrading; raw date property strings are now ISO-formatted. ([#1038](https://github.com/Vettvangur/Ekom/issues/1038)) ([c658a2f](https://github.com/Vettvangur/Ekom/commit/c658a2f2c849714b28ac9b1d3520e185aba47060))

## [0.2.337](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.336...Ekom-v0.2.337) (2026-10-16)


### Bug Fixes

* **manager:** return a safe conflict response for checkout-blocked status updates, show editors recovery guidance in the list and detail views, and restore the saved status without automatically releasing checkout locks. ([#1036](https://github.com/Vettvangur/Ekom/issues/1036)) ([64406fc](https://github.com/Vettvangur/Ekom/commit/64406fcdb805b4fc0ed3d627e2270c741bbc7cf4))

## [0.2.336](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.335...Ekom-v0.2.336) (2026-10-16)


### Bug Fixes

* **order:** include the order number, UniqueId, and previous/requested status in warning logs when a checkout conflict blocks a status update, preserving the original exception and checkout safeguards. ([#1034](https://github.com/Vettvangur/Ekom/issues/1034)) ([11d199b](https://github.com/Vettvangur/Ekom/commit/11d199b590547fa56527d646a83a57331719f80a))

## [0.2.335](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.334...Ekom-v0.2.335) (2026-10-16)


### Bug Fixes

* **manager:** allow `Ekom:Manager:OrderStatusFireEventsByDefault` to configure list status-change events and the initial detail checkbox, preserving existing defaults when omitted and allowing per-update detail overrides. ([#1032](https://github.com/Vettvangur/Ekom/issues/1032)) ([5e656b6](https://github.com/Vettvangur/Ekom/commit/5e656b6732329cbd6e972095d078cc9ebdabfa99))

## [0.2.334](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.333...Ekom-v0.2.334) (2026-10-15)


### Bug Fixes

* **manager:** recover checkout locks and clarify gift card details ([#1030](https://github.com/Vettvangur/Ekom/issues/1030)) ([da4c3fd](https://github.com/Vettvangur/Ekom/commit/da4c3fddf41140284b7053dadad09359a54d47cb))

<details>
<summary>2 changes in detail</summary>

* **manager:** improve gift-card summaries with per-card actions and expandable details, and flag missing reservation references instead of presenting unconfirmed availability.
* **manager:** add an editor-confirmed Release Lock checkout reset with recovery history and external-release warnings, and replace technical lock-status text with plain-language guidance and collapsed details.

</details>

## [0.2.333](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.332...Ekom-v0.2.333) (2026-10-15)


### Bug Fixes

* **checkout:** clean up cancellation and expose per-card releases ([#1028](https://github.com/Vettvangur/Ekom/issues/1028)) ([21681a2](https://github.com/Vettvangur/Ekom/commit/21681a2de791d9bca2855aef7f7c15484a036b93))

<details>
<summary>3 changes in detail</summary>

* **checkout:** make local ownership cleanup independent of HTTP request cancellation and retain confirmed gift-card claim metadata for safe pre-submission compensation, while keeping uncertain provider and persistence outcomes fenced.
* **manager:** place gift-card release controls on individual gift-card items without releasing other cards or stock, and display retained checkout ownership and reconciliation status above order actions.
* **checkout:** allow gift-card integrations to explicitly report a confirmed no-effects reservation rejection so checkout can close the rejected attempt and release ownership safely; unknown outcomes remain fenced for reconciliation.

</details>

## [0.2.332](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.331...Ekom-v0.2.332) (2026-10-15)


### Features

* **manager:** filter orders and exports by full gift-card number and add confirmed, audited actions to release unpaid gift-card and checkout/stock reservations using normal payment ownership safeguards. ([#1026](https://github.com/Vettvangur/Ekom/issues/1026)) ([076ddf4](https://github.com/Vettvangur/Ekom/commit/076ddf424a9f83842874b635363995c926d05277))

## [0.2.331](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.330...Ekom-v0.2.331) (2026-10-13)


### Bug Fixes

* **catalog:** pass explicit store context to product filters independently of the mutable query, preserving existing filter implementations and overrides. ([#1024](https://github.com/Vettvangur/Ekom/issues/1024)) ([33791f0](https://github.com/Vettvangur/Ekom/commit/33791f0a8cda5d7b17502e1ab6bfdc7d53b68b13))

## [0.2.330](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.329...Ekom-v0.2.330) (2026-10-13)


### Bug Fixes

* **catalog:** skip events for variant parent product lookups ([#1018](https://github.com/Vettvangur/Ekom/issues/1018)) ([993ed94](https://github.com/Vettvangur/Ekom/commit/993ed941710158cd9fdd914c09c806fe5b1e4020))

## [0.2.329](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.328...Ekom-v0.2.329) (2026-10-09)


### Features

* **imports:** add opt-in `replaceExisting` overloads for product/variant media-only sync while retaining merge defaults and original signatures; replace only after all incoming media succeeds, keep original references on input/import failures, and allow an empty replacement to clear the selected field without deleting media files. ([#1012](https://github.com/Vettvangur/Ekom/issues/1012)) ([9e0dd2d](https://github.com/Vettvangur/Ekom/commit/9e0dd2d9b8a40129b729f66e98c531ef1ec93df8))

## [0.2.328](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.327...Ekom-v0.2.328) (2026-10-09)


### Performance Improvements

* **imports:** target product/variant media-only sync lookups by identifier and load only incoming identity/comparer matches and existing field references; preserve media reuse, replacement, ordering, and publication behavior without scanning the full catalog or media tree. ([#1010](https://github.com/Vettvangur/Ekom/issues/1010)) ([8d64c21](https://github.com/Vettvangur/Ekom/commit/8d64c2101345780900c831d118159010aff74ba5))

## [0.2.327](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.326...Ekom-v0.2.327) (2026-10-07)


### Bug Fixes

* **imports:** refresh affected loaded descendants after parent moves before reusing them, evict successfully deleted subtrees from import snapshots, and check canceled move/delete operations; use bounded ID batches without full-catalog reloads or added refresh reads for unchanged products. ([#1008](https://github.com/Vettvangur/Ekom/issues/1008)) ([039449c](https://github.com/Vettvangur/Ekom/commit/039449cc6b0eae81a156e376d9a1f57f0555c6f5))

## [0.2.326](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.325...Ekom-v0.2.326) (2026-10-07)


### Bug Fixes

* **order:** remove full-order snapshot write guards ([#1006](https://github.com/Vettvangur/Ekom/issues/1006)) ([3671bd1](https://github.com/Vettvangur/Ekom/commit/3671bd18ac4b277d7a72d3974400f443c634b76a))

<details>
<summary>Details</summary>

* **order:** remove full-order snapshot tracking and JSON/date SQL write predicates to support legacy `datetime` columns without migrations or extra reads; retain payment ownership fencing, but full-order saves no longer reject stale or untracked snapshots. Targeted JSON updates retain expected-value checks using their existing transaction, with atomic SQL comparisons when that transaction is unavailable.

</details>

## [0.2.325](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.324...Ekom-v0.2.325) (2026-10-07)


### Features

* **imports:** add `ProductImportEvaluating` for content-based product exclusion before reconciliation and saving, reusing loaded nodes across supported Umbraco versions; full/category imports treat excluded products as missing, while single-product imports and updates skip saving without removal. ([#1004](https://github.com/Vettvangur/Ekom/issues/1004)) ([fe41809](https://github.com/Vettvangur/Ekom/commit/fe4180939fa653e37dd3b8261c9da683b04d9235))

## [0.2.324](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.323...Ekom-v0.2.324) (2026-10-07)


### Bug Fixes

* **checkout:** log blocked reconciliation edits ([#1002](https://github.com/Vettvangur/Ekom/issues/1002)) ([13bb3db](https://github.com/Vettvangur/Ekom/commit/13bb3db0dde81b2d4c8f4236e9d7317ecf07d020))

## [0.2.323](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.322...Ekom-v0.2.323) (2026-10-07)


### Features

* **reservations:** add store-specific settings ([#1000](https://github.com/Vettvangur/Ekom/issues/1000)) ([4ac0dbe](https://github.com/Vettvangur/Ekom/commit/4ac0dbe7e3fcc7b06c86f1927fc748003e7e1d20))

## [0.2.322](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.321...Ekom-v0.2.322) (2026-10-07)


### Bug Fixes

* **manager:** retain override in nested updates ([#998](https://github.com/Vettvangur/Ekom/issues/998)) ([bf79086](https://github.com/Vettvangur/Ekom/commit/bf790867473f664984bfe386626e7e1d96195fad))

## [0.2.321](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.320...Ekom-v0.2.321) (2026-10-06)


### Bug Fixes

* **manager:** allow manual order updates during payment attempts ([#996](https://github.com/Vettvangur/Ekom/issues/996)) ([279b3f2](https://github.com/Vettvangur/Ekom/commit/279b3f27566a277ed962c9883e2c2f06d17e1d76))

## [0.2.320](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.319...Ekom-v0.2.320) (2026-10-06)


### Bug Fixes

* **order:** allow line metadata and customer information updates in every order/payment state without releasing holds or resetting payment attempts; retain ownership/concurrency protection and frozen payment snapshots, and permit completion retries after fulfillment-only line metadata changes. ([#994](https://github.com/Vettvangur/Ekom/issues/994)) ([350f5f8](https://github.com/Vettvangur/Ekom/commit/350f5f8006b5893173fc41490147c21bedc5dfa0))

## [0.2.319](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.318...Ekom-v0.2.319) (2026-10-06)


### Bug Fixes

* **checkout:** let customers pay again after a payment attempt times out ([#989](https://github.com/Vettvangur/Ekom/issues/989)) ([5b98e1d](https://github.com/Vettvangur/Ekom/commit/5b98e1d629d5c033f4f1562e8247a7f948a8dec1))

<details>
<summary>2 changes in detail</summary>

* **checkout:** let a basket be paid again after its holds expire; saving and completing the new attempt no longer fail on the earlier expired holds, in standard checkout and in legacy line overrides.
* **checkout:** end payment attempts without holds after `Reservations:Timeout`, so an abandoned payment no longer keeps the basket busy until it is edited.

</details>

## [0.2.318](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.317...Ekom-v0.2.318) (2026-10-06)


### ⚠ BREAKING CHANGES

* **order:** `GrandTotal` and `GrandTotalWithOutVat` now retain the discounted order value including shipping and payment fees before gift-card payment. Use `ChargedAmount` for the remaining amount payable. Default payment requests and SQL `TotalAmount` retain their existing payable semantics. Historical JSON can contain the previous grand-total values; preserve frozen payment snapshots and deploy consistently across instances.

### Bug Fixes

* **order:** retain grand totals before giftcard payment ([#990](https://github.com/Vettvangur/Ekom/issues/990)) ([47d206c](https://github.com/Vettvangur/Ekom/commit/47d206c2accbb2da3dbcd2475926653311c6c7ac))

## [0.2.317](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.316...Ekom-v0.2.317) (2026-10-06)


### Performance Improvements

* **database:** repair order indexes and optimize customer history ([#985](https://github.com/Vettvangur/Ekom/issues/985)) ([7b86ae2](https://github.com/Vettvangur/Ekom/commit/7b86ae2ee868cb5203f9553c1f8b2a3b0ab54186))
* **order:** avoid redundant snapshot JSON parsing ([#987](https://github.com/Vettvangur/Ekom/issues/987)) ([cba2cad](https://github.com/Vettvangur/Ekom/commit/cba2cad610c5fec9af59aaf377d102cf20f360a9))

<details>
<summary>3 changes in detail</summary>

* **order:** hydrate ordinary store, shipping, and payment snapshots from isolated parsed JSON fragments instead of stringifying and reparsing them; retain legacy string payloads and configured serializer fallbacks, without changing customer/tracking/consent deserialization, product lines, or the saved order format.
* **database:** add upgrade/fresh-install indexes for customer order history and per-order activity logs on SQL Server/SQLite; prefilter customer history by store in SQL while preserving exact store-alias matching. Defer manager date indexes after synthetic SQLite testing showed broad-range list regressions.
* **database:** ensure a unique index on `EkomOrders.UniqueId` for existing and new SQL Server/SQLite databases, avoid duplicate primary-key creation on SQL Server, and advance the order-index migration only after successful validation without rewriting orders or existing key layouts.

</details>

## [0.2.316](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.315...Ekom-v0.2.316) (2026-10-06)


### Bug Fixes

* **manager:** link order-line product titles to available safe product URLs in a new tab, retaining plain titles when no URL is available. ([#983](https://github.com/Vettvangur/Ekom/issues/983)) ([3c9e795](https://github.com/Vettvangur/Ekom/commit/3c9e79556bceee8bfdf03dc8abee8bf52af3682c))

## [0.2.315](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.314...Ekom-v0.2.315) (2026-10-06)


### Bug Fixes

* **checkout:** release reservations on returns and cart edits ([#981](https://github.com/Vettvangur/Ekom/issues/981)) ([62a8c0b](https://github.com/Vettvangur/Ekom/commit/62a8c0bd524888f8c551a5eb6b7994e5f2b10094))

<details>
<summary>3 changes in detail</summary>

* **checkout:** allow cancel/edit retries to reserve fresh requirements without recovering historical expired holds, and track newly inserted carts so order-number assignment does not fail the stale-write guard.
* **checkout:** return customer-safe conflict codes/messages for preparation, busy, completed, and payment-review states instead of exposing diagnostic exception text; prevent automatic payment resubmission on those responses.
* **checkout:** release stock holds on matching payment cancel/error returns and before basket edits, retain giftcard selections for lifecycle-aware retries, track payment attempts to isolate stale returns and late successes, and audit reservation release/timeout attempts and outcomes in order activity.

</details>

## [0.2.314](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.313...Ekom-v0.2.314) (2026-10-02)


### Bug Fixes

* **manager:** add order-level coupon-code and shipping-provider filters to Umbraco 17 and 18 order searches, summary totals, and CSV exports. ([#978](https://github.com/Vettvangur/Ekom/issues/978)) ([6d16cd6](https://github.com/Vettvangur/Ekom/commit/6d16cd6c62f1b4830ae88fe4bec917dc9f667872))

## [0.2.313](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.312...Ekom-v0.2.313) (2026-10-02)


### Bug Fixes

* **backoffice:** clarify discount fields and show coupon codes ([#976](https://github.com/Vettvangur/Ekom/issues/976)) ([aaa02ec](https://github.com/Vettvangur/Ekom/commit/aaa02ec3a3fb0696f720a67bcd8cb77e94e49f0b))

<details>
<summary>3 changes in detail</summary>

* **manager:** show the saved order-level coupon code beside the Discount total in Umbraco 17 and 18 order details, retaining the existing amount and plain label for orders without a code.
* **backoffice:** show percentage labels on the Discount amount field in Umbraco 17 and 18 when Type is Percentage, without changing values or labels on other range fields.
* **backoffice:** clarify order discount field descriptions on new and existing installations, preserving custom help text and saving document types only when descriptions or missing quantity fields change.

</details>

## [0.2.312](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.311...Ekom-v0.2.312) (2026-10-02)


### Bug Fixes

* **order:** handle missing HTTP and Ekom request contexts when clearing customer order references and reading baskets or current-customer orders; preserve stored customer IP addresses during requestless updates. ([#973](https://github.com/Vettvangur/Ekom/issues/973)) ([6216095](https://github.com/Vettvangur/Ekom/commit/621609541422e34a112adc05f03f1448e1de704b))

## [0.2.311](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.310...Ekom-v0.2.311) (2026-10-01)


### Bug Fixes

* **order:** refresh basket prices through current catalog data and pricing events without stock validation, preserving line IDs, quantities, metadata, and linked-line settings; stage changes before saving to avoid partial basket rebuilds. ([#971](https://github.com/Vettvangur/Ekom/issues/971)) ([0df455b](https://github.com/Vettvangur/Ekom/commit/0df455b2bbfa5104d484e269524a6792d1110e29))

## [0.2.310](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.309...Ekom-v0.2.310) (2026-10-01)


### Bug Fixes

* **checkout:** persist payment-success activity entries directly before order completion and emit Information logs with amount, currency, provider, order number, and Ekom order ID; include offline payment acceptance and continue completion if activity logging fails. ([#969](https://github.com/Vettvangur/Ekom/issues/969)) ([2f1c299](https://github.com/Vettvangur/Ekom/commit/2f1c2990e347efb492bb27f215d93e55dd33876c))

## [0.2.309](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.308...Ekom-v0.2.309) (2026-10-01)


### Bug Fixes

* **imports:** save products, variant groups, and variants without publishing when the owning product is directly under the configured processing or recycle category. ([#967](https://github.com/Vettvangur/Ekom/issues/967)) ([ede9e3b](https://github.com/Vettvangur/Ekom/commit/ede9e3b746842a48c5711d399fd22b064a487878))

## [0.2.308](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.307...Ekom-v0.2.308) (2026-10-01)


### Features

* **coupons:** add a cancellable async event before whole-order coupon checks, with custom rejection reasons exposed through the coupon API. ([#965](https://github.com/Vettvangur/Ekom/issues/965)) ([09019d0](https://github.com/Vettvangur/Ekom/commit/09019d038a64dbc6c8e9c7ee50a964a4df9d08c8))

## [0.2.307](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.306...Ekom-v0.2.307) (2026-09-30)


### Bug Fixes

* **checkout:** retain shipping selections when cart changes invalidate their constraints, reject them before payment with provider-specific errors, and track removed unavailable providers until shipping is explicitly reselected or cleared. Orders intentionally without shipping remain supported. ([#963](https://github.com/Vettvangur/Ekom/issues/963)) ([271d8b6](https://github.com/Vettvangur/Ekom/commit/271d8b63124dd1efe7d3792dfbd8c78080165840))

## [0.2.306](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.305...Ekom-v0.2.306) (2026-09-30)


### Bug Fixes

* **discounts:** skip coupon-backed global discounts without preventing other eligible global discounts from applying to the order's store. ([#961](https://github.com/Vettvangur/Ekom/issues/961)) ([46bd06e](https://github.com/Vettvangur/Ekom/commit/46bd06e88f499de413195969298d1ee7bc0ebefd))

## [0.2.305](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.304...Ekom-v0.2.305) (2026-09-30)


### Bug Fixes

* **checkout:** include the exception message, order number, and unique ID in API and MVC payment failure logs while preserving the exception details. ([#959](https://github.com/Vettvangur/Ekom/issues/959)) ([76f24ea](https://github.com/Vettvangur/Ekom/commit/76f24ea3b5ab1c0c35d3a5ddf64053b415935681))

## [0.2.304](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.303...Ekom-v0.2.304) (2026-09-29)


### Features

* **manager:** edit and add shipping provider custom data on orders, retain it when changing providers, and show provider node names in the picker. ([#957](https://github.com/Vettvangur/Ekom/issues/957)) ([67d58af](https://github.com/Vettvangur/Ekom/commit/67d58afecb0f0278586326687068417c99a23c5d))

## [0.2.303](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.302...Ekom-v0.2.303) (2026-09-29)


### Bug Fixes

* **backoffice:** load the U10 range editor and filter discount/provider store selectors by the item and its matching parent folders, without hiding disabled product stores. ([#955](https://github.com/Vettvangur/Ekom/issues/955)) ([abafa97](https://github.com/Vettvangur/Ekom/commit/abafa97643539b937924d229bb3b42b8593ba705))

## [0.2.302](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.301...Ekom-v0.2.302) (2026-09-29)


### Features

* **manager:** manage order shipping providers and log removals ([#953](https://github.com/Vettvangur/Ekom/issues/953)) ([0650cbe](https://github.com/Vettvangur/Ekom/commit/0650cbe53a5cd33e779706a6b6f3f895a816bc87))

<details>
<summary>2 changes in detail</summary>

* **order:** record an informational activity entry after provider validation removes a shipping provider from a saved order.
* **manager:** allow adding or replacing an order's shipping provider from providers configured for its store, with the normal order total recalculation.

</details>

## [0.2.301](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.300...Ekom-v0.2.301) (2026-09-29)


### Features

* **manager:** show gift card codes, values, and statuses in order details across supported Umbraco versions; close the modern order view by clicking its backdrop. ([#951](https://github.com/Vettvangur/Ekom/issues/951)) ([1443362](https://github.com/Vettvangur/Ekom/commit/1443362bf2147690501924ce84950b19e51b0675))

## [0.2.300](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.299...Ekom-v0.2.300) (2026-09-29)


### Bug Fixes

* **order:** preserve selected shipping and payment providers when updating orders that are no longer incomplete. ([#949](https://github.com/Vettvangur/Ekom/issues/949)) ([647495f](https://github.com/Vettvangur/Ekom/commit/647495f9ed872782c76850de3c7fc19dc9a99594))

## [0.2.299](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.298...Ekom-v0.2.299) (2026-09-25)


### Bug Fixes

* **order:** preserve customer identity after checkout ([#945](https://github.com/Vettvangur/Ekom/issues/945)) ([1d42e86](https://github.com/Vettvangur/Ekom/commit/1d42e869351317606332617f354f6a685e221bf9))

## [0.2.298](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.297...Ekom-v0.2.298) (2026-09-25)


### Bug Fixes

* **checkout:** log failed payment returns ([#943](https://github.com/Vettvangur/Ekom/issues/943)) ([a8858d6](https://github.com/Vettvangur/Ekom/commit/a8858d63941414d88b8c3c49908bd4e4b2161094))

## [0.2.297](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.296...Ekom-v0.2.297) (2026-09-25)


### Bug Fixes

* **discounts:** ensure migration data types ([#941](https://github.com/Vettvangur/Ekom/issues/941)) ([40d254f](https://github.com/Vettvangur/Ekom/commit/40d254f18c0a1c1392a800f84eeb3dac8c157fac))

## [0.2.296](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.295...Ekom-v0.2.296) (2026-09-25)


### Bug Fixes

* **discounts:** guard quantity property migration saves ([#939](https://github.com/Vettvangur/Ekom/issues/939)) ([69085ff](https://github.com/Vettvangur/Ekom/commit/69085ff2d5e0f2274c62404081566f22c6cb44bf))

## [0.2.295](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.294...Ekom-v0.2.295) (2026-09-24)


### Features

* **order:** batch order line metadata updates ([#937](https://github.com/Vettvangur/Ekom/issues/937)) ([2657fa1](https://github.com/Vettvangur/Ekom/commit/2657fa16d7a757d181500fcf08ea7659f7554b90))

## [0.2.294](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.293...Ekom-v0.2.294) (2026-09-24)


### Bug Fixes

* **ga4:** send campaign details before purchases ([#935](https://github.com/Vettvangur/Ekom/issues/935)) ([f9033c1](https://github.com/Vettvangur/Ekom/commit/f9033c170a0d39da6bed62737211064bbd202249))

## [0.2.293](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.292...Ekom-v0.2.293) (2026-09-24)


### Bug Fixes

* **checkout:** preserve case-distinct payment callback IDs ([#933](https://github.com/Vettvangur/Ekom/issues/933)) ([40843a6](https://github.com/Vettvangur/Ekom/commit/40843a6e3aeca54935f8b187348f6de734e983a9))

## [0.2.292](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.291...Ekom-v0.2.292) (2026-09-24)


### Bug Fixes

* **order:** preserve providers on customer metadata updates ([#931](https://github.com/Vettvangur/Ekom/issues/931)) ([3fcb6b4](https://github.com/Vettvangur/Ekom/commit/3fcb6b49d31d185ad2645c816a8991e3df326d0f))

## [0.2.291](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.290...Ekom-v0.2.291) (2026-09-24)


### Bug Fixes

* **order:** resolve provider titles by store and order culture ([#929](https://github.com/Vettvangur/Ekom/issues/929)) ([961094c](https://github.com/Vettvangur/Ekom/commit/961094c15ea9a8caf548f2baf0352215a3ab8dc5))

## [0.2.290](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.289...Ekom-v0.2.290) (2026-09-24)


### Bug Fixes

* **manager:** localize enabled payment provider filters by store ([#927](https://github.com/Vettvangur/Ekom/issues/927)) ([e8703e1](https://github.com/Vettvangur/Ekom/commit/e8703e19ee10bce14ad12a50ddb17c8290f45d95))

## [0.2.289](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.288...Ekom-v0.2.289) (2026-09-24)


### Bug Fixes

* skip stale variants and load shipping providers asynchronously ([#925](https://github.com/Vettvangur/Ekom/issues/925)) ([7dcb1b9](https://github.com/Vettvangur/Ekom/commit/7dcb1b9aecc8ce52786a86d4b5c4e9e5088ee390))

## [0.2.288](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.287...Ekom-v0.2.288) (2026-09-23)


### Bug Fixes

* **manager:** remove order store column ([#923](https://github.com/Vettvangur/Ekom/issues/923)) ([2018420](https://github.com/Vettvangur/Ekom/commit/20184203245f43123092155e6924e41b16c1cfa9))

## [0.2.287](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.286...Ekom-v0.2.287) (2026-09-23)


### Bug Fixes

* **manager:** fall back to provider node name ([#921](https://github.com/Vettvangur/Ekom/issues/921)) ([1540a09](https://github.com/Vettvangur/Ekom/commit/1540a09d31d55927daeda3465308cb81d7f5723e))

## [0.2.286](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.285...Ekom-v0.2.286) (2026-09-23)


### Bug Fixes

* **manager:** match order activity log styling ([#919](https://github.com/Vettvangur/Ekom/issues/919)) ([0f19312](https://github.com/Vettvangur/Ekom/commit/0f19312c91ea23cf24e139028870e0f861603140))

## [0.2.285](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.284...Ekom-v0.2.285) (2026-09-23)


### Bug Fixes

* **cache:** log manual rebuild user ([#915](https://github.com/Vettvangur/Ekom/issues/915)) ([32e4d6d](https://github.com/Vettvangur/Ekom/commit/32e4d6d5002dba99aba70d596a3317b6f74f4f14))

## [0.2.284](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.283...Ekom-v0.2.284) (2026-09-23)


### Bug Fixes

* **imports:** log progress for large syncs ([#913](https://github.com/Vettvangur/Ekom/issues/913)) ([8cd39bf](https://github.com/Vettvangur/Ekom/commit/8cd39bf84396957cecf1d823e798372b5e1f62bf))

## [0.2.283](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.282...Ekom-v0.2.283) (2026-09-22)


### Features

* **events:** enrich manager and status event hooks ([#911](https://github.com/Vettvangur/Ekom/issues/911)) ([fdc19a6](https://github.com/Vettvangur/Ekom/commit/fdc19a62666da78b24ba660ad2523872c37d01ca))

## [0.2.282](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.281...Ekom-v0.2.282) (2026-09-22)


### Bug Fixes

* **tracking:** handle missing session middleware ([#909](https://github.com/Vettvangur/Ekom/issues/909)) ([70736f2](https://github.com/Vettvangur/Ekom/commit/70736f23e2774eaea40058bc273eb10e83831f7c))

## [0.2.281](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.280...Ekom-v0.2.281) (2026-09-22)


### Features

* **imports:** add per-product primary-category preservation for editor-managed product placement. ([#907](https://github.com/Vettvangur/Ekom/issues/907)) ([23a73a1](https://github.com/Vettvangur/Ekom/commit/23a73a10fdad3fce3dbdab6f98ee140bab780d1b))

## [0.2.280](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.279...Ekom-v0.2.280) (2026-09-18)


### Bug Fixes

* update catalog, imports, and Algolia integration ([#901](https://github.com/Vettvangur/Ekom/issues/901)) ([c578e31](https://github.com/Vettvangur/Ekom/commit/c578e3105a05aa2b27a6a93202aeb779d78be0b7))

## [0.2.279](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.278...Ekom-v0.2.279) (2026-09-16)


### Features

* **discounts:** add a global product setting that disables product, coupon, and order discounts for the product and its variants, excluding protected lines from quantity and minimum-spend qualification. ([#891](https://github.com/Vettvangur/Ekom/issues/891)) ([1b36d12](https://github.com/Vettvangur/Ekom/commit/1b36d12c9647fa170b43e995008bd38e3e3afabd))

## [0.2.278](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.277...Ekom-v0.2.278) (2026-09-15)


### Features

* **tracking:** capture consent-aware, first-touch Mailchimp campaign attribution and persist it with orders. ([#885](https://github.com/Vettvangur/Ekom/issues/885)) ([ee6a9a4](https://github.com/Vettvangur/Ekom/commit/ee6a9a49c91ae7e4b232f0cc82ddfe81340bb925))

## [0.2.277](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.276...Ekom-v0.2.277) (2026-09-15)


### Features

* **discounts:** add threshold and repeating quantity-based order discounts with whole-unit, cheapest-first reward allocation. ([#880](https://github.com/Vettvangur/Ekom/issues/880)) ([5b4dfae](https://github.com/Vettvangur/Ekom/commit/5b4dfae8c5ee7b607f87f0ed73c78b69c973c768))

## [0.2.276](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.275...Ekom-v0.2.276) (2026-09-14)


### Features

* **order:** add linked order line groups ([#862](https://github.com/Vettvangur/Ekom/issues/862)) ([9e85c52](https://github.com/Vettvangur/Ekom/commit/9e85c5299df34d0d4f934310ef540afc7e1182c4))

## [0.2.275](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.274...Ekom-v0.2.275) (2026-09-11)


### Features

* **reservations:** replace Hangfire with native SQL reservations ([#858](https://github.com/Vettvangur/Ekom/issues/858)) ([5e5e095](https://github.com/Vettvangur/Ekom/commit/5e5e09545a7349cf9067a3e3588ab856972488bf))

<details>
<summary>8 changes in detail</summary>

* **checkout:** validate uncovered line discount availability with existing/recovered holds even when automatic reservation creation is disabled, including final prepayment checks; enforce configured product/variant stock buffers in legacy reservation wrappers.
* **checkout:** add injectable `ICheckoutStockPolicy` for shared preparation/completion eligibility, with documented wholesale-only backorder integration.
* **checkout:** support no-base legacy line overrides that immediately attach `ReserveStockAsync` holds, using SQL-validated scope-bound association, compensation of newly persisted holds, and retry preservation of prior associations.
* **checkout:** verify directly saved and recovered holds before payment even when automatic reservations are disabled; recover completion holds with inventory validation disabled and block completion during active preparation.
* **checkout:** coordinate preparation ownership and protected reservation IDs in SQL across nodes; preserve ownership on uncertain persistence and log reservation-save post-commit notification failures without compensating committed holds.
* **stock:** replace Hangfire reservations with durable SQL Server/SQLite reservations and an automatically registered expiry worker; retain compatibility APIs and JSON, add neutral order reservation APIs and creation idempotency. Default checkout remains non-reserving.
* **checkout:** add opt-in `Reservations.Enabled` checkout holds, nested numeric `Reservations.Timeout` with legacy fallback, preparation compensation and retry reuse. Verify reservation ownership/stock coverage and atomically consume holds, deduct uncovered inventory/line discounts, and record a durable stock-completion receipt to prevent repeated deductions.
* **stock:** perform increments using conditional SQL arithmetic and publish cache/events after commit to avoid cache-based lost updates and mutation retries after notification failures.

</details>

## [0.2.274](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.273...Ekom-v0.2.274) (2026-09-11)


### Bug Fixes

* **backoffice:** keep stores available when products are disabled so their values can still be edited; store selectors, node languages, warehouse editors, and the variant manager now respect only category disable settings on the current node and its ancestors. ([#859](https://github.com/Vettvangur/Ekom/issues/859)) ([61b1f34](https://github.com/Vettvangur/Ekom/commit/61b1f340858bec22ea9de7b0166fddff1d02fcb6))

## [0.2.273](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.272...Ekom-v0.2.273) (2026-09-11)


### Bug Fixes

* stock rollback sql parameters ([#856](https://github.com/Vettvangur/Ekom/issues/856)) ([5a1aceb](https://github.com/Vettvangur/Ekom/commit/5a1aceb87eb51529fad51463b73f1a0d2499c6b3))

## [0.2.272](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.271...Ekom-v0.2.272) (2026-09-11)


### Bug Fixes

* **stock:** use positional parameters in rollback job query ([#852](https://github.com/Vettvangur/Ekom/issues/852)) ([2b2830a](https://github.com/Vettvangur/Ekom/commit/2b2830af00c1860cf7283f0bf1357bb5d1e50cdc))

## [0.2.271](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.270...Ekom-v0.2.271) (2026-09-09)


### Bug Fixes

* **discounts:** treat missing constraints on legacy and custom discounts as unrestricted when creating ordered discounts. ([#846](https://github.com/Vettvangur/Ekom/issues/846)) ([0324407](https://github.com/Vettvangur/Ekom/commit/03244071cd030b54ff8fa0a47beffe6303710d19))

## [0.2.270](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.269...Ekom-v0.2.270) (2026-09-08)


### Features

* **warehouse:** add cache-only balance reads, changed-only writes, explicit clearing, partial-success bulk updates, and SKU-level warehouse results. ([#844](https://github.com/Vettvangur/Ekom/issues/844)) ([f4fc786](https://github.com/Vettvangur/Ekom/commit/f4fc78621c04714a24260e19cdc72aac15d55c98))

## [0.2.269](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.268...Ekom-v0.2.269) (2026-09-08)


### Bug Fixes

* **release:** restore U17 and U18 package publishing ([#842](https://github.com/Vettvangur/Ekom/issues/842)) ([3d5e416](https://github.com/Vettvangur/Ekom/commit/3d5e416bad8aed35dddce9ca290c0b90a2b4c82a))

## [0.2.268](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.267...Ekom-v0.2.268) (2026-09-08)


### Features

* **warehouse:** add display-only stock balances ([#840](https://github.com/Vettvangur/Ekom/issues/840)) ([3b5e4c4](https://github.com/Vettvangur/Ekom/commit/3b5e4c4d962a9dfac83b61eb7f68045239f03cea))

## [0.2.267](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.266...Ekom-v0.2.267) (2026-09-07)


### Features

* **discounts:** add native product and variant `ekmDiscountPrice` support using the Ekom Price datatype, competing with content and event-added discounts while preserving original prices. ([#836](https://github.com/Vettvangur/Ekom/issues/836)) ([2fdbc46](https://github.com/Vettvangur/Ekom/commit/2fdbc462fcd2948bb87f580c443bba1b410ec141))

## [0.2.266](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.265...Ekom-v0.2.266) (2026-09-07)


### Features

* **algolia:** coordinate full index rebuilds ([#834](https://github.com/Vettvangur/Ekom/issues/834)) ([1ec8184](https://github.com/Vettvangur/Ekom/commit/1ec8184d32ae9007d6ae1d014014a0cb21901172))

## [0.2.265](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.264...Ekom-v0.2.265) (2026-09-06)


### Features

* **cache:** expose store aliases in price events ([#832](https://github.com/Vettvangur/Ekom/issues/832)) ([4267fc3](https://github.com/Vettvangur/Ekom/commit/4267fc3d9fee9397d3e28f1a2f85a301d1f658e2))

## [0.2.264](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.263...Ekom-v0.2.264) (2026-09-06)


### Bug Fixes

* **discounts:** allow dynamic discounts ([#830](https://github.com/Vettvangur/Ekom/issues/830)) ([9d62f14](https://github.com/Vettvangur/Ekom/commit/9d62f1429e11e1c8d81d795b3efe0b5287e79857))

## [0.2.263](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.262...Ekom-v0.2.263) (2026-09-04)


### Features

* **datatype:** add store-aware folders ([#828](https://github.com/Vettvangur/Ekom/issues/828)) ([851ddb6](https://github.com/Vettvangur/Ekom/commit/851ddb6ba6b02b69641578ba37b64aa5f5d2bd47))

## [0.2.262](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.261...Ekom-v0.2.262) (2026-09-03)


### Bug Fixes

* **cache:** rebuild on manual refresh ([#825](https://github.com/Vettvangur/Ekom/issues/825)) ([1cf4d73](https://github.com/Vettvangur/Ekom/commit/1cf4d732e1a2bac1513b9edaf471023b5f6883d0))

## [0.2.261](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.260...Ekom-v0.2.261) (2026-09-03)


### Performance Improvements

* **cache:** skip startup invalidations ([#823](https://github.com/Vettvangur/Ekom/issues/823)) ([21202c3](https://github.com/Vettvangur/Ekom/commit/21202c302c1189efc242b1226f6fd3081c1106cc))

## [0.2.260](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.259...Ekom-v0.2.260) (2026-09-03)


### Bug Fixes

* **umbraco:** improve cache fill and string values ([#821](https://github.com/Vettvangur/Ekom/issues/821)) ([29f3b0f](https://github.com/Vettvangur/Ekom/commit/29f3b0f430d87d9e685e93d4c0e6aff951b95e00))

## [0.2.259](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.258...Ekom-v0.2.259) (2026-09-03)


### Bug Fixes

* **algolia:** configure availability updates per store ([#814](https://github.com/Vettvangur/Ekom/issues/814)) ([5ac71b6](https://github.com/Vettvangur/Ekom/commit/5ac71b6f77764c576193ae8434cc9940ff8f41d1))

## [0.2.258](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.257...Ekom-v0.2.258) (2026-09-02)


### Features

* **algolia:** update availability after stock changes ([#812](https://github.com/Vettvangur/Ekom/issues/812)) ([08aca91](https://github.com/Vettvangur/Ekom/commit/08aca91fce11698b89419095c9165d91c46c99aa))

## [0.2.257](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.256...Ekom-v0.2.257) (2026-09-02)


### Features

* **algolia:** correlate insights with order lines ([#810](https://github.com/Vettvangur/Ekom/issues/810)) ([e89b7ef](https://github.com/Vettvangur/Ekom/commit/e89b7efb7c29181fdfd4874c13fbce8916c2d098))

## [0.2.256](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.255...Ekom-v0.2.256) (2026-09-02)


### Features

* **u18:** add Umbraco 18 support ([#808](https://github.com/Vettvangur/Ekom/issues/808)) ([84b9c19](https://github.com/Vettvangur/Ekom/commit/84b9c1902900b6e3fdfc593545a1a4c6bb7c4be8))

## [0.2.255](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.254...Ekom-v0.2.255) (2026-09-02)


### Bug Fixes

* **algolia:** send conversion object data as arrays ([#806](https://github.com/Vettvangur/Ekom/issues/806)) ([2c8fbf3](https://github.com/Vettvangur/Ekom/commit/2c8fbf32f34f0bd5e1579c6347c8eb79d722b249))

## [0.2.254](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.253...Ekom-v0.2.254) (2026-08-31)


### Bug Fixes

* **import:** filter media descendant pages ([#804](https://github.com/Vettvangur/Ekom/issues/804)) ([fdc64f2](https://github.com/Vettvangur/Ekom/commit/fdc64f2f32f682da42618983344927de26ec09ea))

## [0.2.253](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.252...Ekom-v0.2.253) (2026-08-31)


### Bug Fixes

* **import:** optimize media folder lookup ([#802](https://github.com/Vettvangur/Ekom/issues/802)) ([1fe9d18](https://github.com/Vettvangur/Ekom/commit/1fe9d188009249238dce45f9636c971f4d3c2121))

## [0.2.252](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.251...Ekom-v0.2.252) (2026-08-31)


### Bug Fixes

* **import:** batch media queries ([#800](https://github.com/Vettvangur/Ekom/issues/800)) ([70ee9f9](https://github.com/Vettvangur/Ekom/commit/70ee9f97d903de1ce5da7b863a01e4de35825284))

## [0.2.251](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.250...Ekom-v0.2.251) (2026-08-25)


### Bug Fixes

* **algolia:** aggregate variant facets on products ([#798](https://github.com/Vettvangur/Ekom/issues/798)) ([9e1870d](https://github.com/Vettvangur/Ekom/commit/9e1870d5b1296bd6ed698e7fc1faf65a00f9acdf))

## [0.2.250](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.249...Ekom-v0.2.250) (2026-08-24)


### Features

* **order:** support giftcard payments ([#796](https://github.com/Vettvangur/Ekom/issues/796)) ([65462e5](https://github.com/Vettvangur/Ekom/commit/65462e573e921966e1779c8102f2dd6b62113af1))

## [0.2.249](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.248...Ekom-v0.2.249) (2026-08-24)


### Bug Fixes

* **algolia:** preserve configured facet settings ([#794](https://github.com/Vettvangur/Ekom/issues/794)) ([4849205](https://github.com/Vettvangur/Ekom/commit/48492058043e3dae14723eff70aa4b4463744180))

## [0.2.248](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.247...Ekom-v0.2.248) (2026-08-21)


### Features

* **algolia:** add configurable facet and language settings ([#792](https://github.com/Vettvangur/Ekom/issues/792)) ([337e996](https://github.com/Vettvangur/Ekom/commit/337e9967a01000d1dfaa980c4570802c176e1574))

## [0.2.247](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.246...Ekom-v0.2.247) (2026-08-21)


### Features

* **discounts:** Order discount calculations ([#782](https://github.com/Vettvangur/Ekom/issues/782)) ([7a32fda](https://github.com/Vettvangur/Ekom/commit/7a32fdac516d0fe514606cbf3b6275c653bc5599))

## [0.2.246](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.245...Ekom-v0.2.246) (2026-08-21)


### Bug Fixes

* **import:** support product summaries ([#789](https://github.com/Vettvangur/Ekom/issues/789)) ([2021c88](https://github.com/Vettvangur/Ekom/commit/2021c880ac1e9346c9288113dc07e9b484983e8c))

## [0.2.245](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.244...Ekom-v0.2.245) (2026-08-21)


### Bug Fixes

* **products:** add summary property editor ([#787](https://github.com/Vettvangur/Ekom/issues/787)) ([a8661d8](https://github.com/Vettvangur/Ekom/commit/a8661d82db7fefa34653b3b139f7eabdb54506ae))

## [0.2.244](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.243...Ekom-v0.2.244) (2026-08-20)


### Bug Fixes

* improve metafield indexing and import timestamps ([#785](https://github.com/Vettvangur/Ekom/issues/785)) ([dbf2f0a](https://github.com/Vettvangur/Ekom/commit/dbf2f0a309b102f496491c06dae49502b4150b9f))

## [0.2.243](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.242...Ekom-v0.2.243) (2026-08-20)


### Features

* **algolia:** add category page identifiers ([#783](https://github.com/Vettvangur/Ekom/issues/783)) ([179a1b8](https://github.com/Vettvangur/Ekom/commit/179a1b86d871ca265841415f8cbc8bd9e6be6e4b))

## [0.2.242](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.241...Ekom-v0.2.242) (2026-08-20)


### Bug Fixes

* **discounts:** compare actual discount values ([#780](https://github.com/Vettvangur/Ekom/issues/780)) ([2ea53d2](https://github.com/Vettvangur/Ekom/commit/2ea53d25a809b35bf5012fa7a88085eea067c8e6))

## [0.2.241](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.240...Ekom-v0.2.241) (2026-08-20)


### Bug Fixes

* **umbraco:** improve metafield editor behavior ([#778](https://github.com/Vettvangur/Ekom/issues/778)) ([427bc9b](https://github.com/Vettvangur/Ekom/commit/427bc9bd364f14f719982fe1ae85129e3adfb27a))

## [0.2.240](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.239...Ekom-v0.2.240) (2026-08-19)


### Features

* add Algolia transforms and optimize imports ([#776](https://github.com/Vettvangur/Ekom/issues/776)) ([2f5057b](https://github.com/Vettvangur/Ekom/commit/2f5057b92149505ea2046bdb366f7a90dc296c36))

## [0.2.239](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.238...Ekom-v0.2.239) (2026-08-18)


### Bug Fixes

* **algolia:** handle initial index rebuilds ([#774](https://github.com/Vettvangur/Ekom/issues/774)) ([00639d6](https://github.com/Vettvangur/Ekom/commit/00639d6259c39ef69101a43ab6e0c2360cf27555))

## [0.2.238](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.237...Ekom-v0.2.238) (2026-08-18)


### Performance Improvements

* **import:** reduce unnecessary import work ([#772](https://github.com/Vettvangur/Ekom/issues/772)) ([6cf0217](https://github.com/Vettvangur/Ekom/commit/6cf02172e90ecd5d28de472e860f3395d8382355))

## [0.2.237](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.236...Ekom-v0.2.237) (2026-08-18)


### Bug Fixes

* **import:** support nested media root folders ([#770](https://github.com/Vettvangur/Ekom/issues/770)) ([e207daf](https://github.com/Vettvangur/Ekom/commit/e207dafce2af8664cb06e0691f8473bcd32e8a93))

## [0.2.236](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.235...Ekom-v0.2.236) (2026-08-18)


### Bug Fixes

* **import:** handle null categories in category sync ([#768](https://github.com/Vettvangur/Ekom/issues/768)) ([afe0b95](https://github.com/Vettvangur/Ekom/commit/afe0b958c5783141a685e185ce7d635b295c6396))

## [0.2.235](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.234...Ekom-v0.2.235) (2026-08-18)


### Bug Fixes

* validate variants and guard import syncs ([#766](https://github.com/Vettvangur/Ekom/issues/766)) ([8421ede](https://github.com/Vettvangur/Ekom/commit/8421ede645fab835d4757dfc939bfae5f777bdbb))

## [0.2.234](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.233...Ekom-v0.2.234) (2026-08-18)


### Bug Fixes

* **algolia:** handle oversized content records ([#764](https://github.com/Vettvangur/Ekom/issues/764)) ([a9bbfd6](https://github.com/Vettvangur/Ekom/commit/a9bbfd6e02dabb43ac1298f214f644bdc2db454d))

## [0.2.233](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.232...Ekom-v0.2.233) (2026-08-18)


### Performance Improvements

* **u17:** optimize cache startup snapshot ([#762](https://github.com/Vettvangur/Ekom/issues/762)) ([b77a84c](https://github.com/Vettvangur/Ekom/commit/b77a84c388a62b5b613fd8809887b07eaa4316cb))

## [0.2.232](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.231...Ekom-v0.2.232) (2026-08-17)


### Bug Fixes

* **order:** preserve active store currency ([#760](https://github.com/Vettvangur/Ekom/issues/760)) ([0458a26](https://github.com/Vettvangur/Ekom/commit/0458a26449418ee7335eb38e2b6afeaecafd0466))

## [0.2.231](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.230...Ekom-v0.2.231) (2026-08-16)


### Bug Fixes

* **catalog:** use node names in collection ([#758](https://github.com/Vettvangur/Ekom/issues/758)) ([e00912a](https://github.com/Vettvangur/Ekom/commit/e00912a4094c571d3283c941e35acd81bd324933))

## [0.2.230](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.229...Ekom-v0.2.230) (2026-08-16)


### Features

* **u17:** add SKU product picker ([#756](https://github.com/Vettvangur/Ekom/issues/756)) ([0fdbfba](https://github.com/Vettvangur/Ekom/commit/0fdbfbabad9bb454059d883ac038953ff6083967))

## [0.2.229](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.228...Ekom-v0.2.229) (2026-08-14)


### Performance Improvements

* **u17:** optimize cache fill traversal ([#754](https://github.com/Vettvangur/Ekom/issues/754)) ([1ea2bca](https://github.com/Vettvangur/Ekom/commit/1ea2bca57d67bf10e3f3d1fc60ee255801ccb584))

## [0.2.228](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.227...Ekom-v0.2.228) (2026-08-14)


### Bug Fixes

* **u17:** read wrapped rich text configuration ([#752](https://github.com/Vettvangur/Ekom/issues/752)) ([69b144b](https://github.com/Vettvangur/Ekom/commit/69b144bad40c449d94491a0c4ab7f8a4f8656cfa))

## [0.2.227](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.226...Ekom-v0.2.227) (2026-08-14)


### Bug Fixes

* **u17:** serialize rich text import values ([#750](https://github.com/Vettvangur/Ekom/issues/750)) ([e533eca](https://github.com/Vettvangur/Ekom/commit/e533ecaa23ad20af50563bc7750d073b1a793c5c))

## [0.2.226](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.225...Ekom-v0.2.226) (2026-08-12)


### Bug Fixes

* **u17:** compact category status indicator ([#748](https://github.com/Vettvangur/Ekom/issues/748)) ([0ef25bf](https://github.com/Vettvangur/Ekom/commit/0ef25bf9788994e0255f850d36850231ec2d2476))

## [0.2.225](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.224...Ekom-v0.2.225) (2026-08-12)


### Bug Fixes

* **cache:** evict unpublished descendants ([#744](https://github.com/Vettvangur/Ekom/issues/744)) ([617dc88](https://github.com/Vettvangur/Ekom/commit/617dc8828b86bf0ee7276a4170721fc95d16b85b))
* **u17:** resolve startup service in scope ([#746](https://github.com/Vettvangur/Ekom/issues/746)) ([1dfffc8](https://github.com/Vettvangur/Ekom/commit/1dfffc88fa9fed90c6ef586b97ff7683f4c7f694))

## [0.2.224](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.223...Ekom-v0.2.224) (2026-08-11)


### Features

* **u17:** add node value extensions ([#742](https://github.com/Vettvangur/Ekom/issues/742)) ([103da59](https://github.com/Vettvangur/Ekom/commit/103da59b342021c565d9f4a0b3aefed40b43b096))

## [0.2.223](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.222...Ekom-v0.2.223) (2026-08-11)


### Bug Fixes

* **workspaces:** preserve language and variant state ([#740](https://github.com/Vettvangur/Ekom/issues/740)) ([8f9f9f1](https://github.com/Vettvangur/Ekom/commit/8f9f9f147b6e52e1ae9d2702a4b2102fe316ca17))

## [0.2.222](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.221...Ekom-v0.2.222) (2026-08-11)


### Bug Fixes

* **u17:** filter property languages by store ([#738](https://github.com/Vettvangur/Ekom/issues/738)) ([8472b78](https://github.com/Vettvangur/Ekom/commit/8472b78c4f5713de79f8957588c440fba7a62e19))

## [0.2.221](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.220...Ekom-v0.2.221) (2026-08-07)


### Features

* **manager:** manage order lines ([#737](https://github.com/Vettvangur/Ekom/issues/737)) ([4b8a1eb](https://github.com/Vettvangur/Ekom/commit/4b8a1eb7de4e879704ffe85286156f533d8042b2))


### Bug Fixes

* **order:** Re-snapshot product when caller supplies its own prices ([#735](https://github.com/Vettvangur/Ekom/issues/735)) ([9298bb6](https://github.com/Vettvangur/Ekom/commit/9298bb654c88a7b773878d9e1b580af957904c71))

## [0.2.220](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.219...Ekom-v0.2.220) (2026-07-22)


### Bug Fixes

* **product:** Don't raise event on internal calls ([#733](https://github.com/Vettvangur/Ekom/issues/733)) ([bccdf67](https://github.com/Vettvangur/Ekom/commit/bccdf67badb9773511a090be3ede85d1c1443d97))

## [0.2.219](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.218...Ekom-v0.2.219) (2026-07-21)


### Bug Fixes

* **culture:** preserve order request culture ([#731](https://github.com/Vettvangur/Ekom/issues/731)) ([de9599e](https://github.com/Vettvangur/Ekom/commit/de9599edea9b82bfcefd6e0bab9481f81cb79bd3))

## [0.2.218](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.217...Ekom-v0.2.218) (2026-07-21)


### Bug Fixes

* **tracking:** build additional GA4 events ([#729](https://github.com/Vettvangur/Ekom/issues/729)) ([1d83894](https://github.com/Vettvangur/Ekom/commit/1d83894e19cfc38736c1e3dab13ff8b574c6004b))

## [0.2.217](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.216...Ekom-v0.2.217) (2026-07-21)


### Bug Fixes

* **tracking:** improve multi-store analytics events ([#727](https://github.com/Vettvangur/Ekom/issues/727)) ([f0e6737](https://github.com/Vettvangur/Ekom/commit/f0e67378868514e35024dc4f3b4576a913c0365c))

## [0.2.216](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.215...Ekom-v0.2.216) (2026-07-20)


### Features

* **catalog:** add breadcrumb sibling navigation ([#725](https://github.com/Vettvangur/Ekom/issues/725)) ([3734bff](https://github.com/Vettvangur/Ekom/commit/3734bff298b1088d03375c570cd08e474491f55f))

## [0.2.215](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.214...Ekom-v0.2.215) (2026-07-17)


### Bug Fixes

* **tracking:** remove GA4 client ID warning ([#723](https://github.com/Vettvangur/Ekom/issues/723)) ([c8adcd0](https://github.com/Vettvangur/Ekom/commit/c8adcd03c7e1a593ce265da202680d6da6a7eaae))

## [0.2.214](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.213...Ekom-v0.2.214) (2026-07-17)


### Bug Fixes

* **tracking:** prevent duplicate checkout events ([#721](https://github.com/Vettvangur/Ekom/issues/721)) ([7ab6108](https://github.com/Vettvangur/Ekom/commit/7ab61083a5c2fda2331f3061f8d22be6532af256))

## [0.2.213](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.212...Ekom-v0.2.213) (2026-07-17)


### Features

* **tracking:** add checkout tracking events ([#719](https://github.com/Vettvangur/Ekom/issues/719)) ([34f8b9c](https://github.com/Vettvangur/Ekom/commit/34f8b9cfc068e304ae72a42fd33597dc298ff624))

## [0.2.212](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.211...Ekom-v0.2.212) (2026-07-16)


### Bug Fixes

* **tracking:** separate GA4 debug settings ([#717](https://github.com/Vettvangur/Ekom/issues/717)) ([31420f7](https://github.com/Vettvangur/Ekom/commit/31420f7c3161b11af7adf215113a3319985d557d))

## [0.2.211](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.210...Ekom-v0.2.211) (2026-07-16)


### Features

* **tracking:** add GA4 and Meta cart events ([#715](https://github.com/Vettvangur/Ekom/issues/715)) ([baaee16](https://github.com/Vettvangur/Ekom/commit/baaee16b4788a2bbab2b309b3b6950b89be3d680))

## [0.2.210](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.209...Ekom-v0.2.210) (2026-07-16)


### Bug Fixes

* **tracking:** parse GA4 session ids ([#713](https://github.com/Vettvangur/Ekom/issues/713)) ([1fea902](https://github.com/Vettvangur/Ekom/commit/1fea90290fd9e74742f658ab9d47dcf23cfd0dbc))

## [0.2.209](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.208...Ekom-v0.2.209) (2026-07-16)


### Features

* **ekom:** Add more information to response when adding coupon ([#711](https://github.com/Vettvangur/Ekom/issues/711)) ([e59e958](https://github.com/Vettvangur/Ekom/commit/e59e958a5a4f3b1599b474a935b606ad5f89ddb8))

## [0.2.208](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.207...Ekom-v0.2.208) (2026-07-15)


### Features

* **catalog:** improve collection navigation and loading ([#709](https://github.com/Vettvangur/Ekom/issues/709)) ([e7abdbd](https://github.com/Vettvangur/Ekom/commit/e7abdbd77f58104051b17ad8a582c895e5c195db))

## [0.2.207](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.206...Ekom-v0.2.207) (2026-07-14)


### Features

* **cache:** add optional catalog cache seeding ([#707](https://github.com/Vettvangur/Ekom/issues/707)) ([4bb5d0a](https://github.com/Vettvangur/Ekom/commit/4bb5d0aea2c7eb3cee0bcdcfcb3d8773c97b1d7d))

## [0.2.206](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.205...Ekom-v0.2.206) (2026-07-14)


### Bug Fixes

* **catalog:** page large category collections ([#705](https://github.com/Vettvangur/Ekom/issues/705)) ([993d44c](https://github.com/Vettvangur/Ekom/commit/993d44cc647063781e216975b477898e4c705dfe))

## [0.2.205](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.204...Ekom-v0.2.205) (2026-07-14)


### Bug Fixes

* **cache:** exclude unpublished U17 content ([#703](https://github.com/Vettvangur/Ekom/issues/703)) ([3288300](https://github.com/Vettvangur/Ekom/commit/3288300c7c3356d771ef401d626ab5065667f930))

## [0.2.204](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.203...Ekom-v0.2.204) (2026-07-13)


### Features

* **catalog:** use native bulk selection ([#701](https://github.com/Vettvangur/Ekom/issues/701)) ([90321a8](https://github.com/Vettvangur/Ekom/commit/90321a8e39f0c46342266fdca14e1ddae278974a))

## [0.2.203](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.202...Ekom-v0.2.203) (2026-07-13)


### Bug Fixes

* **catalog:** avoid refresh on tab focus ([#699](https://github.com/Vettvangur/Ekom/issues/699)) ([49f8b03](https://github.com/Vettvangur/Ekom/commit/49f8b039d92bf100a3239369943b0785f3e366ba))

## [0.2.202](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.201...Ekom-v0.2.202) (2026-07-13)


### Bug Fixes

* **catalog:** refine custom collection workspace ([#697](https://github.com/Vettvangur/Ekom/issues/697)) ([9c00670](https://github.com/Vettvangur/Ekom/commit/9c00670551e2c88f105bbe4ff5e5293ac82ddc23))

## [0.2.201](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.200...Ekom-v0.2.201) (2026-07-11)


### Features

* **catalog:** add custom collection view ([#693](https://github.com/Vettvangur/Ekom/issues/693)) ([b8d03a6](https://github.com/Vettvangur/Ekom/commit/b8d03a6d35c90e24e679ff212f297ef2d62e547e))

## [0.2.200](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.199...Ekom-v0.2.200) (2026-07-10)


### Bug Fixes

* **variants:** confirm publish with variant changes ([#691](https://github.com/Vettvangur/Ekom/issues/691)) ([aa0cf7a](https://github.com/Vettvangur/Ekom/commit/aa0cf7a0ceda1cf32d308435b85853faf2255b28))

## [0.2.199](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.198...Ekom-v0.2.199) (2026-07-10)


### Bug Fixes

* **variants:** filter title languages by product stores ([#689](https://github.com/Vettvangur/Ekom/issues/689)) ([b95f200](https://github.com/Vettvangur/Ekom/commit/b95f200c93929117dcd612ac69d7c867adc61dfd))

## [0.2.198](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.197...Ekom-v0.2.198) (2026-07-10)


### Bug Fixes

* **variants:** refine variant app behavior ([#687](https://github.com/Vettvangur/Ekom/issues/687)) ([20af0d4](https://github.com/Vettvangur/Ekom/commit/20af0d4621f1f052f284da8c7f4c2fae7b21b916))

## [0.2.197](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.196...Ekom-v0.2.197) (2026-07-10)


### Features

* add core tracking with built-in CookieHub consent ([#458](https://github.com/Vettvangur/Ekom/issues/458)) ([c71ac4b](https://github.com/Vettvangur/Ekom/commit/c71ac4b9fac0933ee96c95e9c547d36ab0c171e3))
* add customer information validation events ([#438](https://github.com/Vettvangur/Ekom/issues/438)) ([b55fc52](https://github.com/Vettvangur/Ekom/commit/b55fc52ed99a89012b9610ae7f4add003b658e9c))
* add payment return callback flow ([#442](https://github.com/Vettvangur/Ekom/issues/442)) ([b41aa3d](https://github.com/Vettvangur/Ekom/commit/b41aa3d3bfb4c2020d4f65e0fc3d2e167f2b5b8f))
* add product variant content app ([#683](https://github.com/Vettvangur/Ekom/issues/683)) ([1bdc007](https://github.com/Vettvangur/Ekom/commit/1bdc0074629d3aa92ab84d90e679a2f02168c436))
* add store group permissions for manager access ([#433](https://github.com/Vettvangur/Ekom/issues/433)) ([3b16b84](https://github.com/Vettvangur/Ekom/commit/3b16b842e37fb8426098a7e49129e712614742da))
* **algolia:** add federated search ([#650](https://github.com/Vettvangur/Ekom/issues/650)) ([320ad43](https://github.com/Vettvangur/Ekom/commit/320ad43f18ac775cc147089d1ca39de74d3b575b))
* **algolia:** add product ranking fields ([#521](https://github.com/Vettvangur/Ekom/issues/521)) ([319ff13](https://github.com/Vettvangur/Ekom/commit/319ff13a5fbd6461130afbdc2556c2da40ed61ef))
* **algolia:** add standalone category indexing and search ([#507](https://github.com/Vettvangur/Ekom/issues/507)) ([5c609a4](https://github.com/Vettvangur/Ekom/commit/5c609a4df94a9c2c225b5b1cf4a9554f9de117f7))
* **algolia:** add variant indexing ([#680](https://github.com/Vettvangur/Ekom/issues/680)) ([9b61bd9](https://github.com/Vettvangur/Ekom/commit/9b61bd9a4864763cd370c629956735ac6a24d4af))
* async catalog ([53ca58e](https://github.com/Vettvangur/Ekom/commit/53ca58e5e78a412087dc5f0ef7a45990b8518c86))
* **checkout:** add payment order items event ([#610](https://github.com/Vettvangur/Ekom/issues/610)) ([5dcccc2](https://github.com/Vettvangur/Ekom/commit/5dcccc259e32775744af8ff3da804826521766e2))
* **coupons:** add discount calculation and coupon tools ([#515](https://github.com/Vettvangur/Ekom/issues/515)) ([db114df](https://github.com/Vettvangur/Ekom/commit/db114dfcb7e962f37911210a28b880dad81d4105))
* get products bu skus api ([c5de28b](https://github.com/Vettvangur/Ekom/commit/c5de28b0a5d19f66c898a0df19fc09807a50e236))
* **manager:** add order actions and consent panel ([#488](https://github.com/Vettvangur/Ekom/issues/488)) ([ca62933](https://github.com/Vettvangur/Ekom/commit/ca6293387cd33a13ea9e7e8c7608afffcd619aae))
* **manager:** edit order customer information ([#545](https://github.com/Vettvangur/Ekom/issues/545)) ([8c8c827](https://github.com/Vettvangur/Ekom/commit/8c8c8278d3bf7d55c981367792cadecf315d210e))
* **manager:** export order lines ([#573](https://github.com/Vettvangur/Ekom/issues/573)) ([0d1dfa2](https://github.com/Vettvangur/Ekom/commit/0d1dfa20b9e5b598106bcebfbf7d964eba129696))
* **order:** add activity log service and manager UI ([#464](https://github.com/Vettvangur/Ekom/issues/464)) ([eced8e5](https://github.com/Vettvangur/Ekom/commit/eced8e5bcf1f389331b1a7ce919186ec8341139b))
* **search:** normalize Examine catalog search ([#519](https://github.com/Vettvangur/Ekom/issues/519)) ([f0410c1](https://github.com/Vettvangur/Ekom/commit/f0410c1b9d374c5fd7b9904c6476cdeca757fa75))
* **u17:** port Ekom manager UI ([#675](https://github.com/Vettvangur/Ekom/issues/675)) ([f6423b1](https://github.com/Vettvangur/Ekom/commit/f6423b123df8ad86e38c82576e255c8c4de87bdd))
* **umbraco:** add Umbraco 17 support ([#664](https://github.com/Vettvangur/Ekom/issues/664)) ([c757fa5](https://github.com/Vettvangur/Ekom/commit/c757fa5686b851d3c58eb80237c7afdeb74bcc71))
* **umbraco:** add Umbraco 17 support ([#666](https://github.com/Vettvangur/Ekom/issues/666)) ([d07ff17](https://github.com/Vettvangur/Ekom/commit/d07ff171f811cee90ba39637da32e2babfc988df))


### Bug Fixes

* Add AllProducts and registration fix ([e1ee926](https://github.com/Vettvangur/Ekom/commit/e1ee9263c502d814b81353b5b13d09dcbc274206))
* add and update cancellation tokens ([077c5a1](https://github.com/Vettvangur/Ekom/commit/077c5a1a50f669541d5193435d21d5c5fe447c52))
* add and update cancellation tokens ([58a4865](https://github.com/Vettvangur/Ekom/commit/58a4865a813de5c9b71d8dc2812f0c94873609a5))
* add optional tracking payload logging ([#466](https://github.com/Vettvangur/Ekom/issues/466)) ([9a3c57b](https://github.com/Vettvangur/Ekom/commit/9a3c57b05b8fcf04bddfb4c1f4b1e7507fd39542))
* add ordernumber in payments settings ([#452](https://github.com/Vettvangur/Ekom/issues/452)) ([2c3b664](https://github.com/Vettvangur/Ekom/commit/2c3b664365d5aea8c834224be27d4387b9ed7e43))
* Add some safety to migration ([23cfc8d](https://github.com/Vettvangur/Ekom/commit/23cfc8d5a7df47912975c80fdd260f6b7e61335b))
* add tracking activity log entries ([#468](https://github.com/Vettvangur/Ekom/issues/468)) ([e1cee7f](https://github.com/Vettvangur/Ekom/commit/e1cee7f81bf1380f96a99b65a230a258972c8354))
* added enum for remove order discount ([#456](https://github.com/Vettvangur/Ekom/issues/456)) ([d766e51](https://github.com/Vettvangur/Ekom/commit/d766e517551b361fa4e78bf7ad99da80af533794))
* algolia category levels added ([#423](https://github.com/Vettvangur/Ekom/issues/423)) ([ec2353b](https://github.com/Vettvangur/Ekom/commit/ec2353be355a632ac6fd599800b71f3dd782389b))
* algolia product index update ([#393](https://github.com/Vettvangur/Ekom/issues/393)) ([d5b7676](https://github.com/Vettvangur/Ekom/commit/d5b76766e93373a682275cfada21b89b1ecb2e0b))
* algolia search feature with a demo in site ([#413](https://github.com/Vettvangur/Ekom/issues/413)) ([0c2480f](https://github.com/Vettvangur/Ekom/commit/0c2480f22227462531cd2bc0341f95b60acbade1))
* **algolia:** add array product property modifier ([#501](https://github.com/Vettvangur/Ekom/issues/501)) ([ddba50e](https://github.com/Vettvangur/Ekom/commit/ddba50ee39bb0782ea8a64ed0e894b791b6089ef))
* **algolia:** stop prefixing indexed urls ([#503](https://github.com/Vettvangur/Ekom/issues/503)) ([09f8ff1](https://github.com/Vettvangur/Ekom/commit/09f8ff1876be8e58cd335f57ad9d845b44773e45))
* **algolia:** support explicit metafield indexing ([#505](https://github.com/Vettvangur/Ekom/issues/505)) ([381054f](https://github.com/Vettvangur/Ekom/commit/381054f3a5d1383ce6fdc5f9126b91afcf90ba86))
* **algolia:** tighten indexed product property values ([#497](https://github.com/Vettvangur/Ekom/issues/497)) ([738e686](https://github.com/Vettvangur/Ekom/commit/738e6861b1138078cb169af63681c293e8d1e76b))
* **algolia:** use highest category ranking ([#523](https://github.com/Vettvangur/Ekom/issues/523)) ([760d9d1](https://github.com/Vettvangur/Ekom/commit/760d9d107cd299a3966028e041de02c8b6a7d71e))
* **algolia:** warn on invalid store domains ([#499](https://github.com/Vettvangur/Ekom/issues/499)) ([d502a14](https://github.com/Vettvangur/Ekom/commit/d502a14dc2c87bb2fb790a0ed5a2f082dca791e5))
* allow manager access when no store permissions are configured ([#444](https://github.com/Vettvangur/Ekom/issues/444)) ([edb5fb4](https://github.com/Vettvangur/Ekom/commit/edb5fb484b712b0ce058df15197a54863f18b61b))
* append metafield update ([6445a50](https://github.com/Vettvangur/Ekom/commit/6445a50c9c2ff3ff582f81438689acfaa5cfe140))
* append metafield update ([1c11d47](https://github.com/Vettvangur/Ekom/commit/1c11d47429ccccefa6c5ff555849d6f47c292679))
* avoid manager order status dirty prompts ([#446](https://github.com/Vettvangur/Ekom/issues/446)) ([fc5914c](https://github.com/Vettvangur/Ekom/commit/fc5914cdca75336491cbf15de629610095e0e898))
* avoid reloading analytics charts on top products paging ([#436](https://github.com/Vettvangur/Ekom/issues/436)) ([12cc478](https://github.com/Vettvangur/Ekom/commit/12cc478378372c456c41105cdb12c2b4416d0dfe))
* cached endpoints in property editor ([c85575d](https://github.com/Vettvangur/Ekom/commit/c85575d183f49cbc2339042dbed784d5ffbbce03))
* cached endpoints in property editor ([f5ec150](https://github.com/Vettvangur/Ekom/commit/f5ec150806b079778c171ba63e89994a93c9e8be))
* cancellationtoken to get variants async, change sync to async event ([101b29b](https://github.com/Vettvangur/Ekom/commit/101b29b9299372ac0b7af4da715eb476be673410))
* cancellationtoken to get variants async, change sync to async event ([2411e29](https://github.com/Vettvangur/Ekom/commit/2411e29920571ab7e4182e103416729a2f03bbd3))
* **catalog:** extract product query filters ([#563](https://github.com/Vettvangur/Ekom/issues/563)) ([39c1f70](https://github.com/Vettvangur/Ekom/commit/39c1f70811cfc8c52e3f015260e1369e188e3128))
* **catalog:** make categories filterable ([#567](https://github.com/Vettvangur/Ekom/issues/567)) ([f7ca722](https://github.com/Vettvangur/Ekom/commit/f7ca7223d5ebca716b81287ae828386ef3c1acad))
* change valuetask to task, add getVariant async ([6150dca](https://github.com/Vettvangur/Ekom/commit/6150dca91e0254807851f632394c8830faee0c0b))
* change valuetask to task, add getVariant async ([7bd134b](https://github.com/Vettvangur/Ekom/commit/7bd134b8bd33089c5c0492625ab58bddd294b8d0))
* **checkout:** add VAT to payment order item ([#616](https://github.com/Vettvangur/Ekom/issues/616)) ([2bd8950](https://github.com/Vettvangur/Ekom/commit/2bd8950a7c95e52de95e4a7da9eb7cfc22b126fa))
* **checkout:** resolve payment return URLs by culture ([#559](https://github.com/Vettvangur/Ekom/issues/559)) ([dc446d1](https://github.com/Vettvangur/Ekom/commit/dc446d16e61989bd4310a344d7097018fcb4aee1))
* **coupons:** add mark used action ([#640](https://github.com/Vettvangur/Ekom/issues/640)) ([ac23a94](https://github.com/Vettvangur/Ekom/commit/ac23a9412d97a62ec5fa5f29195f7324152ba4d0))
* **coupons:** allow event settings when removing coupon ([#626](https://github.com/Vettvangur/Ekom/issues/626)) ([9ab6028](https://github.com/Vettvangur/Ekom/commit/9ab6028db013788ce651e5f01ffa996a1f028c19))
* discount will now work also on related categories ([#397](https://github.com/Vettvangur/Ekom/issues/397)) ([8e8c206](https://github.com/Vettvangur/Ekom/commit/8e8c206839515e87058a761762af153daa1cae84))
* **discounts:** add discount stock update action ([#636](https://github.com/Vettvangur/Ekom/issues/636)) ([c349a10](https://github.com/Vettvangur/Ekom/commit/c349a105b372c721fb1240725d2476c5a1f87f84))
* **discounts:** run async event from sync path ([#569](https://github.com/Vettvangur/Ekom/issues/569)) ([3ba3a06](https://github.com/Vettvangur/Ekom/commit/3ba3a06581544873746a6ec5a93d4ce94d7773d2))
* **discounts:** support async applicable discount events ([#565](https://github.com/Vettvangur/Ekom/issues/565)) ([0291560](https://github.com/Vettvangur/Ekom/commit/0291560901485e97433ec0abf7d8d9161e6d7eba))
* Ekom - Order customer email change. Rate Limit. Klaviyo - Tracki… ([f6d8266](https://github.com/Vettvangur/Ekom/commit/f6d82663cc1108da7eb87117b9adb7d639156fd8))
* Ekom - Order customer email change. Rate Limit. Klaviyo - Tracking service ([9fd10bf](https://github.com/Vettvangur/Ekom/commit/9fd10bf99ed68c89b33b6da318cf55c5c23a5e12))
* ekom manager, search by product sku, chart and performance fixes ([#431](https://github.com/Vettvangur/Ekom/issues/431)) ([ef17d95](https://github.com/Vettvangur/Ekom/commit/ef17d95ca48eca72b6d581f6d82ac469245351c4))
* ekom, remove request limit. klaviyo, add to background thread ([3d17025](https://github.com/Vettvangur/Ekom/commit/3d17025e4c1408c77668d9b85f3d653b9314726e))
* ekom: adding cancellation tokens, klaviyo: update ekom version ([9b173b5](https://github.com/Vettvangur/Ekom/commit/9b173b5421d5ed2835901aa39df964ea41531f5a))
* ekom: adding cancellation tokens, klaviyo: update ekom version ([f0b732c](https://github.com/Vettvangur/Ekom/commit/f0b732c6bfacb68b4ab00c2004a19b4b8ed9366b))
* **ekom:** trigger package release for CI dependencies ([#670](https://github.com/Vettvangur/Ekom/issues/670)) ([15dfd63](https://github.com/Vettvangur/Ekom/commit/15dfd6369a53518dc48f8db2894fd7733cce99ac))
* ensure create table runs for sqllite ([68ea58c](https://github.com/Vettvangur/Ekom/commit/68ea58c064e7606ef773583aca61a255d94a0f81))
* ensure create table runs for sqllite ([18931b4](https://github.com/Vettvangur/Ekom/commit/18931b4a84e7a7365c57846f423905a7d2152b5e))
* ensure node exist - Cultures with repeatable textstrings in store ([49f67e4](https://github.com/Vettvangur/Ekom/commit/49f67e44b9686b3f96866bfa5307fc8f97772a50))
* ensure node exist - Cultures with repeatable textstrings in store ([7894433](https://github.com/Vettvangur/Ekom/commit/78944339a3381d1b3717706b14700e2606a8a104))
* **events:** run async hooks from sync paths ([#571](https://github.com/Vettvangur/Ekom/issues/571)) ([ac298be](https://github.com/Vettvangur/Ekom/commit/ac298bea4c40203d9483350c78a580055443cf74))
* filter async event, started checkout event change ([6ad3d4d](https://github.com/Vettvangur/Ekom/commit/6ad3d4dc1e1a9c5c50d8fb7f420702a175695c92))
* filter async event, started checkout event change ([3c8ede2](https://github.com/Vettvangur/Ekom/commit/3c8ede2438effdc7ae738f05a197baccf16e3753))
* fix cache when category is moved ([5b6c16c](https://github.com/Vettvangur/Ekom/commit/5b6c16cd62647b186e6f74239646c17263d76232))
* fix cache when category is moved ([307249d](https://github.com/Vettvangur/Ekom/commit/307249df41f082cd1ef238da5b8685c402f6a3ef))
* fix culture interface on stores ([b16123f](https://github.com/Vettvangur/Ekom/commit/b16123fd20fc98122ed60c5e3d874f4e1e137d3c))
* fix culture interface on stores ([8a00f10](https://github.com/Vettvangur/Ekom/commit/8a00f10a68a6e3bad0ebed3b052b6cd4c9936789))
* Fix Klaviyo feed culture context ([#551](https://github.com/Vettvangur/Ekom/issues/551)) ([586534d](https://github.com/Vettvangur/Ekom/commit/586534d99545e2d172b923715d825d1c0e1bac67))
* form-malformed ([#429](https://github.com/Vettvangur/Ekom/issues/429)) ([d8bedeb](https://github.com/Vettvangur/Ekom/commit/d8bedebc7c79f80446963c11294ad163ed7ff832))
* fux cultureInfo Parent recursive ([17af8fa](https://github.com/Vettvangur/Ekom/commit/17af8faaeb176ca5e7fe6ab4a1ce78880e9c5880))
* fux cultureInfo Parent recursive ([c09076f](https://github.com/Vettvangur/Ekom/commit/c09076f090f8ac9d7b3689ca2b5711b13abf46d0))
* get by route api in content finder ([d1f6995](https://github.com/Vettvangur/Ekom/commit/d1f69958324d25d8ed789a03d110cd6846ecc3cf))
* get by route async faster ([e545448](https://github.com/Vettvangur/Ekom/commit/e545448c3ccdcf142c0fa7d836d7f44814b7c210))
* get by route async faster ([44e34eb](https://github.com/Vettvangur/Ekom/commit/44e34eb99bce36925d2348513542bbb4c1f70a35))
* get category and product by route ([db72b48](https://github.com/Vettvangur/Ekom/commit/db72b486a1f5dc43e112d8fc2aba2e168dab2b6a))
* get category and product by route ([3ea7f9e](https://github.com/Vettvangur/Ekom/commit/3ea7f9ea05d9a6c766c20071cad2f16692833dd0))
* guard malformed form requests on /ekom ([#427](https://github.com/Vettvangur/Ekom/issues/427)) ([054e908](https://github.com/Vettvangur/Ekom/commit/054e90802db8ba3ac0efe639ed0e52a1b92a1217))
* handle non-json slugs from Ekom ([#462](https://github.com/Vettvangur/Ekom/issues/462)) ([6e79ccc](https://github.com/Vettvangur/Ekom/commit/6e79cccf251b809953db6383701f74fce61b0d9e))
* ignore on interface level ([d86bc4c](https://github.com/Vettvangur/Ekom/commit/d86bc4c78e85b76e4398cce47026583ef4b59070))
* ignore on interface level ([42fe139](https://github.com/Vettvangur/Ekom/commit/42fe139c5883feae6194f59d61a1da6e04afe35a))
* image with no constructor ([9df2c18](https://github.com/Vettvangur/Ekom/commit/9df2c18f77453a4f241d8bda7a6b2228c62e17d2))
* image with no constructor ([41d1773](https://github.com/Vettvangur/Ekom/commit/41d1773eebd54542794882c64329731f6ca087ec))
* image with no constructor ([32120f6](https://github.com/Vettvangur/Ekom/commit/32120f6daa124ea4f42d8c0a7fbbd881e7b6c46f))
* import saved enable backorder ([#417](https://github.com/Vettvangur/Ekom/issues/417)) ([6dfc43f](https://github.com/Vettvangur/Ekom/commit/6dfc43f1037686202a13d5f8d748f458d7357b2e))
* import, infinite loop ([#421](https://github.com/Vettvangur/Ekom/issues/421)) ([3efef6e](https://github.com/Vettvangur/Ekom/commit/3efef6e2767ddcf832e73908bbbf70d35cbe60f9))
* **import:** handle recycle bin product sync ([#646](https://github.com/Vettvangur/Ekom/issues/646)) ([6bf5bfe](https://github.com/Vettvangur/Ekom/commit/6bf5bfea1213e9a028cf4f2e04ae82ffb5d1547c))
* **import:** improve category import performance ([#511](https://github.com/Vettvangur/Ekom/issues/511)) ([caa5f2c](https://github.com/Vettvangur/Ekom/commit/caa5f2c8f5a9725e1067ce2065028b88f54f9b87))
* **import:** preserve product category picker ([#599](https://github.com/Vettvangur/Ekom/issues/599)) ([1c1a609](https://github.com/Vettvangur/Ekom/commit/1c1a609c59cec73799fbd3e841d73fc4ef01b9e1))
* **import:** skip recycle bin products ([#644](https://github.com/Vettvangur/Ekom/issues/644)) ([857d523](https://github.com/Vettvangur/Ekom/commit/857d523b7cbb604feff58d1fdc6ad5346e0e2a01))
* improve Ekom stability and contributor guidance ([#391](https://github.com/Vettvangur/Ekom/issues/391)) ([2f146b5](https://github.com/Vettvangur/Ekom/commit/2f146b5d9fd9a018c072949c08a16a567a0ed898))
* improve order tracking capture and manager view ([#478](https://github.com/Vettvangur/Ekom/issues/478)) ([6fd4e31](https://github.com/Vettvangur/Ekom/commit/6fd4e31201162f0d1ffbc636425573d90230423d))
* improve tracking capture and manager view ([#480](https://github.com/Vettvangur/Ekom/issues/480)) ([bef7146](https://github.com/Vettvangur/Ekom/commit/bef714659fd1df6de4cf589acaddd1ab9a37fbcf))
* improve tracking error activity logs ([#474](https://github.com/Vettvangur/Ekom/issues/474)) ([e03d8dd](https://github.com/Vettvangur/Ekom/commit/e03d8dddccfdaf21dd96d40621cada98de06b1c5))
* IServiceScope leak in ProductSearchAsync ([fb1971e](https://github.com/Vettvangur/Ekom/commit/fb1971e2d277ab80977af0e9f5833704e7bc8752))
* IServiceScope leak in ProductSearchAsync ([bd1d74e](https://github.com/Vettvangur/Ekom/commit/bd1d74e3d6dac8b2021645e5a61f1998fb9de6f8))
* issue in variant cache when sorting, created duplicates ([6fc457e](https://github.com/Vettvangur/Ekom/commit/6fc457e0fe5c1893d70a3eddefc94ab77c0c387e))
* issue in variant cache when sorting, created duplicates ([75dd63e](https://github.com/Vettvangur/Ekom/commit/75dd63e10bd5c135da728eed34a92efac4ff6cba))
* klaviyo profile service ([731449e](https://github.com/Vettvangur/Ekom/commit/731449e40ba0a870c6289559a9daf84ead558706))
* klaviyo profile service ([e5deb75](https://github.com/Vettvangur/Ekom/commit/e5deb75f6310072175063d625a35ee952f9d050c))
* klaviyo updates and ekom original price refactor ([419fef4](https://github.com/Vettvangur/Ekom/commit/419fef40a52c4155bab0cb108923844237bd8bb7))
* klaviyo updates and ekom original price refactor ([8cdab69](https://github.com/Vettvangur/Ekom/commit/8cdab69c6e14afc3679a3815160013002670abc3))
* klaviyo, add dates in events to be able to debug timestamps ([#401](https://github.com/Vettvangur/Ekom/issues/401)) ([1c939e2](https://github.com/Vettvangur/Ekom/commit/1c939e2a294b62d47bb19419c3861710d14648d8))
* klaviyo, update placed order date ([#399](https://github.com/Vettvangur/Ekom/issues/399)) ([94f5d26](https://github.com/Vettvangur/Ekom/commit/94f5d26afad5a2d658424edd161618e4b62b3d50))
* **klaviyo:** add formatted order VAT total ([#612](https://github.com/Vettvangur/Ekom/issues/612)) ([6113c21](https://github.com/Vettvangur/Ekom/commit/6113c21aed762c1ff46b282ff5a012a06a8c6408))
* **klaviyo:** resolve feed URLs by request culture ([#660](https://github.com/Vettvangur/Ekom/issues/660)) ([27052d7](https://github.com/Vettvangur/Ekom/commit/27052d7b381861fd4ccd13bc0f8fc8ee2891bb19))
* Linq optimizations ([#386](https://github.com/Vettvangur/Ekom/issues/386)) ([bff6260](https://github.com/Vettvangur/Ekom/commit/bff626031f670ac061b67a844be3e51c2d97b845))
* lock get orderasync ([74c87bd](https://github.com/Vettvangur/Ekom/commit/74c87bdb5be6eb04d16af012918a5dc629351681))
* lock get orderasync ([27e7f51](https://github.com/Vettvangur/Ekom/commit/27e7f51eba320df099d255bd8404607bedad08ba))
* make catalog search async and improve algolia search ([#517](https://github.com/Vettvangur/Ekom/issues/517)) ([9e7048e](https://github.com/Vettvangur/Ekom/commit/9e7048e755ab931b7100304e98d4cc5842b51e00))
* Make providers async ([385efe4](https://github.com/Vettvangur/Ekom/commit/385efe4e08b5dc0dc43517c9b328c1b7ecdf49b8))
* Make providers async ([9194aa2](https://github.com/Vettvangur/Ekom/commit/9194aa27253578ee13a965b1cdd3d1b1dd133878))
* **manager:** export all filtered orders ([#593](https://github.com/Vettvangur/Ekom/issues/593)) ([be30b01](https://github.com/Vettvangur/Ekom/commit/be30b011742ea10a43307e998b38b3af2da1d2cd))
* **manager:** export order lines server-side ([#596](https://github.com/Vettvangur/Ekom/issues/596)) ([f9823fd](https://github.com/Vettvangur/Ekom/commit/f9823fd914a6727db1a26b0c2fcc1025247d33b0))
* **manager:** format date filter queries ([#583](https://github.com/Vettvangur/Ekom/issues/583)) ([3a937b6](https://github.com/Vettvangur/Ekom/commit/3a937b634a929a9d765a5d98970b2476fa03f874))
* **manager:** handle legacy order discount data ([#601](https://github.com/Vettvangur/Ekom/issues/601)) ([ee049c1](https://github.com/Vettvangur/Ekom/commit/ee049c135eae365a4191b937e699fb6f177bb484))
* **manager:** refresh order actions on order switch ([#607](https://github.com/Vettvangur/Ekom/issues/607)) ([d9cb9f6](https://github.com/Vettvangur/Ekom/commit/d9cb9f690a247bef35a3be8575424649f97c9689))
* **manager:** show order action refresh feedback ([#509](https://github.com/Vettvangur/Ekom/issues/509)) ([bf67f6b](https://github.com/Vettvangur/Ekom/commit/bf67f6b3d03a0991f9e59791aea8516e237ccafc))
* **manager:** use order list currencies ([#595](https://github.com/Vettvangur/Ekom/issues/595)) ([f8d68a1](https://github.com/Vettvangur/Ekom/commit/f8d68a18aaba7d2ad5c22ecbdd030afbf9892eb7))
* merge versions ([6f0580b](https://github.com/Vettvangur/Ekom/commit/6f0580b209a7f770df4aad345040a54ac5daba67))
* optimize sync ([#415](https://github.com/Vettvangur/Ekom/issues/415)) ([236095b](https://github.com/Vettvangur/Ekom/commit/236095bdb4ecfe50442ab9709af3351fe2b5190f))
* **order:** deserialize top-level discount amounts ([#605](https://github.com/Vettvangur/Ekom/issues/605)) ([f3462c4](https://github.com/Vettvangur/Ekom/commit/f3462c44f4f9a99372a7a0e2c169ad37dc0d5f5c))
* orderline in addedorderline event, checkout started klaviyo event ([96ed4e2](https://github.com/Vettvangur/Ekom/commit/96ed4e244e53c983c6ec72038aab389f6e066b91))
* orderline in addedorderline event, checkout started klaviyo event ([dc39ba6](https://github.com/Vettvangur/Ekom/commit/dc39ba6e6522de78258e6fde12cb314615e01624))
* **order:** parse comma decimal vat rates ([#634](https://github.com/Vettvangur/Ekom/issues/634)) ([52adffc](https://github.com/Vettvangur/Ekom/commit/52adffc000d851fc971126e83ad60d06d3d0b43a))
* **order:** preserve orderline event order info ([#628](https://github.com/Vettvangur/Ekom/issues/628)) ([da51987](https://github.com/Vettvangur/Ekom/commit/da51987df853b28ae274677332c4a2e1eea3c5d2))
* **order:** preserve updated orderline event changes ([#630](https://github.com/Vettvangur/Ekom/issues/630)) ([8434414](https://github.com/Vettvangur/Ekom/commit/84344148dcb21d89f8169b95bc7320385c560ccd))
* **order:** respect event flag on line updates ([#589](https://github.com/Vettvangur/Ekom/issues/589)) ([12461a7](https://github.com/Vettvangur/Ekom/commit/12461a76414c99682fd4dc645db2d7a268c17b4e))
* **order:** skip no-op status updates and pass cancellation ([#495](https://github.com/Vettvangur/Ekom/issues/495)) ([cb6e5e4](https://github.com/Vettvangur/Ekom/commit/cb6e5e488558a1a23ee87cebda812bce50a35b0f))
* **order:** use provided order for coupon code ([#587](https://github.com/Vettvangur/Ekom/issues/587)) ([2819a21](https://github.com/Vettvangur/Ekom/commit/2819a21b440e9a1dd685fac6d05d263bb8c5e029))
* **order:** use variant discounts on order lines ([#585](https://github.com/Vettvangur/Ekom/issues/585)) ([c12be0d](https://github.com/Vettvangur/Ekom/commit/c12be0dad69fa373a575623fa8f89855d1981e24))
* **order:** validate order culture by store ([#632](https://github.com/Vettvangur/Ekom/issues/632)) ([d52ddbe](https://github.com/Vettvangur/Ekom/commit/d52ddbe4187df9b7b5e1efbd029c1dbc6222c7fc))
* original price as helper ([01ea998](https://github.com/Vettvangur/Ekom/commit/01ea99898e2badeb949151ddded732808ab0dcf0))
* original price as helper ([721eac4](https://github.com/Vettvangur/Ekom/commit/721eac49f79c0f7bf9eb2ea2165cc00c3240b689))
* **payments:** update package versions ([#614](https://github.com/Vettvangur/Ekom/issues/614)) ([21800dc](https://github.com/Vettvangur/Ekom/commit/21800dcf499aeb20b42990e14d0e2e51c87d880c))
* **payments:** update payment packages ([#577](https://github.com/Vettvangur/Ekom/issues/577)) ([acc9adb](https://github.com/Vettvangur/Ekom/commit/acc9adb1ce51a1bdc1bc9c88253b6fda7ca6e8de))
* **payments:** update provider packages ([#624](https://github.com/Vettvangur/Ekom/issues/624)) ([d6d3c59](https://github.com/Vettvangur/Ekom/commit/d6d3c59308fb852cd70bd353f87299caefc456a8))
* **payments:** update provider packages ([#656](https://github.com/Vettvangur/Ekom/issues/656)) ([ceab137](https://github.com/Vettvangur/Ekom/commit/ceab137d52bdd52fb4d094053f143a3dc2a3b252))
* **payments:** update provider packages ([#662](https://github.com/Vettvangur/Ekom/issues/662)) ([bc63e58](https://github.com/Vettvangur/Ekom/commit/bc63e58bcdf27ec29472ba55e4678e4084ad6896))
* preserve attribution for anonymous purchases ([#472](https://github.com/Vettvangur/Ekom/issues/472)) ([b67a6ab](https://github.com/Vettvangur/Ekom/commit/b67a6abd49ae45911b11015480a209910786e30f))
* Prevent Null customPaymentData error ([#389](https://github.com/Vettvangur/Ekom/issues/389)) ([d2b8301](https://github.com/Vettvangur/Ekom/commit/d2b8301cf1c89aadf5bc3cd6e362aaee069a64da))
* **price-cache:** add async generation event ([#549](https://github.com/Vettvangur/Ekom/issues/549)) ([38f313e](https://github.com/Vettvangur/Ekom/commit/38f313e371369b8e11c97c1e83e9b04636bbeced))
* product cache issues fixed with categories.  Added orderlines to order settings ([f47f769](https://github.com/Vettvangur/Ekom/commit/f47f769f03c98ec3e1e2be174895a31e7dca5a6d))
* **product:** harden primary variant fallback ([#493](https://github.com/Vettvangur/Ekom/issues/493)) ([7a29c8f](https://github.com/Vettvangur/Ekom/commit/7a29c8fd0d38230f7375cad54877ced15e444ada))
* **product:** honor configured primary variant ([#491](https://github.com/Vettvangur/Ekom/issues/491)) ([0cf7777](https://github.com/Vettvangur/Ekom/commit/0cf7777ed166d12e4d6981c6d995cc68a66d8284))
* **product:** use variants for availability ([#603](https://github.com/Vettvangur/Ekom/issues/603)) ([27f0242](https://github.com/Vettvangur/Ekom/commit/27f02420dcff67cddf5ca5ed95101ad0b5c1176f))
* reduce backoffice language/store fetches ([21349e5](https://github.com/Vettvangur/Ekom/commit/21349e5c59932f29c148923c32a14048c9517cda))
* reduce backoffice language/store fetches ([307f72d](https://github.com/Vettvangur/Ekom/commit/307f72d138241ec28c2c6ee013e458f33156df6f))
* remove coupon discounts without clearing manual discounts ([#454](https://github.com/Vettvangur/Ekom/issues/454)) ([f5d6dba](https://github.com/Vettvangur/Ekom/commit/f5d6dba9a702917a8d31619f1af597514d968728))
* remove if statement around restore in import. update klaviyo eko… ([d1db770](https://github.com/Vettvangur/Ekom/commit/d1db7703e481e51cc8a33adc16d3794d40159aa3))
* remove if statement around restore in import. update klaviyo ekom version ([16dbe78](https://github.com/Vettvangur/Ekom/commit/16dbe784d1144694d0d2afeaa2608bf209d9715a))
* remove ignore on variantgroups on product ([ab00e7e](https://github.com/Vettvangur/Ekom/commit/ab00e7ebe3d7089fc2ce62db0b4d50006b7eb33d))
* remove ignore on variantgroups on product ([d8a6f3a](https://github.com/Vettvangur/Ekom/commit/d8a6f3a98183bf10bf8536ae9f2f086b70eb4c68))
* remove json log error line for order data ([ce55c5c](https://github.com/Vettvangur/Ekom/commit/ce55c5cf8d7b3fe425cf04dd328c7696824b0540))
* remove json log error line for order data ([3332534](https://github.com/Vettvangur/Ekom/commit/333253427a0310eeca8feefa06535213fd5f1b32))
* remove scoped service from singleton ([86b49bd](https://github.com/Vettvangur/Ekom/commit/86b49bd5e171645705e55328a86c9775d9ca9920))
* remove scoped service from singleton ([9dddf56](https://github.com/Vettvangur/Ekom/commit/9dddf569fb5f538bfd1abdff8498598a74f3374d))
* restore order updates and sample variants ([#513](https://github.com/Vettvangur/Ekom/issues/513)) ([fd1fe1d](https://github.com/Vettvangur/Ekom/commit/fd1fe1da75a05ed94dde1b45f0a0359787eec00e))
* restore products from recyclebin in import. ([4d13f6e](https://github.com/Vettvangur/Ekom/commit/4d13f6ecca486b5a0eaa30903718bfb47ab9ee55))
* restore products from recyclebin in import. ([4b3be3b](https://github.com/Vettvangur/Ekom/commit/4b3be3bc15fd382d6c67b77c6c91a4d2005cbf24))
* send anonymous purchase events without tracking data ([#470](https://github.com/Vettvangur/Ekom/issues/470)) ([6c8e489](https://github.com/Vettvangur/Ekom/commit/6c8e4893f4c6320e20efdd0137aa733ac03d6f7f))
* **shipping:** validate ranges after discounts ([#533](https://github.com/Vettvangur/Ekom/issues/533)) ([43b0ebb](https://github.com/Vettvangur/Ekom/commit/43b0ebb25fa3eb9d363067cf16446b2e6e93141d))
* show order tracking details in manager ([#476](https://github.com/Vettvangur/Ekom/issues/476)) ([20601d4](https://github.com/Vettvangur/Ekom/commit/20601d45df224744b91f743bb2ceb3ea2161590d))
* skip migrations when sql lite ([5603207](https://github.com/Vettvangur/Ekom/commit/56032071d9677e9ace27849c109b3a8b9ff0023c))
* sql lite support ([6a6cbaa](https://github.com/Vettvangur/Ekom/commit/6a6cbaaf4e2af09a6d4322b7426002e740b82417))
* sql lite support ([3d228d5](https://github.com/Vettvangur/Ekom/commit/3d228d52fcec61ea0e29145f8f1f61d13c448b8a))
* stock buffer fallback ([#622](https://github.com/Vettvangur/Ekom/issues/622)) ([ea14a8d](https://github.com/Vettvangur/Ekom/commit/ea14a8dc60df30ae450bc49dd2cf19213a351a7e))
* **stock:** apply buffer to non-variant products ([#654](https://github.com/Vettvangur/Ekom/issues/654)) ([6d0dd90](https://github.com/Vettvangur/Ekom/commit/6d0dd9031b1434df6eb617c8e4a1a2a223e20f61))
* **stock:** filter editor stores by product ([#527](https://github.com/Vettvangur/Ekom/issues/527)) ([d68b1bc](https://github.com/Vettvangur/Ekom/commit/d68b1bc045d70236bb68fc48d0a92d8e9781ca92))
* **stock:** include details in stock exception ([#579](https://github.com/Vettvangur/Ekom/issues/579)) ([c816343](https://github.com/Vettvangur/Ekom/commit/c8163430f3a07bde422eea05a2e628022c24fe9f))
* **stock:** resolve buffer values dynamically ([#620](https://github.com/Vettvangur/Ekom/issues/620)) ([620177f](https://github.com/Vettvangur/Ekom/commit/620177f055a5ad18ea8b69d4f54a7a8bae4c33f4))
* **stock:** use configured stock buffer fallback ([#618](https://github.com/Vettvangur/Ekom/issues/618)) ([2fdac21](https://github.com/Vettvangur/Ekom/commit/2fdac2140b7610de2d003db4e659e9b456e4b06e))
* **stock:** use explicit store stock lookups ([#575](https://github.com/Vettvangur/Ekom/issues/575)) ([3cdf627](https://github.com/Vettvangur/Ekom/commit/3cdf62793c7e9499f3c15999d96344a01903ffc4))
* **stock:** use order store in checkout ([#591](https://github.com/Vettvangur/Ekom/issues/591)) ([9bb6fa2](https://github.com/Vettvangur/Ekom/commit/9bb6fa2379777bf7973198a69212bcd985621826))
* **stock:** use store alias for stock checks ([#581](https://github.com/Vettvangur/Ekom/issues/581)) ([6b82770](https://github.com/Vettvangur/Ekom/commit/6b8277082981707064a9b611bbbab82573fcda8e))
* **tracking:** preserve consented attribution across visits ([#482](https://github.com/Vettvangur/Ekom/issues/482)) ([68a49e8](https://github.com/Vettvangur/Ekom/commit/68a49e89baca343f268f570b2cf2a2d932379b00))
* **tracking:** skip silent meta events without consent ([#484](https://github.com/Vettvangur/Ekom/issues/484)) ([d0ab4a0](https://github.com/Vettvangur/Ekom/commit/d0ab4a0d5a5b28b5409d89483ee117e0d438adb8))
* **tracking:** support CookieHub category consent ([#486](https://github.com/Vettvangur/Ekom/issues/486)) ([bac6898](https://github.com/Vettvangur/Ekom/commit/bac6898d47f17eb484fe09b5df79ab6fa7408ec9))
* **umbraco:** resolve wrapped rte local links ([#648](https://github.com/Vettvangur/Ekom/issues/648)) ([0940610](https://github.com/Vettvangur/Ekom/commit/09406104ef98c8189832962a309a98b9c0754333))
* **umbraco:** use decimal VAT fields ([#541](https://github.com/Vettvangur/Ekom/issues/541)) ([c7f9647](https://github.com/Vettvangur/Ekom/commit/c7f96478f18fb6e3d0bd6507c10b03eaca01a8fd))
* update db factory with sql lite support ([bacde8b](https://github.com/Vettvangur/Ekom/commit/bacde8b50c2bf3253743b44e008b0aa8ab5a47b1))
* update db factory with sql lite support ([2fe0093](https://github.com/Vettvangur/Ekom/commit/2fe0093c066abd589f0775f07bff0cdd337cf83e))
* update search catalog ([20d4970](https://github.com/Vettvangur/Ekom/commit/20d49703244653229500e5a3ba938d3860d715f6))
* update search catalog ([b43e824](https://github.com/Vettvangur/Ekom/commit/b43e824667b7f5741a3f70174157d10fd2cb931c))
* **vat:** parse rates using invariant culture ([#543](https://github.com/Vettvangur/Ekom/issues/543)) ([f567af6](https://github.com/Vettvangur/Ekom/commit/f567af695342bb8a984a731b0ac27294f3dbac06))


### Performance Improvements

* **u17:** optimize node cache mapping ([#673](https://github.com/Vettvangur/Ekom/issues/673)) ([e30ba7a](https://github.com/Vettvangur/Ekom/commit/e30ba7a972f3fad66cc3569216c1b689befb3d35))

## [0.2.195](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.194...Ekom-v0.2.195) (2026-07-10)


### Features

* add product variant content app ([#683](https://github.com/Vettvangur/Ekom/issues/683)) ([1bdc007](https://github.com/Vettvangur/Ekom/commit/1bdc0074629d3aa92ab84d90e679a2f02168c436))
* **algolia:** add variant indexing ([#680](https://github.com/Vettvangur/Ekom/issues/680)) ([9b61bd9](https://github.com/Vettvangur/Ekom/commit/9b61bd9a4864763cd370c629956735ac6a24d4af))

## [0.2.194](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.193...Ekom-v0.2.194) (2026-07-08)


### Features

* **u17:** port Ekom manager UI ([#675](https://github.com/Vettvangur/Ekom/issues/675)) ([f6423b1](https://github.com/Vettvangur/Ekom/commit/f6423b123df8ad86e38c82576e255c8c4de87bdd))

## [0.2.193](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.192...Ekom-v0.2.193) (2026-07-08)


### Performance Improvements

* **u17:** optimize node cache mapping ([#673](https://github.com/Vettvangur/Ekom/issues/673)) ([e30ba7a](https://github.com/Vettvangur/Ekom/commit/e30ba7a972f3fad66cc3569216c1b689befb3d35))

## [0.2.192](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.191...Ekom-v0.2.192) (2026-07-07)


### Bug Fixes

* **ekom:** trigger package release for CI dependencies ([#670](https://github.com/Vettvangur/Ekom/issues/670)) ([15dfd63](https://github.com/Vettvangur/Ekom/commit/15dfd6369a53518dc48f8db2894fd7733cce99ac))

## [0.2.191](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.190...Ekom-v0.2.191) (2026-07-07)


### Features

* **umbraco:** add Umbraco 17 support ([#666](https://github.com/Vettvangur/Ekom/issues/666)) ([d07ff17](https://github.com/Vettvangur/Ekom/commit/d07ff171f811cee90ba39637da32e2babfc988df))

## [0.2.190](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.189...Ekom-v0.2.190) (2026-07-07)


### Features

* **umbraco:** add Umbraco 17 support ([#664](https://github.com/Vettvangur/Ekom/issues/664)) ([c757fa5](https://github.com/Vettvangur/Ekom/commit/c757fa5686b851d3c58eb80237c7afdeb74bcc71))

## [0.2.189](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.188...Ekom-v0.2.189) (2026-07-07)


### Bug Fixes

* **payments:** update provider packages ([#662](https://github.com/Vettvangur/Ekom/issues/662)) ([bc63e58](https://github.com/Vettvangur/Ekom/commit/bc63e58bcdf27ec29472ba55e4678e4084ad6896))

## [0.2.188](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.187...Ekom-v0.2.188) (2026-07-06)


### Bug Fixes

* **klaviyo:** resolve feed URLs by request culture ([#660](https://github.com/Vettvangur/Ekom/issues/660)) ([27052d7](https://github.com/Vettvangur/Ekom/commit/27052d7b381861fd4ccd13bc0f8fc8ee2891bb19))

## [0.2.187](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.186...Ekom-v0.2.187) (2026-07-02)


### Bug Fixes

* **payments:** update provider packages ([#656](https://github.com/Vettvangur/Ekom/issues/656)) ([ceab137](https://github.com/Vettvangur/Ekom/commit/ceab137d52bdd52fb4d094053f143a3dc2a3b252))

## [0.2.186](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.185...Ekom-v0.2.186) (2026-07-01)


### Bug Fixes

* **stock:** apply buffer to non-variant products ([#654](https://github.com/Vettvangur/Ekom/issues/654)) ([6d0dd90](https://github.com/Vettvangur/Ekom/commit/6d0dd9031b1434df6eb617c8e4a1a2a223e20f61))

## [0.2.185](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.184...Ekom-v0.2.185) (2026-06-28)


### Features

* **algolia:** add federated search ([#650](https://github.com/Vettvangur/Ekom/issues/650)) ([320ad43](https://github.com/Vettvangur/Ekom/commit/320ad43f18ac775cc147089d1ca39de74d3b575b))

## [0.2.184](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.183...Ekom-v0.2.184) (2026-06-25)


### Bug Fixes

* **umbraco:** resolve wrapped rte local links ([#648](https://github.com/Vettvangur/Ekom/issues/648)) ([0940610](https://github.com/Vettvangur/Ekom/commit/09406104ef98c8189832962a309a98b9c0754333))

## [0.2.183](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.182...Ekom-v0.2.183) (2026-06-25)


### Bug Fixes

* **import:** handle recycle bin product sync ([#646](https://github.com/Vettvangur/Ekom/issues/646)) ([6bf5bfe](https://github.com/Vettvangur/Ekom/commit/6bf5bfea1213e9a028cf4f2e04ae82ffb5d1547c))

## [0.2.182](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.181...Ekom-v0.2.182) (2026-06-24)


### Bug Fixes

* **import:** skip recycle bin products ([#644](https://github.com/Vettvangur/Ekom/issues/644)) ([857d523](https://github.com/Vettvangur/Ekom/commit/857d523b7cbb604feff58d1fdc6ad5346e0e2a01))

## [0.2.181](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.180...Ekom-v0.2.181) (2026-06-23)


### Bug Fixes

* **coupons:** add mark used action ([#640](https://github.com/Vettvangur/Ekom/issues/640)) ([ac23a94](https://github.com/Vettvangur/Ekom/commit/ac23a9412d97a62ec5fa5f29195f7324152ba4d0))

## [0.2.180](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.179...Ekom-v0.2.180) (2026-06-23)


### Bug Fixes

* **discounts:** add discount stock update action ([#636](https://github.com/Vettvangur/Ekom/issues/636)) ([c349a10](https://github.com/Vettvangur/Ekom/commit/c349a105b372c721fb1240725d2476c5a1f87f84))

## [0.2.179](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.178...Ekom-v0.2.179) (2026-06-22)


### Bug Fixes

* **order:** parse comma decimal vat rates ([#634](https://github.com/Vettvangur/Ekom/issues/634)) ([52adffc](https://github.com/Vettvangur/Ekom/commit/52adffc000d851fc971126e83ad60d06d3d0b43a))

## [0.2.178](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.177...Ekom-v0.2.178) (2026-06-09)


### Bug Fixes

* **order:** validate order culture by store ([#632](https://github.com/Vettvangur/Ekom/issues/632)) ([d52ddbe](https://github.com/Vettvangur/Ekom/commit/d52ddbe4187df9b7b5e1efbd029c1dbc6222c7fc))

## [0.2.177](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.176...Ekom-v0.2.177) (2026-06-09)


### Bug Fixes

* **order:** preserve updated orderline event changes ([#630](https://github.com/Vettvangur/Ekom/issues/630)) ([8434414](https://github.com/Vettvangur/Ekom/commit/84344148dcb21d89f8169b95bc7320385c560ccd))

## [0.2.176](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.175...Ekom-v0.2.176) (2026-06-09)


### Bug Fixes

* **order:** preserve orderline event order info ([#628](https://github.com/Vettvangur/Ekom/issues/628)) ([da51987](https://github.com/Vettvangur/Ekom/commit/da51987df853b28ae274677332c4a2e1eea3c5d2))

## [0.2.175](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.174...Ekom-v0.2.175) (2026-06-08)


### Bug Fixes

* **coupons:** allow event settings when removing coupon ([#626](https://github.com/Vettvangur/Ekom/issues/626)) ([9ab6028](https://github.com/Vettvangur/Ekom/commit/9ab6028db013788ce651e5f01ffa996a1f028c19))

## [0.2.174](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.173...Ekom-v0.2.174) (2026-06-08)


### Bug Fixes

* **payments:** update provider packages ([#624](https://github.com/Vettvangur/Ekom/issues/624)) ([d6d3c59](https://github.com/Vettvangur/Ekom/commit/d6d3c59308fb852cd70bd353f87299caefc456a8))

## [0.2.173](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.172...Ekom-v0.2.173) (2026-06-08)


### Bug Fixes

* stock buffer fallback ([#622](https://github.com/Vettvangur/Ekom/issues/622)) ([ea14a8d](https://github.com/Vettvangur/Ekom/commit/ea14a8dc60df30ae450bc49dd2cf19213a351a7e))

## [0.2.172](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.171...Ekom-v0.2.172) (2026-06-08)


### Bug Fixes

* **stock:** resolve buffer values dynamically ([#620](https://github.com/Vettvangur/Ekom/issues/620)) ([620177f](https://github.com/Vettvangur/Ekom/commit/620177f055a5ad18ea8b69d4f54a7a8bae4c33f4))

## [0.2.171](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.170...Ekom-v0.2.171) (2026-06-08)


### Bug Fixes

* **stock:** use configured stock buffer fallback ([#618](https://github.com/Vettvangur/Ekom/issues/618)) ([2fdac21](https://github.com/Vettvangur/Ekom/commit/2fdac2140b7610de2d003db4e659e9b456e4b06e))

## [0.2.170](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.169...Ekom-v0.2.170) (2026-06-07)


### Bug Fixes

* **checkout:** add VAT to payment order item ([#616](https://github.com/Vettvangur/Ekom/issues/616)) ([2bd8950](https://github.com/Vettvangur/Ekom/commit/2bd8950a7c95e52de95e4a7da9eb7cfc22b126fa))

## [0.2.169](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.168...Ekom-v0.2.169) (2026-06-07)


### Bug Fixes

* **payments:** update package versions ([#614](https://github.com/Vettvangur/Ekom/issues/614)) ([21800dc](https://github.com/Vettvangur/Ekom/commit/21800dcf499aeb20b42990e14d0e2e51c87d880c))

## [0.2.168](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.167...Ekom-v0.2.168) (2026-06-07)


### Bug Fixes

* **klaviyo:** add formatted order VAT total ([#612](https://github.com/Vettvangur/Ekom/issues/612)) ([6113c21](https://github.com/Vettvangur/Ekom/commit/6113c21aed762c1ff46b282ff5a012a06a8c6408))

## [0.2.167](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.166...Ekom-v0.2.167) (2026-06-05)


### Features

* **checkout:** add payment order items event ([#610](https://github.com/Vettvangur/Ekom/issues/610)) ([5dcccc2](https://github.com/Vettvangur/Ekom/commit/5dcccc259e32775744af8ff3da804826521766e2))

## [0.2.166](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.165...Ekom-v0.2.166) (2026-06-05)


### Bug Fixes

* **manager:** refresh order actions on order switch ([#607](https://github.com/Vettvangur/Ekom/issues/607)) ([d9cb9f6](https://github.com/Vettvangur/Ekom/commit/d9cb9f690a247bef35a3be8575424649f97c9689))

## [0.2.165](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.164...Ekom-v0.2.165) (2026-06-05)


### Bug Fixes

* **order:** deserialize top-level discount amounts ([#605](https://github.com/Vettvangur/Ekom/issues/605)) ([f3462c4](https://github.com/Vettvangur/Ekom/commit/f3462c44f4f9a99372a7a0e2c169ad37dc0d5f5c))

## [0.2.164](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.163...Ekom-v0.2.164) (2026-06-05)


### Bug Fixes

* **product:** use variants for availability ([#603](https://github.com/Vettvangur/Ekom/issues/603)) ([27f0242](https://github.com/Vettvangur/Ekom/commit/27f02420dcff67cddf5ca5ed95101ad0b5c1176f))

## [0.2.163](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.162...Ekom-v0.2.163) (2026-06-05)


### Bug Fixes

* **manager:** handle legacy order discount data ([#601](https://github.com/Vettvangur/Ekom/issues/601)) ([ee049c1](https://github.com/Vettvangur/Ekom/commit/ee049c135eae365a4191b937e699fb6f177bb484))

## [0.2.162](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.161...Ekom-v0.2.162) (2026-06-05)


### Bug Fixes

* **import:** preserve product category picker ([#599](https://github.com/Vettvangur/Ekom/issues/599)) ([1c1a609](https://github.com/Vettvangur/Ekom/commit/1c1a609c59cec73799fbd3e841d73fc4ef01b9e1))

## [0.2.161](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.160...Ekom-v0.2.161) (2026-06-04)


### Bug Fixes

* **manager:** export order lines server-side ([#596](https://github.com/Vettvangur/Ekom/issues/596)) ([f9823fd](https://github.com/Vettvangur/Ekom/commit/f9823fd914a6727db1a26b0c2fcc1025247d33b0))
* **manager:** use order list currencies ([#595](https://github.com/Vettvangur/Ekom/issues/595)) ([f8d68a1](https://github.com/Vettvangur/Ekom/commit/f8d68a18aaba7d2ad5c22ecbdd030afbf9892eb7))

## [0.2.160](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.159...Ekom-v0.2.160) (2026-06-04)


### Bug Fixes

* **manager:** export all filtered orders ([#593](https://github.com/Vettvangur/Ekom/issues/593)) ([be30b01](https://github.com/Vettvangur/Ekom/commit/be30b011742ea10a43307e998b38b3af2da1d2cd))

## [0.2.159](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.158...Ekom-v0.2.159) (2026-06-04)


### Bug Fixes

* **stock:** use order store in checkout ([#591](https://github.com/Vettvangur/Ekom/issues/591)) ([9bb6fa2](https://github.com/Vettvangur/Ekom/commit/9bb6fa2379777bf7973198a69212bcd985621826))

## [0.2.158](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.157...Ekom-v0.2.158) (2026-06-04)


### Bug Fixes

* **order:** respect event flag on line updates ([#589](https://github.com/Vettvangur/Ekom/issues/589)) ([12461a7](https://github.com/Vettvangur/Ekom/commit/12461a76414c99682fd4dc645db2d7a268c17b4e))

## [0.2.157](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.156...Ekom-v0.2.157) (2026-06-04)


### Bug Fixes

* **order:** use provided order for coupon code ([#587](https://github.com/Vettvangur/Ekom/issues/587)) ([2819a21](https://github.com/Vettvangur/Ekom/commit/2819a21b440e9a1dd685fac6d05d263bb8c5e029))

## [0.2.156](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.155...Ekom-v0.2.156) (2026-06-03)


### Bug Fixes

* **order:** use variant discounts on order lines ([#585](https://github.com/Vettvangur/Ekom/issues/585)) ([c12be0d](https://github.com/Vettvangur/Ekom/commit/c12be0dad69fa373a575623fa8f89855d1981e24))

## [0.2.155](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.154...Ekom-v0.2.155) (2026-06-03)


### Bug Fixes

* **manager:** format date filter queries ([#583](https://github.com/Vettvangur/Ekom/issues/583)) ([3a937b6](https://github.com/Vettvangur/Ekom/commit/3a937b634a929a9d765a5d98970b2476fa03f874))

## [0.2.154](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.153...Ekom-v0.2.154) (2026-06-03)


### Bug Fixes

* **stock:** use store alias for stock checks ([#581](https://github.com/Vettvangur/Ekom/issues/581)) ([6b82770](https://github.com/Vettvangur/Ekom/commit/6b8277082981707064a9b611bbbab82573fcda8e))

## [0.2.153](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.152...Ekom-v0.2.153) (2026-06-03)


### Bug Fixes

* **stock:** include details in stock exception ([#579](https://github.com/Vettvangur/Ekom/issues/579)) ([c816343](https://github.com/Vettvangur/Ekom/commit/c8163430f3a07bde422eea05a2e628022c24fe9f))

## [0.2.152](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.151...Ekom-v0.2.152) (2026-06-03)


### Bug Fixes

* **payments:** update payment packages ([#577](https://github.com/Vettvangur/Ekom/issues/577)) ([acc9adb](https://github.com/Vettvangur/Ekom/commit/acc9adb1ce51a1bdc1bc9c88253b6fda7ca6e8de))

## [0.2.151](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.150...Ekom-v0.2.151) (2026-06-03)


### Bug Fixes

* **stock:** use explicit store stock lookups ([#575](https://github.com/Vettvangur/Ekom/issues/575)) ([3cdf627](https://github.com/Vettvangur/Ekom/commit/3cdf62793c7e9499f3c15999d96344a01903ffc4))

## [0.2.150](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.149...Ekom-v0.2.150) (2026-06-02)


### Features

* **manager:** export order lines ([#573](https://github.com/Vettvangur/Ekom/issues/573)) ([0d1dfa2](https://github.com/Vettvangur/Ekom/commit/0d1dfa20b9e5b598106bcebfbf7d964eba129696))

## [0.2.149](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.148...Ekom-v0.2.149) (2026-06-02)


### Bug Fixes

* **events:** run async hooks from sync paths ([#571](https://github.com/Vettvangur/Ekom/issues/571)) ([ac298be](https://github.com/Vettvangur/Ekom/commit/ac298bea4c40203d9483350c78a580055443cf74))

## [0.2.148](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.147...Ekom-v0.2.148) (2026-06-02)


### Bug Fixes

* **discounts:** run async event from sync path ([#569](https://github.com/Vettvangur/Ekom/issues/569)) ([3ba3a06](https://github.com/Vettvangur/Ekom/commit/3ba3a06581544873746a6ec5a93d4ce94d7773d2))

## [0.2.147](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.146...Ekom-v0.2.147) (2026-06-02)


### Bug Fixes

* **catalog:** make categories filterable ([#567](https://github.com/Vettvangur/Ekom/issues/567)) ([f7ca722](https://github.com/Vettvangur/Ekom/commit/f7ca7223d5ebca716b81287ae828386ef3c1acad))

## [0.2.146](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.145...Ekom-v0.2.146) (2026-06-02)


### Bug Fixes

* **discounts:** support async applicable discount events ([#565](https://github.com/Vettvangur/Ekom/issues/565)) ([0291560](https://github.com/Vettvangur/Ekom/commit/0291560901485e97433ec0abf7d8d9161e6d7eba))

## [0.2.145](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.144...Ekom-v0.2.145) (2026-06-02)


### Bug Fixes

* **catalog:** extract product query filters ([#563](https://github.com/Vettvangur/Ekom/issues/563)) ([39c1f70](https://github.com/Vettvangur/Ekom/commit/39c1f70811cfc8c52e3f015260e1369e188e3128))

## [0.2.144](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.143...Ekom-v0.2.144) (2026-06-01)


### Bug Fixes

* **checkout:** resolve payment return URLs by culture ([#559](https://github.com/Vettvangur/Ekom/issues/559)) ([dc446d1](https://github.com/Vettvangur/Ekom/commit/dc446d16e61989bd4310a344d7097018fcb4aee1))

## [0.2.143](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.142...Ekom-v0.2.143) (2026-05-29)


### Bug Fixes

* Fix Klaviyo feed culture context ([#551](https://github.com/Vettvangur/Ekom/issues/551)) ([586534d](https://github.com/Vettvangur/Ekom/commit/586534d99545e2d172b923715d825d1c0e1bac67))

## [0.2.142](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.141...Ekom-v0.2.142) (2026-05-28)


### Bug Fixes

* **price-cache:** add async generation event ([#549](https://github.com/Vettvangur/Ekom/issues/549)) ([38f313e](https://github.com/Vettvangur/Ekom/commit/38f313e371369b8e11c97c1e83e9b04636bbeced))

## [0.2.141](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.140...Ekom-v0.2.141) (2026-05-18)


### Features

* **manager:** edit order customer information ([#545](https://github.com/Vettvangur/Ekom/issues/545)) ([8c8c827](https://github.com/Vettvangur/Ekom/commit/8c8c8278d3bf7d55c981367792cadecf315d210e))

## [0.2.140](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.139...Ekom-v0.2.140) (2026-05-15)


### Bug Fixes

* **vat:** parse rates using invariant culture ([#543](https://github.com/Vettvangur/Ekom/issues/543)) ([f567af6](https://github.com/Vettvangur/Ekom/commit/f567af695342bb8a984a731b0ac27294f3dbac06))

## [0.2.139](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.138...Ekom-v0.2.139) (2026-05-15)


### Bug Fixes

* **umbraco:** use decimal VAT fields ([#541](https://github.com/Vettvangur/Ekom/issues/541)) ([c7f9647](https://github.com/Vettvangur/Ekom/commit/c7f96478f18fb6e3d0bd6507c10b03eaca01a8fd))

## [0.2.138](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.137...Ekom-v0.2.138) (2026-05-06)


### Bug Fixes

* **shipping:** validate ranges after discounts ([#533](https://github.com/Vettvangur/Ekom/issues/533)) ([43b0ebb](https://github.com/Vettvangur/Ekom/commit/43b0ebb25fa3eb9d363067cf16446b2e6e93141d))

## [0.2.137](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.136...Ekom-v0.2.137) (2026-05-05)


### Bug Fixes

* **stock:** filter editor stores by product ([#527](https://github.com/Vettvangur/Ekom/issues/527)) ([d68b1bc](https://github.com/Vettvangur/Ekom/commit/d68b1bc045d70236bb68fc48d0a92d8e9781ca92))

## [0.2.136](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.135...Ekom-v0.2.136) (2026-05-04)


### Bug Fixes

* **algolia:** use highest category ranking ([#523](https://github.com/Vettvangur/Ekom/issues/523)) ([760d9d1](https://github.com/Vettvangur/Ekom/commit/760d9d107cd299a3966028e041de02c8b6a7d71e))

## [0.2.135](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.134...Ekom-v0.2.135) (2026-05-04)


### Features

* **algolia:** add product ranking fields ([#521](https://github.com/Vettvangur/Ekom/issues/521)) ([319ff13](https://github.com/Vettvangur/Ekom/commit/319ff13a5fbd6461130afbdc2556c2da40ed61ef))

## [0.2.134](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.133...Ekom-v0.2.134) (2026-04-30)


### Features

* **search:** normalize Examine catalog search ([#519](https://github.com/Vettvangur/Ekom/issues/519)) ([f0410c1](https://github.com/Vettvangur/Ekom/commit/f0410c1b9d374c5fd7b9904c6476cdeca757fa75))

## [0.2.133](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.132...Ekom-v0.2.133) (2026-04-30)


### Bug Fixes

* make catalog search async and improve algolia search ([#517](https://github.com/Vettvangur/Ekom/issues/517)) ([9e7048e](https://github.com/Vettvangur/Ekom/commit/9e7048e755ab931b7100304e98d4cc5842b51e00))

## [0.2.132](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.131...Ekom-v0.2.132) (2026-04-28)


### Features

* **coupons:** add discount calculation and coupon tools ([#515](https://github.com/Vettvangur/Ekom/issues/515)) ([db114df](https://github.com/Vettvangur/Ekom/commit/db114dfcb7e962f37911210a28b880dad81d4105))

## [0.2.131](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.130...Ekom-v0.2.131) (2026-04-28)


### Bug Fixes

* restore order updates and sample variants ([#513](https://github.com/Vettvangur/Ekom/issues/513)) ([fd1fe1d](https://github.com/Vettvangur/Ekom/commit/fd1fe1da75a05ed94dde1b45f0a0359787eec00e))

## [0.2.130](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.129...Ekom-v0.2.130) (2026-04-27)


### Bug Fixes

* **import:** improve category import performance ([#511](https://github.com/Vettvangur/Ekom/issues/511)) ([caa5f2c](https://github.com/Vettvangur/Ekom/commit/caa5f2c8f5a9725e1067ce2065028b88f54f9b87))

## [0.2.129](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.128...Ekom-v0.2.129) (2026-04-27)


### Bug Fixes

* **manager:** show order action refresh feedback ([#509](https://github.com/Vettvangur/Ekom/issues/509)) ([bf67f6b](https://github.com/Vettvangur/Ekom/commit/bf67f6b3d03a0991f9e59791aea8516e237ccafc))

## [0.2.128](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.127...Ekom-v0.2.128) (2026-04-23)


### Features

* **algolia:** add standalone category indexing and search ([#507](https://github.com/Vettvangur/Ekom/issues/507)) ([5c609a4](https://github.com/Vettvangur/Ekom/commit/5c609a4df94a9c2c225b5b1cf4a9554f9de117f7))

## [0.2.127](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.126...Ekom-v0.2.127) (2026-04-23)


### Bug Fixes

* **algolia:** support explicit metafield indexing ([#505](https://github.com/Vettvangur/Ekom/issues/505)) ([381054f](https://github.com/Vettvangur/Ekom/commit/381054f3a5d1383ce6fdc5f9126b91afcf90ba86))

## [0.2.126](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.125...Ekom-v0.2.126) (2026-04-23)


### Bug Fixes

* **algolia:** stop prefixing indexed urls ([#503](https://github.com/Vettvangur/Ekom/issues/503)) ([09f8ff1](https://github.com/Vettvangur/Ekom/commit/09f8ff1876be8e58cd335f57ad9d845b44773e45))

## [0.2.125](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.124...Ekom-v0.2.125) (2026-04-22)


### Bug Fixes

* **algolia:** add array product property modifier ([#501](https://github.com/Vettvangur/Ekom/issues/501)) ([ddba50e](https://github.com/Vettvangur/Ekom/commit/ddba50ee39bb0782ea8a64ed0e894b791b6089ef))

## [0.2.124](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.123...Ekom-v0.2.124) (2026-04-22)


### Bug Fixes

* **algolia:** warn on invalid store domains ([#499](https://github.com/Vettvangur/Ekom/issues/499)) ([d502a14](https://github.com/Vettvangur/Ekom/commit/d502a14dc2c87bb2fb790a0ed5a2f082dca791e5))

## [0.2.123](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.122...Ekom-v0.2.123) (2026-04-22)


### Bug Fixes

* **algolia:** tighten indexed product property values ([#497](https://github.com/Vettvangur/Ekom/issues/497)) ([738e686](https://github.com/Vettvangur/Ekom/commit/738e6861b1138078cb169af63681c293e8d1e76b))

## [0.2.122](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.121...Ekom-v0.2.122) (2026-04-22)


### Bug Fixes

* **order:** skip no-op status updates and pass cancellation ([#495](https://github.com/Vettvangur/Ekom/issues/495)) ([cb6e5e4](https://github.com/Vettvangur/Ekom/commit/cb6e5e488558a1a23ee87cebda812bce50a35b0f))

## [0.2.121](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.120...Ekom-v0.2.121) (2026-04-21)


### Bug Fixes

* **product:** harden primary variant fallback ([#493](https://github.com/Vettvangur/Ekom/issues/493)) ([7a29c8f](https://github.com/Vettvangur/Ekom/commit/7a29c8fd0d38230f7375cad54877ced15e444ada))

## [0.2.120](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.119...Ekom-v0.2.120) (2026-04-21)


### Bug Fixes

* **product:** honor configured primary variant ([#491](https://github.com/Vettvangur/Ekom/issues/491)) ([0cf7777](https://github.com/Vettvangur/Ekom/commit/0cf7777ed166d12e4d6981c6d995cc68a66d8284))

## [0.2.119](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.118...Ekom-v0.2.119) (2026-04-20)


### Features

* **manager:** add order actions and consent panel ([#488](https://github.com/Vettvangur/Ekom/issues/488)) ([ca62933](https://github.com/Vettvangur/Ekom/commit/ca6293387cd33a13ea9e7e8c7608afffcd619aae))

## [0.2.118](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.117...Ekom-v0.2.118) (2026-04-20)


### Bug Fixes

* **tracking:** support CookieHub category consent ([#486](https://github.com/Vettvangur/Ekom/issues/486)) ([bac6898](https://github.com/Vettvangur/Ekom/commit/bac6898d47f17eb484fe09b5df79ab6fa7408ec9))

## [0.2.117](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.116...Ekom-v0.2.117) (2026-04-20)


### Bug Fixes

* **tracking:** skip silent meta events without consent ([#484](https://github.com/Vettvangur/Ekom/issues/484)) ([d0ab4a0](https://github.com/Vettvangur/Ekom/commit/d0ab4a0d5a5b28b5409d89483ee117e0d438adb8))

## [0.2.116](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.115...Ekom-v0.2.116) (2026-04-20)


### Bug Fixes

* **tracking:** preserve consented attribution across visits ([#482](https://github.com/Vettvangur/Ekom/issues/482)) ([68a49e8](https://github.com/Vettvangur/Ekom/commit/68a49e89baca343f268f570b2cf2a2d932379b00))

## [0.2.115](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.114...Ekom-v0.2.115) (2026-04-20)


### Bug Fixes

* improve tracking capture and manager view ([#480](https://github.com/Vettvangur/Ekom/issues/480)) ([bef7146](https://github.com/Vettvangur/Ekom/commit/bef714659fd1df6de4cf589acaddd1ab9a37fbcf))

## [0.2.114](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.113...Ekom-v0.2.114) (2026-04-18)


### Bug Fixes

* improve order tracking capture and manager view ([#478](https://github.com/Vettvangur/Ekom/issues/478)) ([6fd4e31](https://github.com/Vettvangur/Ekom/commit/6fd4e31201162f0d1ffbc636425573d90230423d))

## [0.2.113](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.112...Ekom-v0.2.113) (2026-04-18)


### Bug Fixes

* show order tracking details in manager ([#476](https://github.com/Vettvangur/Ekom/issues/476)) ([20601d4](https://github.com/Vettvangur/Ekom/commit/20601d45df224744b91f743bb2ceb3ea2161590d))

## [0.2.112](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.111...Ekom-v0.2.112) (2026-04-18)


### Bug Fixes

* improve tracking error activity logs ([#474](https://github.com/Vettvangur/Ekom/issues/474)) ([e03d8dd](https://github.com/Vettvangur/Ekom/commit/e03d8dddccfdaf21dd96d40621cada98de06b1c5))

## [0.2.111](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.110...Ekom-v0.2.111) (2026-04-18)


### Bug Fixes

* preserve attribution for anonymous purchases ([#472](https://github.com/Vettvangur/Ekom/issues/472)) ([b67a6ab](https://github.com/Vettvangur/Ekom/commit/b67a6abd49ae45911b11015480a209910786e30f))

## [0.2.110](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.109...Ekom-v0.2.110) (2026-04-18)


### Bug Fixes

* send anonymous purchase events without tracking data ([#470](https://github.com/Vettvangur/Ekom/issues/470)) ([6c8e489](https://github.com/Vettvangur/Ekom/commit/6c8e4893f4c6320e20efdd0137aa733ac03d6f7f))

## [0.2.109](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.108...Ekom-v0.2.109) (2026-04-18)


### Bug Fixes

* add tracking activity log entries ([#468](https://github.com/Vettvangur/Ekom/issues/468)) ([e1cee7f](https://github.com/Vettvangur/Ekom/commit/e1cee7f81bf1380f96a99b65a230a258972c8354))

## [0.2.108](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.107...Ekom-v0.2.108) (2026-04-18)


### Bug Fixes

* add optional tracking payload logging ([#466](https://github.com/Vettvangur/Ekom/issues/466)) ([9a3c57b](https://github.com/Vettvangur/Ekom/commit/9a3c57b05b8fcf04bddfb4c1f4b1e7507fd39542))

## [0.2.107](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.106...Ekom-v0.2.107) (2026-04-17)


### Features

* **order:** add activity log service and manager UI ([#464](https://github.com/Vettvangur/Ekom/issues/464)) ([eced8e5](https://github.com/Vettvangur/Ekom/commit/eced8e5bcf1f389331b1a7ce919186ec8341139b))

## [0.2.106](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.105...Ekom-v0.2.106) (2026-04-17)


### Bug Fixes

* handle non-json slugs from Ekom ([#462](https://github.com/Vettvangur/Ekom/issues/462)) ([6e79ccc](https://github.com/Vettvangur/Ekom/commit/6e79cccf251b809953db6383701f74fce61b0d9e))

## [0.2.105](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.104...Ekom-v0.2.105) (2026-04-15)


### Features

* add core tracking with built-in CookieHub consent ([#458](https://github.com/Vettvangur/Ekom/issues/458)) ([c71ac4b](https://github.com/Vettvangur/Ekom/commit/c71ac4b9fac0933ee96c95e9c547d36ab0c171e3))

## [0.2.104](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.103...Ekom-v0.2.104) (2026-04-15)


### Bug Fixes

* added enum for remove order discount ([#456](https://github.com/Vettvangur/Ekom/issues/456)) ([d766e51](https://github.com/Vettvangur/Ekom/commit/d766e517551b361fa4e78bf7ad99da80af533794))

## [0.2.103](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.102...Ekom-v0.2.103) (2026-04-15)


### Bug Fixes

* remove coupon discounts without clearing manual discounts ([#454](https://github.com/Vettvangur/Ekom/issues/454)) ([f5d6dba](https://github.com/Vettvangur/Ekom/commit/f5d6dba9a702917a8d31619f1af597514d968728))

## [0.2.102](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.101...Ekom-v0.2.102) (2026-04-15)


### Bug Fixes

* add ordernumber in payments settings ([#452](https://github.com/Vettvangur/Ekom/issues/452)) ([2c3b664](https://github.com/Vettvangur/Ekom/commit/2c3b664365d5aea8c834224be27d4387b9ed7e43))

## [0.2.101](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.100...Ekom-v0.2.101) (2026-03-31)


### Bug Fixes

* avoid manager order status dirty prompts ([#446](https://github.com/Vettvangur/Ekom/issues/446)) ([fc5914c](https://github.com/Vettvangur/Ekom/commit/fc5914cdca75336491cbf15de629610095e0e898))

## [0.2.100](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.99...Ekom-v0.2.100) (2026-03-30)


### Bug Fixes

* allow manager access when no store permissions are configured ([#444](https://github.com/Vettvangur/Ekom/issues/444)) ([edb5fb4](https://github.com/Vettvangur/Ekom/commit/edb5fb484b712b0ce058df15197a54863f18b61b))

## [0.2.99](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.98...Ekom-v0.2.99) (2026-03-27)


### Features

* add payment return callback flow ([#442](https://github.com/Vettvangur/Ekom/issues/442)) ([b41aa3d](https://github.com/Vettvangur/Ekom/commit/b41aa3d3bfb4c2020d4f65e0fc3d2e167f2b5b8f))

## [0.2.98](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.97...Ekom-v0.2.98) (2026-03-26)


### Features

* add customer information validation events ([#438](https://github.com/Vettvangur/Ekom/issues/438)) ([b55fc52](https://github.com/Vettvangur/Ekom/commit/b55fc52ed99a89012b9610ae7f4add003b658e9c))

## [0.2.97](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.96...Ekom-v0.2.97) (2026-03-25)


### Bug Fixes

* avoid reloading analytics charts on top products paging ([#436](https://github.com/Vettvangur/Ekom/issues/436)) ([12cc478](https://github.com/Vettvangur/Ekom/commit/12cc478378372c456c41105cdb12c2b4416d0dfe))

## [0.2.96](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.95...Ekom-v0.2.96) (2026-03-25)


### Features

* add store group permissions for manager access ([#433](https://github.com/Vettvangur/Ekom/issues/433)) ([3b16b84](https://github.com/Vettvangur/Ekom/commit/3b16b842e37fb8426098a7e49129e712614742da))

## [0.2.95](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.94...Ekom-v0.2.95) (2026-03-24)


### Bug Fixes

* ekom manager, search by product sku, chart and performance fixes ([#431](https://github.com/Vettvangur/Ekom/issues/431)) ([ef17d95](https://github.com/Vettvangur/Ekom/commit/ef17d95ca48eca72b6d581f6d82ac469245351c4))

## [0.2.94](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.93...Ekom-v0.2.94) (2026-03-23)


### Bug Fixes

* form-malformed ([#429](https://github.com/Vettvangur/Ekom/issues/429)) ([d8bedeb](https://github.com/Vettvangur/Ekom/commit/d8bedebc7c79f80446963c11294ad163ed7ff832))

## [0.2.93](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.92...Ekom-v0.2.93) (2026-03-23)


### Bug Fixes

* guard malformed form requests on /ekom ([#427](https://github.com/Vettvangur/Ekom/issues/427)) ([054e908](https://github.com/Vettvangur/Ekom/commit/054e90802db8ba3ac0efe639ed0e52a1b92a1217))

## [0.2.92](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.91...Ekom-v0.2.92) (2026-03-19)


### Bug Fixes

* algolia category levels added ([#423](https://github.com/Vettvangur/Ekom/issues/423)) ([ec2353b](https://github.com/Vettvangur/Ekom/commit/ec2353be355a632ac6fd599800b71f3dd782389b))

## [0.2.91](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.90...Ekom-v0.2.91) (2026-03-19)


### Bug Fixes

* import, infinite loop ([#421](https://github.com/Vettvangur/Ekom/issues/421)) ([3efef6e](https://github.com/Vettvangur/Ekom/commit/3efef6e2767ddcf832e73908bbbf70d35cbe60f9))

## [0.2.90](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.89...Ekom-v0.2.90) (2026-03-19)


### Bug Fixes

* import saved enable backorder ([#417](https://github.com/Vettvangur/Ekom/issues/417)) ([6dfc43f](https://github.com/Vettvangur/Ekom/commit/6dfc43f1037686202a13d5f8d748f458d7357b2e))

## [0.2.89](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.88...Ekom-v0.2.89) (2026-03-19)


### Bug Fixes

* optimize sync ([#415](https://github.com/Vettvangur/Ekom/issues/415)) ([236095b](https://github.com/Vettvangur/Ekom/commit/236095bdb4ecfe50442ab9709af3351fe2b5190f))

## [0.2.88](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.87...Ekom-v0.2.88) (2026-03-18)


### Bug Fixes

* algolia search feature with a demo in site ([#413](https://github.com/Vettvangur/Ekom/issues/413)) ([0c2480f](https://github.com/Vettvangur/Ekom/commit/0c2480f22227462531cd2bc0341f95b60acbade1))

## [0.2.87](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.86...Ekom-v0.2.87) (2026-03-16)


### Bug Fixes

* klaviyo, add dates in events to be able to debug timestamps ([#401](https://github.com/Vettvangur/Ekom/issues/401)) ([1c939e2](https://github.com/Vettvangur/Ekom/commit/1c939e2a294b62d47bb19419c3861710d14648d8))

## [0.2.86](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.85...Ekom-v0.2.86) (2026-03-16)


### Bug Fixes

* klaviyo, update placed order date ([#399](https://github.com/Vettvangur/Ekom/issues/399)) ([94f5d26](https://github.com/Vettvangur/Ekom/commit/94f5d26afad5a2d658424edd161618e4b62b3d50))

## [0.2.85](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.84...Ekom-v0.2.85) (2026-03-14)


### Bug Fixes

* discount will now work also on related categories ([#397](https://github.com/Vettvangur/Ekom/issues/397)) ([8e8c206](https://github.com/Vettvangur/Ekom/commit/8e8c206839515e87058a761762af153daa1cae84))

## [0.2.84](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.83...Ekom-v0.2.84) (2026-03-13)


### Bug Fixes

* algolia product index update ([#393](https://github.com/Vettvangur/Ekom/issues/393)) ([d5b7676](https://github.com/Vettvangur/Ekom/commit/d5b76766e93373a682275cfada21b89b1ecb2e0b))

## [0.2.83](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.82...Ekom-v0.2.83) (2026-03-12)


### Bug Fixes

* improve Ekom stability and contributor guidance ([#391](https://github.com/Vettvangur/Ekom/issues/391)) ([2f146b5](https://github.com/Vettvangur/Ekom/commit/2f146b5d9fd9a018c072949c08a16a567a0ed898))

## [0.2.82](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.81...Ekom-v0.2.82) (2026-03-12)


### Bug Fixes

* Prevent Null customPaymentData error ([#389](https://github.com/Vettvangur/Ekom/issues/389)) ([d2b8301](https://github.com/Vettvangur/Ekom/commit/d2b8301cf1c89aadf5bc3cd6e362aaee069a64da))

## [0.2.81](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.80...Ekom-v0.2.81) (2026-03-11)


### Bug Fixes

* Linq optimizations ([#386](https://github.com/Vettvangur/Ekom/issues/386)) ([bff6260](https://github.com/Vettvangur/Ekom/commit/bff626031f670ac061b67a844be3e51c2d97b845))

## [0.2.80](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.79...Ekom-v0.2.80) (2026-03-10)


### Bug Fixes

* issue in variant cache when sorting, created duplicates ([6fc457e](https://github.com/Vettvangur/Ekom/commit/6fc457e0fe5c1893d70a3eddefc94ab77c0c387e))
* issue in variant cache when sorting, created duplicates ([75dd63e](https://github.com/Vettvangur/Ekom/commit/75dd63e10bd5c135da728eed34a92efac4ff6cba))

## [0.2.79](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.78...Ekom-v0.2.79) (2026-03-04)


### Bug Fixes

* fix culture interface on stores ([b16123f](https://github.com/Vettvangur/Ekom/commit/b16123fd20fc98122ed60c5e3d874f4e1e137d3c))
* fix culture interface on stores ([8a00f10](https://github.com/Vettvangur/Ekom/commit/8a00f10a68a6e3bad0ebed3b052b6cd4c9936789))

## [0.2.78](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.77...Ekom-v0.2.78) (2026-03-04)


### Bug Fixes

* fux cultureInfo Parent recursive ([17af8fa](https://github.com/Vettvangur/Ekom/commit/17af8faaeb176ca5e7fe6ab4a1ce78880e9c5880))
* fux cultureInfo Parent recursive ([c09076f](https://github.com/Vettvangur/Ekom/commit/c09076f090f8ac9d7b3689ca2b5711b13abf46d0))

## [0.2.77](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.76...Ekom-v0.2.77) (2026-03-04)


### Bug Fixes

* ensure create table runs for sqllite ([68ea58c](https://github.com/Vettvangur/Ekom/commit/68ea58c064e7606ef773583aca61a255d94a0f81))
* ensure create table runs for sqllite ([18931b4](https://github.com/Vettvangur/Ekom/commit/18931b4a84e7a7365c57846f423905a7d2152b5e))

## [0.2.76](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.75...Ekom-v0.2.76) (2026-03-04)


### Bug Fixes

* update db factory with sql lite support ([bacde8b](https://github.com/Vettvangur/Ekom/commit/bacde8b50c2bf3253743b44e008b0aa8ab5a47b1))
* update db factory with sql lite support ([2fe0093](https://github.com/Vettvangur/Ekom/commit/2fe0093c066abd589f0775f07bff0cdd337cf83e))

## [0.2.75](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.74...Ekom-v0.2.75) (2026-03-04)


### Bug Fixes

* skip migrations when sql lite ([5603207](https://github.com/Vettvangur/Ekom/commit/56032071d9677e9ace27849c109b3a8b9ff0023c))
* sql lite support ([6a6cbaa](https://github.com/Vettvangur/Ekom/commit/6a6cbaaf4e2af09a6d4322b7426002e740b82417))
* sql lite support ([3d228d5](https://github.com/Vettvangur/Ekom/commit/3d228d52fcec61ea0e29145f8f1f61d13c448b8a))

## [0.2.74](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.73...Ekom-v0.2.74) (2026-03-04)


### Bug Fixes

* remove ignore on variantgroups on product ([ab00e7e](https://github.com/Vettvangur/Ekom/commit/ab00e7ebe3d7089fc2ce62db0b4d50006b7eb33d))
* remove ignore on variantgroups on product ([d8a6f3a](https://github.com/Vettvangur/Ekom/commit/d8a6f3a98183bf10bf8536ae9f2f086b70eb4c68))

## [0.2.73](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.72...Ekom-v0.2.73) (2026-03-04)


### Bug Fixes

* Add some safety to migration ([23cfc8d](https://github.com/Vettvangur/Ekom/commit/23cfc8d5a7df47912975c80fdd260f6b7e61335b))
* get by route api in content finder ([d1f6995](https://github.com/Vettvangur/Ekom/commit/d1f69958324d25d8ed789a03d110cd6846ecc3cf))

## [0.2.72](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.71...Ekom-v0.2.72) (2026-02-26)


### Bug Fixes

* ekom, remove request limit. klaviyo, add to background thread ([3d17025](https://github.com/Vettvangur/Ekom/commit/3d17025e4c1408c77668d9b85f3d653b9314726e))

## [0.2.71](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.70...Ekom-v0.2.71) (2026-02-26)


### Bug Fixes

* merge versions ([6f0580b](https://github.com/Vettvangur/Ekom/commit/6f0580b209a7f770df4aad345040a54ac5daba67))

## [0.2.70](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.69...Ekom-v0.2.70) (2026-02-24)


### Bug Fixes

* fix cache when category is moved ([5b6c16c](https://github.com/Vettvangur/Ekom/commit/5b6c16cd62647b186e6f74239646c17263d76232))
* fix cache when category is moved ([307249d](https://github.com/Vettvangur/Ekom/commit/307249df41f082cd1ef238da5b8685c402f6a3ef))

## [0.2.69](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.68...Ekom-v0.2.69) (2026-02-24)


### Bug Fixes

* cached endpoints in property editor ([c85575d](https://github.com/Vettvangur/Ekom/commit/c85575d183f49cbc2339042dbed784d5ffbbce03))
* cached endpoints in property editor ([f5ec150](https://github.com/Vettvangur/Ekom/commit/f5ec150806b079778c171ba63e89994a93c9e8be))

## [0.2.68](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.67...Ekom-v0.2.68) (2026-02-24)


### Bug Fixes

* ignore on interface level ([d86bc4c](https://github.com/Vettvangur/Ekom/commit/d86bc4c78e85b76e4398cce47026583ef4b59070))
* ignore on interface level ([42fe139](https://github.com/Vettvangur/Ekom/commit/42fe139c5883feae6194f59d61a1da6e04afe35a))

## [0.2.67](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.66...Ekom-v0.2.67) (2026-02-23)


### Bug Fixes

* ensure node exist - Cultures with repeatable textstrings in store ([49f67e4](https://github.com/Vettvangur/Ekom/commit/49f67e44b9686b3f96866bfa5307fc8f97772a50))
* ensure node exist - Cultures with repeatable textstrings in store ([7894433](https://github.com/Vettvangur/Ekom/commit/78944339a3381d1b3717706b14700e2606a8a104))

## [0.2.66](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.65...Ekom-v0.2.66) (2026-02-23)


### Bug Fixes

* reduce backoffice language/store fetches ([21349e5](https://github.com/Vettvangur/Ekom/commit/21349e5c59932f29c148923c32a14048c9517cda))
* reduce backoffice language/store fetches ([307f72d](https://github.com/Vettvangur/Ekom/commit/307f72d138241ec28c2c6ee013e458f33156df6f))

## [0.2.65](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.64...Ekom-v0.2.65) (2026-02-20)


### Bug Fixes

* original price as helper ([01ea998](https://github.com/Vettvangur/Ekom/commit/01ea99898e2badeb949151ddded732808ab0dcf0))
* original price as helper ([721eac4](https://github.com/Vettvangur/Ekom/commit/721eac49f79c0f7bf9eb2ea2165cc00c3240b689))

## [0.2.64](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.63...Ekom-v0.2.64) (2026-02-20)


### Bug Fixes

* klaviyo updates and ekom original price refactor ([419fef4](https://github.com/Vettvangur/Ekom/commit/419fef40a52c4155bab0cb108923844237bd8bb7))
* klaviyo updates and ekom original price refactor ([8cdab69](https://github.com/Vettvangur/Ekom/commit/8cdab69c6e14afc3679a3815160013002670abc3))

## [0.2.63](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.62...Ekom-v0.2.63) (2026-02-19)


### Bug Fixes

* remove if statement around restore in import. update klaviyo eko… ([d1db770](https://github.com/Vettvangur/Ekom/commit/d1db7703e481e51cc8a33adc16d3794d40159aa3))
* remove if statement around restore in import. update klaviyo ekom version ([16dbe78](https://github.com/Vettvangur/Ekom/commit/16dbe784d1144694d0d2afeaa2608bf209d9715a))

## [0.2.62](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.61...Ekom-v0.2.62) (2026-02-19)


### Bug Fixes

* restore products from recyclebin in import. ([4d13f6e](https://github.com/Vettvangur/Ekom/commit/4d13f6ecca486b5a0eaa30903718bfb47ab9ee55))
* restore products from recyclebin in import. ([4b3be3b](https://github.com/Vettvangur/Ekom/commit/4b3be3bc15fd382d6c67b77c6c91a4d2005cbf24))

## [0.2.61](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.60...Ekom-v0.2.61) (2026-02-18)


### Bug Fixes

* remove json log error line for order data ([ce55c5c](https://github.com/Vettvangur/Ekom/commit/ce55c5cf8d7b3fe425cf04dd328c7696824b0540))
* remove json log error line for order data ([3332534](https://github.com/Vettvangur/Ekom/commit/333253427a0310eeca8feefa06535213fd5f1b32))
* update search catalog ([20d4970](https://github.com/Vettvangur/Ekom/commit/20d49703244653229500e5a3ba938d3860d715f6))
* update search catalog ([b43e824](https://github.com/Vettvangur/Ekom/commit/b43e824667b7f5741a3f70174157d10fd2cb931c))

## [0.2.60](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.59...Ekom-v0.2.60) (2026-02-17)


### Bug Fixes

* klaviyo profile service ([731449e](https://github.com/Vettvangur/Ekom/commit/731449e40ba0a870c6289559a9daf84ead558706))
* klaviyo profile service ([e5deb75](https://github.com/Vettvangur/Ekom/commit/e5deb75f6310072175063d625a35ee952f9d050c))

## [0.2.59](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.58...Ekom-v0.2.59) (2026-02-16)


### Bug Fixes

* lock get orderasync ([74c87bd](https://github.com/Vettvangur/Ekom/commit/74c87bdb5be6eb04d16af012918a5dc629351681))
* lock get orderasync ([27e7f51](https://github.com/Vettvangur/Ekom/commit/27e7f51eba320df099d255bd8404607bedad08ba))

## [0.2.58](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.57...Ekom-v0.2.58) (2026-02-13)


### Bug Fixes

* filter async event, started checkout event change ([6ad3d4d](https://github.com/Vettvangur/Ekom/commit/6ad3d4dc1e1a9c5c50d8fb7f420702a175695c92))
* filter async event, started checkout event change ([3c8ede2](https://github.com/Vettvangur/Ekom/commit/3c8ede2438effdc7ae738f05a197baccf16e3753))

## [0.2.57](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.56...Ekom-v0.2.57) (2026-02-12)


### Bug Fixes

* add and update cancellation tokens ([077c5a1](https://github.com/Vettvangur/Ekom/commit/077c5a1a50f669541d5193435d21d5c5fe447c52))
* add and update cancellation tokens ([58a4865](https://github.com/Vettvangur/Ekom/commit/58a4865a813de5c9b71d8dc2812f0c94873609a5))

## [0.2.56](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.55...Ekom-v0.2.56) (2026-02-12)


### Bug Fixes

* orderline in addedorderline event, checkout started klaviyo event ([96ed4e2](https://github.com/Vettvangur/Ekom/commit/96ed4e244e53c983c6ec72038aab389f6e066b91))
* orderline in addedorderline event, checkout started klaviyo event ([dc39ba6](https://github.com/Vettvangur/Ekom/commit/dc39ba6e6522de78258e6fde12cb314615e01624))

## [0.2.55](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.54...Ekom-v0.2.55) (2026-02-12)


### Bug Fixes

* Ekom - Order customer email change. Rate Limit. Klaviyo - Tracki… ([f6d8266](https://github.com/Vettvangur/Ekom/commit/f6d82663cc1108da7eb87117b9adb7d639156fd8))
* Ekom - Order customer email change. Rate Limit. Klaviyo - Tracking service ([9fd10bf](https://github.com/Vettvangur/Ekom/commit/9fd10bf99ed68c89b33b6da318cf55c5c23a5e12))

## [0.2.54](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.53...Ekom-v0.2.54) (2026-02-11)


### Bug Fixes

* Make providers async ([385efe4](https://github.com/Vettvangur/Ekom/commit/385efe4e08b5dc0dc43517c9b328c1b7ecdf49b8))
* Make providers async ([9194aa2](https://github.com/Vettvangur/Ekom/commit/9194aa27253578ee13a965b1cdd3d1b1dd133878))

## [0.2.53](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.52...Ekom-v0.2.53) (2026-02-10)


### Bug Fixes

* cancellationtoken to get variants async, change sync to async event ([101b29b](https://github.com/Vettvangur/Ekom/commit/101b29b9299372ac0b7af4da715eb476be673410))
* cancellationtoken to get variants async, change sync to async event ([2411e29](https://github.com/Vettvangur/Ekom/commit/2411e29920571ab7e4182e103416729a2f03bbd3))

## [0.2.52](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.51...Ekom-v0.2.52) (2026-02-10)


### Features

* get products bu skus api ([c5de28b](https://github.com/Vettvangur/Ekom/commit/c5de28b0a5d19f66c898a0df19fc09807a50e236))


### Bug Fixes

* image with no constructor ([9df2c18](https://github.com/Vettvangur/Ekom/commit/9df2c18f77453a4f241d8bda7a6b2228c62e17d2))
* image with no constructor ([41d1773](https://github.com/Vettvangur/Ekom/commit/41d1773eebd54542794882c64329731f6ca087ec))
* image with no constructor ([32120f6](https://github.com/Vettvangur/Ekom/commit/32120f6daa124ea4f42d8c0a7fbbd881e7b6c46f))

## [0.2.51](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.50...Ekom-v0.2.51) (2026-02-09)


### Bug Fixes

* get by route async faster ([e545448](https://github.com/Vettvangur/Ekom/commit/e545448c3ccdcf142c0fa7d836d7f44814b7c210))
* get by route async faster ([44e34eb](https://github.com/Vettvangur/Ekom/commit/44e34eb99bce36925d2348513542bbb4c1f70a35))

## [0.2.50](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.49...Ekom-v0.2.50) (2026-02-09)


### Bug Fixes

* get category and product by route ([db72b48](https://github.com/Vettvangur/Ekom/commit/db72b486a1f5dc43e112d8fc2aba2e168dab2b6a))
* get category and product by route ([3ea7f9e](https://github.com/Vettvangur/Ekom/commit/3ea7f9ea05d9a6c766c20071cad2f16692833dd0))

## [0.2.49](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.48...Ekom-v0.2.49) (2026-02-09)


### Bug Fixes

* append metafield update ([6445a50](https://github.com/Vettvangur/Ekom/commit/6445a50c9c2ff3ff582f81438689acfaa5cfe140))
* append metafield update ([1c11d47](https://github.com/Vettvangur/Ekom/commit/1c11d47429ccccefa6c5ff555849d6f47c292679))

## [0.2.48](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.47...Ekom-v0.2.48) (2026-02-09)


### Bug Fixes

* change valuetask to task, add getVariant async ([6150dca](https://github.com/Vettvangur/Ekom/commit/6150dca91e0254807851f632394c8830faee0c0b))
* change valuetask to task, add getVariant async ([7bd134b](https://github.com/Vettvangur/Ekom/commit/7bd134b8bd33089c5c0492625ab58bddd294b8d0))

## [0.2.47](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.46...Ekom-v0.2.47) (2026-02-08)


### Bug Fixes

* product cache issues fixed with categories.  Added orderlines to order settings ([f47f769](https://github.com/Vettvangur/Ekom/commit/f47f769f03c98ec3e1e2be174895a31e7dca5a6d))

## [0.2.46](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.45...Ekom-v0.2.46) (2026-02-06)


### Bug Fixes

* IServiceScope leak in ProductSearchAsync ([fb1971e](https://github.com/Vettvangur/Ekom/commit/fb1971e2d277ab80977af0e9f5833704e7bc8752))
* IServiceScope leak in ProductSearchAsync ([bd1d74e](https://github.com/Vettvangur/Ekom/commit/bd1d74e3d6dac8b2021645e5a61f1998fb9de6f8))

## [0.2.45](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.44...Ekom-v0.2.45) (2026-02-05)


### Bug Fixes

* ekom: adding cancellation tokens, klaviyo: update ekom version ([9b173b5](https://github.com/Vettvangur/Ekom/commit/9b173b5421d5ed2835901aa39df964ea41531f5a))
* ekom: adding cancellation tokens, klaviyo: update ekom version ([f0b732c](https://github.com/Vettvangur/Ekom/commit/f0b732c6bfacb68b4ab00c2004a19b4b8ed9366b))

## [0.2.44](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.43...Ekom-v0.2.44) (2026-02-05)


### Bug Fixes

* remove scoped service from singleton ([86b49bd](https://github.com/Vettvangur/Ekom/commit/86b49bd5e171645705e55328a86c9775d9ca9920))
* remove scoped service from singleton ([9dddf56](https://github.com/Vettvangur/Ekom/commit/9dddf569fb5f538bfd1abdff8498598a74f3374d))

## [0.2.43](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.42...Ekom-v0.2.43) (2026-02-05)


### Features

* async catalog ([53ca58e](https://github.com/Vettvangur/Ekom/commit/53ca58e5e78a412087dc5f0ef7a45990b8518c86))


### Bug Fixes

* Add AllProducts and registration fix ([e1ee926](https://github.com/Vettvangur/Ekom/commit/e1ee9263c502d814b81353b5b13d09dcbc274206))
* fix nuget package referenced, klaviyo subscription service ([324874a](https://github.com/Vettvangur/Ekom/commit/324874a36895a2626cbc947047548f200c30396e))

## [0.2.42](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.41...Ekom-v0.2.42) (2026-02-04)


### Bug Fixes

* wip ordered shipping provider ([322446c](https://github.com/Vettvangur/Ekom/commit/322446c83d58756488b31793d65a92035f2505b0))
* wip ordered shipping provider ([25dc09b](https://github.com/Vettvangur/Ekom/commit/25dc09bfc9a87040b1f51282814df5ea49196a1e))

## [0.2.41](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.40...Ekom-v0.2.41) (2026-02-04)


### Features

* dynamic prices on shipping provider, klaviyo update ekom ([9f3e2de](https://github.com/Vettvangur/Ekom/commit/9f3e2defce0a96a52cacd12cd28f58632d4ae8d2))
* dynamic prices on shipping provider, klaviyo update ekom ([da9c2b1](https://github.com/Vettvangur/Ekom/commit/da9c2b117eaebb9fd61579b4dee169008de26bb5))

## [0.2.40](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.39...Ekom-v0.2.40) (2026-02-04)


### Bug Fixes

* order by set by query string ([a28ebd0](https://github.com/Vettvangur/Ekom/commit/a28ebd0ffe8c3f6d332f20fb19524f576fb32bef))
* order by set by query string ([b4faf29](https://github.com/Vettvangur/Ekom/commit/b4faf29654a3a5d7b31a323824e7b5dca6039449))
* ordinal string wip ([243ca71](https://github.com/Vettvangur/Ekom/commit/243ca7182109154a746acbf9db0b21cfee340a84))

## [0.2.39](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.38...Ekom-v0.2.39) (2026-02-04)


### Bug Fixes

* ekom performance in product response, klaviyo update ekom version ([fbbfe80](https://github.com/Vettvangur/Ekom/commit/fbbfe80231c6aae2718da4154fa5fbcfaf1d292d))
* ekom performance in product response, klaviyo update ekom version ([9e98c0e](https://github.com/Vettvangur/Ekom/commit/9e98c0e427a24b3853e84a54e3890a315bd5e0aa))

## [0.2.38](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.37...Ekom-v0.2.38) (2026-02-04)


### Bug Fixes

* Filter out zero price products ([9e5eb00](https://github.com/Vettvangur/Ekom/commit/9e5eb00a3df65d2208f6c87f11faf544295b0a50))
* Filter out zero price products ([f127bc9](https://github.com/Vettvangur/Ekom/commit/f127bc943f121be9b30c5d35917f575e6f588b65))
* remove comments, make all data nullable ([92fd6d3](https://github.com/Vettvangur/Ekom/commit/92fd6d3961ddbbbafb8e8a27243d56de4f69d8e2))

## [0.2.37](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.36...Ekom-v0.2.37) (2026-02-04)


### Bug Fixes

* update registrations for new per store cache ([39e3611](https://github.com/Vettvangur/Ekom/commit/39e36115825006f3cc02c8291276b673987ca8f1))
* update registrations for new per store cache ([7f6d302](https://github.com/Vettvangur/Ekom/commit/7f6d30259c378bfe7c3fd11eb55fd61e13f9fede))

## [0.2.36](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.35...Ekom-v0.2.36) (2026-02-04)


### Bug Fixes

* update registrations ([37bddac](https://github.com/Vettvangur/Ekom/commit/37bddac600629617e7eb434d1d1c55f7744003ec))
* update registrations ([c149d97](https://github.com/Vettvangur/Ekom/commit/c149d971fc2f415b8fa242550012a2d05ab43e63))

## [0.2.35](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.34...Ekom-v0.2.35) (2026-02-04)


### Bug Fixes

* change registration to IPerStoreIndexedCache ([6da5c93](https://github.com/Vettvangur/Ekom/commit/6da5c935e41168ffdb5f69449ad948a87ecd95ed))
* change registration to IPerStoreIndexedCache ([d6dd06c](https://github.com/Vettvangur/Ekom/commit/d6dd06c0d1dd8da67478f8c21d86d54a53df1c82))

## [0.2.34](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.33...Ekom-v0.2.34) (2026-02-04)


### Features

* new cache indexer for more performant lookups ([e4e4bdc](https://github.com/Vettvangur/Ekom/commit/e4e4bdce5aeb398141b1c13e974dabc8f5458f24))
* new cache indexer for more performant lookups ([5e2c976](https://github.com/Vettvangur/Ekom/commit/5e2c976a419a761bb83cd886b2b414e4c076b7ee))


### Bug Fixes

* virtual added ([d779e80](https://github.com/Vettvangur/Ekom/commit/d779e8043ef8b2c0e4f915d8397219bfed47e092))

## [0.2.33](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.32...Ekom-v0.2.33) (2026-02-03)


### Bug Fixes

* change init to set, klaviyo: update ekom ([3184d80](https://github.com/Vettvangur/Ekom/commit/3184d808e5efbde0b43547177a43196d3ec4b047))
* change init to set, klaviyo: update ekom ([36e17cf](https://github.com/Vettvangur/Ekom/commit/36e17cf84fd455ee4b7c30f2013b064a0f6a6a84))

## [0.2.32](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.31...Ekom-v0.2.32) (2026-02-03)


### Bug Fixes

* ekom, append metafield. klaviyo: update ekom version ([bd4982d](https://github.com/Vettvangur/Ekom/commit/bd4982d340d362db191c0eb6c558dc139161fd5b))
* ekom, append metafield. klaviyo: update ekom version ([d2e6511](https://github.com/Vettvangur/Ekom/commit/d2e651146955a27cd250ef68f4a0b40bc1ae5aa9))

## [0.2.31](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.30...Ekom-v0.2.31) (2026-01-30)


### Bug Fixes

* url lookup for sub level urls ([ad0f0ba](https://github.com/Vettvangur/Ekom/commit/ad0f0ba46e57bf522b508726ae65f8f8939dba2e))
* url lookup for sub level urls ([96f694b](https://github.com/Vettvangur/Ekom/commit/96f694be4cd0a6708bd160c891dff4696284e061))

## [0.2.30](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.29...Ekom-v0.2.30) (2026-01-29)


### Bug Fixes

* klaviyo time format, remove retry in cache ([85c145c](https://github.com/Vettvangur/Ekom/commit/85c145c05502fd2817ad52a8be4a5ebb4f74fa02))
* klaviyo time format, remove retry in cache ([73e6bdf](https://github.com/Vettvangur/Ekom/commit/73e6bdfbc1ace399df3615e89ffd2b10fdc9563c))

## [0.2.29](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.28...Ekom-v0.2.29) (2026-01-29)


### Bug Fixes

* ekom add error in store root node not found ([a360b97](https://github.com/Vettvangur/Ekom/commit/a360b97ab942e20cbf22a5ff0cc9a5d90816d3ec))
* ekom add error in store root node not found ([02fbe00](https://github.com/Vettvangur/Ekom/commit/02fbe00e19d14401406e5ff5bf76579ac55834f8))

## [0.2.28](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.27...Ekom-v0.2.28) (2026-01-28)


### Bug Fixes

* reactor namespaces, fix klaviyo comma ([722ee9a](https://github.com/Vettvangur/Ekom/commit/722ee9a380b1c34c8e24c76702278c0bb8c71e8b))
* reactor namespaces, fix klaviyo comma ([b0c6038](https://github.com/Vettvangur/Ekom/commit/b0c6038749ea02c54671277a69e4637b72b8c02f))

## [0.2.27](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.26...Ekom-v0.2.27) (2026-01-28)


### Bug Fixes

* shipping method not read in json. added variant to klaviyo ([be68dc2](https://github.com/Vettvangur/Ekom/commit/be68dc2edf2c1f12dca1f63325fa50008a047604))
* shipping method not read in json. added variant to klaviyo ([5572080](https://github.com/Vettvangur/Ekom/commit/5572080b97492ab146ece52f69bb1f397b8e975e))

## [0.2.26](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.25...Ekom-v0.2.26) (2026-01-28)


### Bug Fixes

* shipping provider method added, klaviyo shipping and payment prov… ([da87286](https://github.com/Vettvangur/Ekom/commit/da87286c9b43d44c2829073275ef990453a8429c))
* shipping provider method added, klavti shipping and payment provider refactor ([fe43c3d](https://github.com/Vettvangur/Ekom/commit/fe43c3d40d9e00ab228bc91be32eee849dc72437))

## [0.2.25](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.24...Ekom-v0.2.25) (2026-01-28)


### Bug Fixes

* klaviyo, add formatted values and testing ([b317f7b](https://github.com/Vettvangur/Ekom/commit/b317f7b25e355162ba088ae32576655065b340a2))
* klaviyo, add formatted values and testing ([6f92783](https://github.com/Vettvangur/Ekom/commit/6f9278347e4e0fa158f28bba6a6e254f3e32f4cb))

## [0.2.24](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.23...Ekom-v0.2.24) (2026-01-28)


### Bug Fixes

* update revision in sample, init to set and log out errors ([2076596](https://github.com/Vettvangur/Ekom/commit/20765960d41a7d0fefdfd210a945c2ec5aa4f6d7))
* update revision in sample, init to set and log out errors ([f5baad9](https://github.com/Vettvangur/Ekom/commit/f5baad956cb80dd6fe46ec1896aa1b8043899c22))

## [0.2.23](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.22...Ekom-v0.2.23) (2026-01-28)


### Bug Fixes

* update firstname to fallback to name ([40e610d](https://github.com/Vettvangur/Ekom/commit/40e610d5d64fb4d9604354ec71cc9c34496ea251))
* update firstname to fallback to name ([6d710ea](https://github.com/Vettvangur/Ekom/commit/6d710ea462b2c83e3df93525d0beece1bbe11e66))

## [0.2.22](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.21...Ekom-v0.2.22) (2026-01-27)


### Bug Fixes

* fix circular dependency in firstname ([ad7023c](https://github.com/Vettvangur/Ekom/commit/ad7023c748e2990de7c17990b6bc09af3f7f7847))
* fix circular dependency in firstname ([57f00a4](https://github.com/Vettvangur/Ekom/commit/57f00a481aaad0a113752abd31e29d6b66f95ab3))

## [0.2.21](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.20...Ekom-v0.2.21) (2026-01-26)


### Bug Fixes

* klaviyo ship to address and make properties with setters. ekom: … ([8de4e9c](https://github.com/Vettvangur/Ekom/commit/8de4e9c0f128b2621a6c71d3726727e153dfac53))
* klaviyo ship to address and make properties with setters. ekom: refactor price objects ([5cd6e1c](https://github.com/Vettvangur/Ekom/commit/5cd6e1ce2327d663f3495716bd826058659d23ee))

## [0.2.20](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.19...Ekom-v0.2.20) (2026-01-25)


### Bug Fixes

* Ekom - Customer last name update, klaviyo placed order functionality and updated readme ([623aa1a](https://github.com/Vettvangur/Ekom/commit/623aa1a521da5c61ab434fabd715ef15ac5aef9c))
* klaviyo placed order events, enricher and service. Updated readme. ([cae3108](https://github.com/Vettvangur/Ekom/commit/cae31084733e3994a1e5b19b32c1ae12c9505671))

## [0.2.19](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.18...Ekom-v0.2.19) (2026-01-22)


### Bug Fixes

* Added klaviyo placed order tracking, Ekom events refactor to add inn ct ([bd6ed4d](https://github.com/Vettvangur/Ekom/commit/bd6ed4d850054ff0b715724964a6e762120d2c40))
* Added klaviyo placed order tracking, Ekom events refactor to add… ([4df125f](https://github.com/Vettvangur/Ekom/commit/4df125f403fb083900da704acdba88b7b8409551))

## [0.2.18](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.17...Ekom-v0.2.18) (2026-01-20)


### Bug Fixes

* img path error in u10 ([0f339f1](https://github.com/Vettvangur/Ekom/commit/0f339f1574f1f74ff57b33acc6f32b1137728e58))
* more refactoring ([74936f4](https://github.com/Vettvangur/Ekom/commit/74936f42a15c5acca7db481f419be27862a3b9c0))
* remove item groups ([107269b](https://github.com/Vettvangur/Ekom/commit/107269b7388140419ecc4142144d2282269290a3))

## [0.2.17](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.16...Ekom-v0.2.17) (2026-01-20)


### Bug Fixes

* clean up and add logging ([0cac5a3](https://github.com/Vettvangur/Ekom/commit/0cac5a33eec640e2334f6fa83a2ee6833c2cf3ab))
* clean up and add logging ([a3f5d23](https://github.com/Vettvangur/Ekom/commit/a3f5d23ee929501f4099dcf3d3616929ce1b40b8))

## [0.2.16](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.15...Ekom-v0.2.16) (2026-01-20)


### Bug Fixes

* Update newtonsoft version and ekom version in Klaviyo ([6994adb](https://github.com/Vettvangur/Ekom/commit/6994adb860e5603da8a2b8ade6e4b4396521f57e))

## [0.2.15](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.14...Ekom-v0.2.15) (2026-01-20)


### Bug Fixes

* bump versions and refactor solution ([c2f56e2](https://github.com/Vettvangur/Ekom/commit/c2f56e27fdea5cbfffaf0d9cfe22eff6651bec31))
* bump versions and refactor solution ([acb57b8](https://github.com/Vettvangur/Ekom/commit/acb57b8d59e291a8f7cc3b8d6188da31e29b0d22))
* refactor solution ([d9708f9](https://github.com/Vettvangur/Ekom/commit/d9708f910047d2ebf0d84c7de0cbbd71b308cad4))
* refactor solution ([3adc22a](https://github.com/Vettvangur/Ekom/commit/3adc22ad5af16d3ed2590a10f714d2d20dd40905))

## [0.2.14](https://github.com/Vettvangur/Ekom/compare/Ekom-v0.2.13...Ekom-v0.2.14) (2026-01-20)


### Bug Fixes

* update configs ([0ad8539](https://github.com/Vettvangur/Ekom/commit/0ad85390bacaf6e0b8b732f9489f7350ee259833))
