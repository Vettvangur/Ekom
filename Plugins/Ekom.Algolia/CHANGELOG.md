# Changelog

## Unreleased

### Features

* **algolia:** restore federated per-target caching and custom index targets on the current release line, including shared single-index cache entries and `BypassCache` support.

* **prices:** coalesce table-price notifications, resolve variant parents in the background, and batch price reads during indexing.

* **algolia:** index `DiscountAmount` and `DiscountPercentage` on product and variant records for filtering and ranking by discount.
* **algolia:** limit a content index to a root node and its descendants with `ContentIndexing:Indexes[*]:RootKey`.
* **algolia:** support `|splitcomma` for comma-separated product properties and facet attributes.
* **algolia:** automatically facet filterable metafields and rebuild product indexes when their definitions change.
* **algolia:** add optional variant-level product indexing for SKU search.
* **algolia:** optionally update indexed availability and stock after stock changes.
* **algolia:** prevent concurrent rebuilds for the same store.
* **algolia:** add scoped suppression for automatic incremental indexing during bulk changes.
* **algolia:** support standard and virtual sorted replicas, defaulting to virtual replicas.
* **algolia:** support per-store searchable attributes for product indexes and standard replicas.
* **algolia:** support indexing products through Algolia Collections transformations per store.
* **algolia:** allow complete indexing configuration per store with backward-compatible global fallback.
* **algolia:** configure custom ranking for product, category, and content indexes.
* **algolia:** support language-specific plural handling for product indexes.

### Bug Fixes

* **algolia:** round per-unit prices and discounts to currency precision and keep them within the Insights 16-character limit so a long decimal cannot invalidate an entire batch.
* **algolia:** limit a content index to the cultures of an Ekom store with `ContentIndexing:Indexes[*]:StoreAlias`, so culture-invariant content no longer creates an index for every Umbraco language.
* **algolia:** fall back to the store locale when a search or Insights event names a locale the store does not have, instead of targeting an index that is never built.
* **algolia:** send Insights events and stock availability updates from background workers so add-to-cart, checkout, and stock changes no longer wait on Algolia.
* **algolia:** delete previously indexed product records when an incremental index filter rejects the product, scoped to the affected locale and currency target.
* **algolia:** classify add-to-cart and purchase Insights conversions with ecommerce event subtypes.
* **algolia:** send ecommerce conversion object data using Algolia's per-item schema.
* **algolia:** fall back to Search API indexing when an index has no Collections task.
* **algolia:** make index rebuild lifecycle logs identify exact indexes and completion state.
* **algolia:** make collection transformation rebuilds resilient to transient transport failures.

## [0.2.86](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.85...Ekom.Algolia-v0.2.86) (2026-12-16)


### Miscellaneous Chores

* **Ekom.Algolia:** Synchronize Ekom.Algolia versions

## [0.2.85](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.84...Ekom.Algolia-v0.2.85) (2026-12-14)


### Bug Fixes

* **algolia:** keep Insights prices and discounts within 16 characters ([#1343](https://github.com/Vettvangur/Ekom/issues/1343)) ([d945b4f](https://github.com/Vettvangur/Ekom/commit/d945b4ff0047bee2f06a9b86e011dd26483adae9))

## [0.2.84](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.83...Ekom.Algolia-v0.2.84) (2026-12-13)


### Bug Fixes

* **core:** update Microsoft.Data.Sqlite to 8.0.34 for CVE-2025-6965 ([#1338](https://github.com/Vettvangur/Ekom/issues/1338)) ([d2fcf3c](https://github.com/Vettvangur/Ekom/commit/d2fcf3c83a33a24152d4b8b063184eff591058f8))

## [0.2.83](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.82...Ekom.Algolia-v0.2.83) (2026-12-10)


### Miscellaneous Chores

* **Ekom.Algolia:** Synchronize Ekom.Algolia versions

## [0.2.82](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.81...Ekom.Algolia-v0.2.82) (2026-12-08)


### Bug Fixes

* **algolia:** restore federated caching and custom index support ([#1316](https://github.com/Vettvangur/Ekom/issues/1316)) ([8894d74](https://github.com/Vettvangur/Ekom/commit/8894d748650c19d6c8805a4044c9d9b1105d16b3))

## [0.2.81](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.80...Ekom.Algolia-v0.2.81) (2026-11-26)


### Bug Fixes

* **algolia:** keep indexes within the cultures of the store ([#1267](https://github.com/Vettvangur/Ekom/issues/1267)) ([ddae31e](https://github.com/Vettvangur/Ekom/commit/ddae31e7dd0099fa94678d988058862377f027c5))

## [0.2.80](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.79...Ekom.Algolia-v0.2.80) (2026-11-25)


### Bug Fixes

* **algolia:** round the discount percentage to a whole number ([#1264](https://github.com/Vettvangur/Ekom/issues/1264)) ([b58dc24](https://github.com/Vettvangur/Ekom/commit/b58dc249dfa9b7c9d2c2f763cae5314c2469936f))

## [0.2.79](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.78...Ekom.Algolia-v0.2.79) (2026-11-25)


### Bug Fixes

* **algolia:** index the discount amount and percentage ([#1262](https://github.com/Vettvangur/Ekom/issues/1262)) ([0f76c7c](https://github.com/Vettvangur/Ekom/commit/0f76c7c9e50e9217d4d62719792b6de99946fe9e))

## [0.2.78](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.77...Ekom.Algolia-v0.2.78) (2026-11-20)


### Bug Fixes

* **algolia:** limit content indexes to an optional root node ([#1242](https://github.com/Vettvangur/Ekom/issues/1242)) ([e599d2e](https://github.com/Vettvangur/Ekom/commit/e599d2e2ffbbf6006df04422fb6b6f309f5d2f3a))

## [0.2.77](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.76...Ekom.Algolia-v0.2.77) (2026-11-18)


### Bug Fixes

* **packaging:** prepare the Ekom packages for the Umbraco Marketplace ([#1240](https://github.com/Vettvangur/Ekom/issues/1240)) ([d531094](https://github.com/Vettvangur/Ekom/commit/d53109423f7d86b25345dea950fff144e7fa1be7))

## [0.2.76](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.75...Ekom.Algolia-v0.2.76) (2026-11-17)


### Performance Improvements

* **algolia:** send Insights events and availability updates from background workers ([#1215](https://github.com/Vettvangur/Ekom/issues/1215)) ([bc72ac7](https://github.com/Vettvangur/Ekom/commit/bc72ac7a91e85e2bcfb543e42574ba9ca79c3810))

## [0.2.75](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.74...Ekom.Algolia-v0.2.75) (2026-11-16)


### Features

* **payments:** record payments on the order and own the provider contracts ([#1198](https://github.com/Vettvangur/Ekom/issues/1198)) ([963c8c0](https://github.com/Vettvangur/Ekom/commit/963c8c02be45d8ed2009ab0420fe3870e7068b4a))

## [0.2.74](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.73...Ekom.Algolia-v0.2.74) (2026-11-12)


### Bug Fixes

* **payments:** reference Ekom.Payments 1.0.0 and use Ekom.Payments.U19 on Umbraco 19 ([#1195](https://github.com/Vettvangur/Ekom/issues/1195)) ([958b96c](https://github.com/Vettvangur/Ekom/commit/958b96cbf99274b9c8dd233c45f6bf77b32faaeb))

## [0.2.73](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.72...Ekom.Algolia-v0.2.73) (2026-11-12)


### Miscellaneous Chores

* **Ekom.Algolia:** Synchronize Ekom.Algolia versions

## [0.2.72](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.71...Ekom.Algolia-v0.2.72) (2026-11-12)


### Features

* **u19:** add Umbraco 19 support ([#1170](https://github.com/Vettvangur/Ekom/issues/1170)) ([e724838](https://github.com/Vettvangur/Ekom/commit/e7248384f9161973955e5766bf7be8bea9e9711d))

## [0.2.71](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.70...Ekom.Algolia-v0.2.71) (2026-11-09)


### Features

* add optional database price storage ([#1128](https://github.com/Vettvangur/Ekom/issues/1128)) ([98525c8](https://github.com/Vettvangur/Ekom/commit/98525c8e922bc949d4b158230a729c9439733930))

## [0.2.70](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.69...Ekom.Algolia-v0.2.70) (2026-10-26)


### Bug Fixes

* **algolia:** Stock changes now update product availability in search ([#1044](https://github.com/Vettvangur/Ekom/issues/1044)) ([06a2145](https://github.com/Vettvangur/Ekom/commit/06a2145397df33b9022426ad0f867ea767850e1e))

## [0.2.69](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.68...Ekom.Algolia-v0.2.69) (2026-10-20)


### Features

* **algolia:** support comma-separated product facets ([#1042](https://github.com/Vettvangur/Ekom/issues/1042)) ([ae25811](https://github.com/Vettvangur/Ekom/commit/ae258116cd3494f6ce1eeade51a404496743b470))

## [0.2.68](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.67...Ekom.Algolia-v0.2.68) (2026-10-16)


### Bug Fixes

* **cache:** serialize Umbraco dates in invariant round-trip format ([#1038](https://github.com/Vettvangur/Ekom/issues/1038)) ([c658a2f](https://github.com/Vettvangur/Ekom/commit/c658a2f2c849714b28ac9b1d3520e185aba47060))

## [0.2.67](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.66...Ekom.Algolia-v0.2.67) (2026-10-13)


### Bug Fixes

* **algolia:** delete indexed products rejected by index filters ([#1022](https://github.com/Vettvangur/Ekom/issues/1022)) ([67baece](https://github.com/Vettvangur/Ekom/commit/67baece04039cf343bf8611e8134d75f31e5f644))

## [0.2.66](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.65...Ekom.Algolia-v0.2.66) (2026-10-13)


### Bug Fixes

* **algolia:** set query store alias during product rebuilds ([#1020](https://github.com/Vettvangur/Ekom/issues/1020)) ([f9a29e7](https://github.com/Vettvangur/Ekom/commit/f9a29e7df0f419ca9425ac01ce7140981cb2d815))

## [0.2.65](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.64...Ekom.Algolia-v0.2.65) (2026-10-13)


### Bug Fixes

* **algolia:** raise query events during incremental indexing ([#1016](https://github.com/Vettvangur/Ekom/issues/1016)) ([9f527f4](https://github.com/Vettvangur/Ekom/commit/9f527f410e9d839ccddd62677bb1e07059463964))

## [0.2.64](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.63...Ekom.Algolia-v0.2.64) (2026-10-13)


### Bug Fixes

* **algolia:** raise product query events during rebuilds ([#1014](https://github.com/Vettvangur/Ekom/issues/1014)) ([3bc3aad](https://github.com/Vettvangur/Ekom/commit/3bc3aad344db54abd8ddf4dcd0b43925d67d4d4e))

## [0.2.63](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.62...Ekom.Algolia-v0.2.63) (2026-09-28)


### Features

* **algolia:** facet filterable metafields automatically ([#947](https://github.com/Vettvangur/Ekom/issues/947)) ([4221373](https://github.com/Vettvangur/Ekom/commit/4221373958ae0833eecc9d49ccb10efd90fcd323))

## [0.2.62](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.61...Ekom.Algolia-v0.2.62) (2026-09-22)


### Bug Fixes

* **algolia:** reduce incremental index log noise ([#905](https://github.com/Vettvangur/Ekom/issues/905)) ([1b40604](https://github.com/Vettvangur/Ekom/commit/1b406043ec15e50486616e623a2c5100ce27a46d))

## [0.2.61](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.60...Ekom.Algolia-v0.2.61) (2026-09-18)


### Bug Fixes

* update catalog, imports, and Algolia integration ([#901](https://github.com/Vettvangur/Ekom/issues/901)) ([c578e31](https://github.com/Vettvangur/Ekom/commit/c578e3105a05aa2b27a6a93202aeb779d78be0b7))

## [0.2.60](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.59...Ekom.Algolia-v0.2.60) (2026-09-17)


### Features

* **algolia:** configure custom ranking ([#897](https://github.com/Vettvangur/Ekom/issues/897)) ([f1661f1](https://github.com/Vettvangur/Ekom/commit/f1661f1d77229a5cdd8545999372c73e5e854792))

## [0.2.59](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.58...Ekom.Algolia-v0.2.59) (2026-09-16)


### Bug Fixes

* **algolia:** add safe collections fallback ([#895](https://github.com/Vettvangur/Ekom/issues/895)) ([646e895](https://github.com/Vettvangur/Ekom/commit/646e895fb232ac3dc64b4711b93e92bedeea4840))

## [0.2.58](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.57...Ekom.Algolia-v0.2.58) (2026-09-16)


### Bug Fixes

* **algolia:** stabilize collection index rebuilds ([#893](https://github.com/Vettvangur/Ekom/issues/893)) ([0144e4f](https://github.com/Vettvangur/Ekom/commit/0144e4ff40866e00cdeb4823922eba737997220a))

## [0.2.57](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.56...Ekom.Algolia-v0.2.57) (2026-09-16)


### Features

* **algolia:** support per-store indexing presets ([#888](https://github.com/Vettvangur/Ekom/issues/888)) ([cb431a6](https://github.com/Vettvangur/Ekom/commit/cb431a6639e64a40d9d4f84b3e7a17aead643016))

## [0.2.56](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.55...Ekom.Algolia-v0.2.56) (2026-09-11)


### Features

* **reservations:** replace Hangfire with native SQL reservations ([#858](https://github.com/Vettvangur/Ekom/issues/858)) ([5e5e095](https://github.com/Vettvangur/Ekom/commit/5e5e09545a7349cf9067a3e3588ab856972488bf))

## [0.2.55](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.54...Ekom.Algolia-v0.2.55) (2026-09-11)


### Bug Fixes

* **algolia:** coordinate store rebuilds ([#850](https://github.com/Vettvangur/Ekom/issues/850)) ([96ba031](https://github.com/Vettvangur/Ekom/commit/96ba031122f6fd5f87865427ca7f02d10d9187bd))

## [0.2.54](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.53...Ekom.Algolia-v0.2.54) (2026-09-11)


### Features

* **algolia:** suppress incremental indexing ([#848](https://github.com/Vettvangur/Ekom/issues/848)) ([cb85923](https://github.com/Vettvangur/Ekom/commit/cb85923e2fe0e57ed9cc2242e09ce077fcb2f67c))

## [0.2.53](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.52...Ekom.Algolia-v0.2.53) (2026-09-08)


### Features

* **algolia:** filter indexed products and expose price displays ([#838](https://github.com/Vettvangur/Ekom/issues/838)) ([841a8d0](https://github.com/Vettvangur/Ekom/commit/841a8d00e4a3a30df1d737efc14a7308fcac6317))

## [0.2.52](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.51...Ekom.Algolia-v0.2.52) (2026-09-07)


### Features

* **algolia:** coordinate full index rebuilds ([#834](https://github.com/Vettvangur/Ekom/issues/834)) ([1ec8184](https://github.com/Vettvangur/Ekom/commit/1ec8184d32ae9007d6ae1d014014a0cb21901172))

## [0.2.51](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.50...Ekom.Algolia-v0.2.51) (2026-09-03)


### Bug Fixes

* **algolia:** send ISO currency for insights events ([#819](https://github.com/Vettvangur/Ekom/issues/819)) ([1ce2041](https://github.com/Vettvangur/Ekom/commit/1ce20417e98dc47fcb3d1527803d0a9b6836973e))

## [0.2.50](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.49...Ekom.Algolia-v0.2.50) (2026-09-03)


### Bug Fixes

* **algolia:** send ecommerce conversion object data ([#817](https://github.com/Vettvangur/Ekom/issues/817)) ([87a77fc](https://github.com/Vettvangur/Ekom/commit/87a77fc5480ae6f1cc5284c52bb6dc898f0fc991))

## [0.2.49](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.48...Ekom.Algolia-v0.2.49) (2026-09-03)


### Bug Fixes

* **algolia:** configure availability updates per store ([#814](https://github.com/Vettvangur/Ekom/issues/814)) ([5ac71b6](https://github.com/Vettvangur/Ekom/commit/5ac71b6f77764c576193ae8434cc9940ff8f41d1))

## [0.2.48](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.47...Ekom.Algolia-v0.2.48) (2026-09-02)


### Features

* **algolia:** update availability after stock changes ([#812](https://github.com/Vettvangur/Ekom/issues/812)) ([08aca91](https://github.com/Vettvangur/Ekom/commit/08aca91fce11698b89419095c9165d91c46c99aa))

## [0.2.47](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.46...Ekom.Algolia-v0.2.47) (2026-09-02)


### Features

* **algolia:** correlate insights with order lines ([#810](https://github.com/Vettvangur/Ekom/issues/810)) ([e89b7ef](https://github.com/Vettvangur/Ekom/commit/e89b7efb7c29181fdfd4874c13fbce8916c2d098))

## [0.2.46](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.45...Ekom.Algolia-v0.2.46) (2026-09-02)


### Features

* **u18:** add Umbraco 18 support ([#808](https://github.com/Vettvangur/Ekom/issues/808)) ([84b9c19](https://github.com/Vettvangur/Ekom/commit/84b9c1902900b6e3fdfc593545a1a4c6bb7c4be8))

## [0.2.45](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.44...Ekom.Algolia-v0.2.45) (2026-09-02)


### Bug Fixes

* **algolia:** send conversion object data as arrays ([#806](https://github.com/Vettvangur/Ekom/issues/806)) ([2c8fbf3](https://github.com/Vettvangur/Ekom/commit/2c8fbf32f34f0bd5e1579c6347c8eb79d722b249))

## [0.2.44](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.43...Ekom.Algolia-v0.2.44) (2026-08-25)


### Bug Fixes

* **algolia:** aggregate variant facets on products ([#798](https://github.com/Vettvangur/Ekom/issues/798)) ([9e1870d](https://github.com/Vettvangur/Ekom/commit/9e1870d5b1296bd6ed698e7fc1faf65a00f9acdf))

## [0.2.43](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.42...Ekom.Algolia-v0.2.43) (2026-08-24)


### Bug Fixes

* **algolia:** preserve configured facet settings ([#794](https://github.com/Vettvangur/Ekom/issues/794)) ([4849205](https://github.com/Vettvangur/Ekom/commit/48492058043e3dae14723eff70aa4b4463744180))

## [0.2.42](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.41...Ekom.Algolia-v0.2.42) (2026-08-21)


### Features

* **algolia:** add configurable facet and language settings ([#792](https://github.com/Vettvangur/Ekom/issues/792)) ([337e996](https://github.com/Vettvangur/Ekom/commit/337e9967a01000d1dfaa980c4570802c176e1574))

## [0.2.41](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.40...Ekom.Algolia-v0.2.41) (2026-08-21)


### Bug Fixes

* **products:** add summary property editor ([#787](https://github.com/Vettvangur/Ekom/issues/787)) ([a8661d8](https://github.com/Vettvangur/Ekom/commit/a8661d82db7fefa34653b3b139f7eabdb54506ae))

## [0.2.40](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.39...Ekom.Algolia-v0.2.40) (2026-08-20)


### Bug Fixes

* improve metafield indexing and import timestamps ([#785](https://github.com/Vettvangur/Ekom/issues/785)) ([dbf2f0a](https://github.com/Vettvangur/Ekom/commit/dbf2f0a309b102f496491c06dae49502b4150b9f))

## [0.2.39](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.38...Ekom.Algolia-v0.2.39) (2026-08-20)


### Features

* **algolia:** add category page identifiers ([#783](https://github.com/Vettvangur/Ekom/issues/783)) ([179a1b8](https://github.com/Vettvangur/Ekom/commit/179a1b86d871ca265841415f8cbc8bd9e6be6e4b))

## [0.2.38](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.37...Ekom.Algolia-v0.2.38) (2026-08-19)


### Features

* add Algolia transforms and optimize imports ([#776](https://github.com/Vettvangur/Ekom/issues/776)) ([2f5057b](https://github.com/Vettvangur/Ekom/commit/2f5057b92149505ea2046bdb366f7a90dc296c36))

## [0.2.37](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.36...Ekom.Algolia-v0.2.37) (2026-08-18)


### Bug Fixes

* **algolia:** handle initial index rebuilds ([#774](https://github.com/Vettvangur/Ekom/issues/774)) ([00639d6](https://github.com/Vettvangur/Ekom/commit/00639d6259c39ef69101a43ab6e0c2360cf27555))

## [0.2.36](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.35...Ekom.Algolia-v0.2.36) (2026-08-18)


### Bug Fixes

* **algolia:** handle oversized content records ([#764](https://github.com/Vettvangur/Ekom/issues/764)) ([a9bbfd6](https://github.com/Vettvangur/Ekom/commit/a9bbfd6e02dabb43ac1298f214f644bdc2db454d))

## [0.2.35](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.34...Ekom.Algolia-v0.2.35) (2026-07-08)


### Features

* **algolia:** add variant indexing ([#680](https://github.com/Vettvangur/Ekom/issues/680)) ([9b61bd9](https://github.com/Vettvangur/Ekom/commit/9b61bd9a4864763cd370c629956735ac6a24d4af))

## [0.2.34](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.33...Ekom.Algolia-v0.2.34) (2026-07-08)


### Bug Fixes

* **algolia:** allow U17 browser rebuild trigger ([#678](https://github.com/Vettvangur/Ekom/issues/678)) ([bec36fe](https://github.com/Vettvangur/Ekom/commit/bec36fe475d26b9e6a305fdecb1e789c8d14eece))

## [0.2.33](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.32...Ekom.Algolia-v0.2.33) (2026-07-07)


### Bug Fixes

* **ci:** build Ekom packages before plugins ([#668](https://github.com/Vettvangur/Ekom/issues/668)) ([1d536ac](https://github.com/Vettvangur/Ekom/commit/1d536ac5ba503e220060dee82f7d7e8d3779441e))

## [0.2.32](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.31...Ekom.Algolia-v0.2.32) (2026-07-07)


### Features

* **umbraco:** add Umbraco 17 support ([#664](https://github.com/Vettvangur/Ekom/issues/664)) ([c757fa5](https://github.com/Vettvangur/Ekom/commit/c757fa5686b851d3c58eb80237c7afdeb74bcc71))

## [0.2.31](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.30...Ekom.Algolia-v0.2.31) (2026-07-07)


### Bug Fixes

* **payments:** update provider packages ([#662](https://github.com/Vettvangur/Ekom/issues/662)) ([bc63e58](https://github.com/Vettvangur/Ekom/commit/bc63e58bcdf27ec29472ba55e4678e4084ad6896))

## [0.2.30](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.29...Ekom.Algolia-v0.2.30) (2026-06-29)


### Features

* **algolia:** add federated search ([#652](https://github.com/Vettvangur/Ekom/issues/652)) ([8a309be](https://github.com/Vettvangur/Ekom/commit/8a309be790b177b63189c6414b9a8e66ff62136d))

## [0.2.29](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.28...Ekom.Algolia-v0.2.29) (2026-06-28)


### Features

* **algolia:** add federated search ([#650](https://github.com/Vettvangur/Ekom/issues/650)) ([320ad43](https://github.com/Vettvangur/Ekom/commit/320ad43f18ac775cc147089d1ca39de74d3b575b))

## [0.2.28](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.27...Ekom.Algolia-v0.2.28) (2026-06-08)


### Bug Fixes

* stock buffer fallback ([#622](https://github.com/Vettvangur/Ekom/issues/622)) ([ea14a8d](https://github.com/Vettvangur/Ekom/commit/ea14a8dc60df30ae450bc49dd2cf19213a351a7e))

## [0.2.27](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.26...Ekom.Algolia-v0.2.27) (2026-06-08)


### Bug Fixes

* **stock:** resolve buffer values dynamically ([#620](https://github.com/Vettvangur/Ekom/issues/620)) ([620177f](https://github.com/Vettvangur/Ekom/commit/620177f055a5ad18ea8b69d4f54a7a8bae4c33f4))

## [0.2.26](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.25...Ekom.Algolia-v0.2.26) (2026-06-07)


### Bug Fixes

* **payments:** update package versions ([#614](https://github.com/Vettvangur/Ekom/issues/614)) ([21800dc](https://github.com/Vettvangur/Ekom/commit/21800dcf499aeb20b42990e14d0e2e51c87d880c))

## [0.2.25](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.24...Ekom.Algolia-v0.2.25) (2026-06-03)


### Bug Fixes

* **payments:** update payment packages ([#577](https://github.com/Vettvangur/Ekom/issues/577)) ([acc9adb](https://github.com/Vettvangur/Ekom/commit/acc9adb1ce51a1bdc1bc9c88253b6fda7ca6e8de))

## [0.2.24](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.23...Ekom.Algolia-v0.2.24) (2026-05-04)


### Bug Fixes

* **algolia:** use highest category ranking ([#523](https://github.com/Vettvangur/Ekom/issues/523)) ([760d9d1](https://github.com/Vettvangur/Ekom/commit/760d9d107cd299a3966028e041de02c8b6a7d71e))

## [0.2.23](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.22...Ekom.Algolia-v0.2.23) (2026-05-04)


### Features

* **algolia:** add product ranking fields ([#521](https://github.com/Vettvangur/Ekom/issues/521)) ([319ff13](https://github.com/Vettvangur/Ekom/commit/319ff13a5fbd6461130afbdc2556c2da40ed61ef))

## [0.2.22](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.21...Ekom.Algolia-v0.2.22) (2026-04-30)


### Bug Fixes

* make catalog search async and improve algolia search ([#517](https://github.com/Vettvangur/Ekom/issues/517)) ([9e7048e](https://github.com/Vettvangur/Ekom/commit/9e7048e755ab931b7100304e98d4cc5842b51e00))

## [0.2.21](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.20...Ekom.Algolia-v0.2.21) (2026-04-23)


### Features

* **algolia:** add standalone category indexing and search ([#507](https://github.com/Vettvangur/Ekom/issues/507)) ([5c609a4](https://github.com/Vettvangur/Ekom/commit/5c609a4df94a9c2c225b5b1cf4a9554f9de117f7))

## [0.2.20](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.19...Ekom.Algolia-v0.2.20) (2026-04-23)


### Bug Fixes

* **algolia:** support explicit metafield indexing ([#505](https://github.com/Vettvangur/Ekom/issues/505)) ([381054f](https://github.com/Vettvangur/Ekom/commit/381054f3a5d1383ce6fdc5f9126b91afcf90ba86))

## [0.2.19](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.18...Ekom.Algolia-v0.2.19) (2026-04-23)


### Bug Fixes

* **algolia:** stop prefixing indexed urls ([#503](https://github.com/Vettvangur/Ekom/issues/503)) ([09f8ff1](https://github.com/Vettvangur/Ekom/commit/09f8ff1876be8e58cd335f57ad9d845b44773e45))

## [0.2.18](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.17...Ekom.Algolia-v0.2.18) (2026-04-22)


### Bug Fixes

* **algolia:** add array product property modifier ([#501](https://github.com/Vettvangur/Ekom/issues/501)) ([ddba50e](https://github.com/Vettvangur/Ekom/commit/ddba50ee39bb0782ea8a64ed0e894b791b6089ef))

## [0.2.17](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.16...Ekom.Algolia-v0.2.17) (2026-04-22)


### Bug Fixes

* **algolia:** warn on invalid store domains ([#499](https://github.com/Vettvangur/Ekom/issues/499)) ([d502a14](https://github.com/Vettvangur/Ekom/commit/d502a14dc2c87bb2fb790a0ed5a2f082dca791e5))

## [0.2.16](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.15...Ekom.Algolia-v0.2.16) (2026-04-22)


### Bug Fixes

* **algolia:** tighten indexed product property values ([#497](https://github.com/Vettvangur/Ekom/issues/497)) ([738e686](https://github.com/Vettvangur/Ekom/commit/738e6861b1138078cb169af63681c293e8d1e76b))

## [0.2.15](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.14...Ekom.Algolia-v0.2.15) (2026-04-21)


### Bug Fixes

* **product:** honor configured primary variant ([#491](https://github.com/Vettvangur/Ekom/issues/491)) ([0cf7777](https://github.com/Vettvangur/Ekom/commit/0cf7777ed166d12e4d6981c6d995cc68a66d8284))

## [0.2.14](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.13...Ekom.Algolia-v0.2.14) (2026-04-20)


### Bug Fixes

* **tracking:** preserve consented attribution across visits ([#482](https://github.com/Vettvangur/Ekom/issues/482)) ([68a49e8](https://github.com/Vettvangur/Ekom/commit/68a49e89baca343f268f570b2cf2a2d932379b00))

## [0.2.13](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.12...Ekom.Algolia-v0.2.13) (2026-04-20)


### Bug Fixes

* improve tracking capture and manager view ([#480](https://github.com/Vettvangur/Ekom/issues/480)) ([bef7146](https://github.com/Vettvangur/Ekom/commit/bef714659fd1df6de4cf589acaddd1ab9a37fbcf))

## [0.2.12](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.11...Ekom.Algolia-v0.2.12) (2026-04-15)


### Features

* add core tracking with built-in CookieHub consent ([#458](https://github.com/Vettvangur/Ekom/issues/458)) ([c71ac4b](https://github.com/Vettvangur/Ekom/commit/c71ac4b9fac0933ee96c95e9c547d36ab0c171e3))

## [0.2.11](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.10...Ekom.Algolia-v0.2.11) (2026-04-15)


### Bug Fixes

* add ordernumber in payments settings ([#452](https://github.com/Vettvangur/Ekom/issues/452)) ([2c3b664](https://github.com/Vettvangur/Ekom/commit/2c3b664365d5aea8c834224be27d4387b9ed7e43))

## [0.2.10](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.9...Ekom.Algolia-v0.2.10) (2026-03-27)


### Features

* add payment return callback flow ([#442](https://github.com/Vettvangur/Ekom/issues/442)) ([b41aa3d](https://github.com/Vettvangur/Ekom/commit/b41aa3d3bfb4c2020d4f65e0fc3d2e167f2b5b8f))

## [0.2.9](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.8...Ekom.Algolia-v0.2.9) (2026-03-19)


### Bug Fixes

* algolia category levels added ([#423](https://github.com/Vettvangur/Ekom/issues/423)) ([ec2353b](https://github.com/Vettvangur/Ekom/commit/ec2353be355a632ac6fd599800b71f3dd782389b))

## [0.2.8](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.7...Ekom.Algolia-v0.2.8) (2026-03-19)


### Bug Fixes

* import saved enable backorder ([#417](https://github.com/Vettvangur/Ekom/issues/417)) ([6dfc43f](https://github.com/Vettvangur/Ekom/commit/6dfc43f1037686202a13d5f8d748f458d7357b2e))

## [0.2.7](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.6...Ekom.Algolia-v0.2.7) (2026-03-18)


### Bug Fixes

* algolia search feature with a demo in site ([#413](https://github.com/Vettvangur/Ekom/issues/413)) ([0c2480f](https://github.com/Vettvangur/Ekom/commit/0c2480f22227462531cd2bc0341f95b60acbade1))

## [0.2.6](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.5...Ekom.Algolia-v0.2.6) (2026-03-17)


### Bug Fixes

* algolia reindex and product index fields ([#411](https://github.com/Vettvangur/Ekom/issues/411)) ([f6c4c06](https://github.com/Vettvangur/Ekom/commit/f6c4c0695f8fa2f33a90c9fd7ea9e2e4822be3f8))

## [0.2.5](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.4...Ekom.Algolia-v0.2.5) (2026-03-17)


### Bug Fixes

* algolia, add primary image url ([#409](https://github.com/Vettvangur/Ekom/issues/409)) ([104720c](https://github.com/Vettvangur/Ekom/commit/104720cc5ebf6ced9e262c7d0024c9d785e0c97d))

## [0.2.4](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.3...Ekom.Algolia-v0.2.4) (2026-03-17)


### Bug Fixes

* algolia controller to rebuild index ([#407](https://github.com/Vettvangur/Ekom/issues/407)) ([3ae1be5](https://github.com/Vettvangur/Ekom/commit/3ae1be524818e61ded7a96e380a43fd9b7201248))

## [0.2.3](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.2...Ekom.Algolia-v0.2.3) (2026-03-13)


### Bug Fixes

* Algolia debug logging ([#395](https://github.com/Vettvangur/Ekom/issues/395)) ([9f8d9f6](https://github.com/Vettvangur/Ekom/commit/9f8d9f63d5ff48ce74613ccd1aa6f5f54971b5e5))

## [0.2.2](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.1...Ekom.Algolia-v0.2.2) (2026-03-13)

### Bug Fixes

* algolia product index update ([#393](https://github.com/Vettvangur/Ekom/issues/393)) ([d5b7676](https://github.com/Vettvangur/Ekom/commit/d5b76766e93373a682275cfada21b89b1ecb2e0b))

## [0.2.1](https://github.com/Vettvangur/Ekom/compare/Ekom.Algolia-v0.2.0...Ekom.Algolia-v0.2.1) (2026-03-09)


### Bug Fixes

* Algolia Plugin ([dbeff92](https://github.com/Vettvangur/Ekom/commit/dbeff924baf71b7beb92267d8ded4fa2d432c879))
* Algolia Plugin ([bc59138](https://github.com/Vettvangur/Ekom/commit/bc59138a4b604cc5e3d6394d37a4fe70a7473525))
* project solution refactoring ([b5695e7](https://github.com/Vettvangur/Ekom/commit/b5695e7bea3806696ed4078ddd41a2f708d8bf4b))

## 0.2.0
- Initial Ekom.Algolia plugin scaffolding.
