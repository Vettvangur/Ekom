# Changelog

## Unreleased

### Features

* Allow checkout customers to select email marketing, SMS marketing, or both using channel-specific fields. Include the customer's phone number in subscription requests. The legacy combined consent field remains an additional opt-in that subscribes both channels regardless of channel-specific values; clear it on existing carts when migrating to separate choices.

## [0.2.111](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.110...Ekom.Klaviyo-v0.2.111) (2026-12-16)


### Miscellaneous Chores

* **Ekom.Klaviyo:** Synchronize Ekom.Klaviyo versions

## [0.2.110](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.109...Ekom.Klaviyo-v0.2.110) (2026-12-13)


### Bug Fixes

* **core:** update Microsoft.Data.Sqlite to 8.0.34 for CVE-2025-6965 ([#1338](https://github.com/Vettvangur/Ekom/issues/1338)) ([d2fcf3c](https://github.com/Vettvangur/Ekom/commit/d2fcf3c83a33a24152d4b8b063184eff591058f8))

## [0.2.109](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.108...Ekom.Klaviyo-v0.2.109) (2026-12-10)


### Miscellaneous Chores

* **Ekom.Klaviyo:** Synchronize Ekom.Klaviyo versions

## [0.2.108](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.107...Ekom.Klaviyo-v0.2.108) (2026-11-18)


### Bug Fixes

* **packaging:** prepare the Ekom packages for the Umbraco Marketplace ([#1240](https://github.com/Vettvangur/Ekom/issues/1240)) ([d531094](https://github.com/Vettvangur/Ekom/commit/d53109423f7d86b25345dea950fff144e7fa1be7))

## [0.2.107](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.106...Ekom.Klaviyo-v0.2.107) (2026-11-16)


### Features

* **payments:** record payments on the order and own the provider contracts ([#1198](https://github.com/Vettvangur/Ekom/issues/1198)) ([963c8c0](https://github.com/Vettvangur/Ekom/commit/963c8c02be45d8ed2009ab0420fe3870e7068b4a))

## [0.2.106](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.105...Ekom.Klaviyo-v0.2.106) (2026-11-12)


### Bug Fixes

* **payments:** reference Ekom.Payments 1.0.0 and use Ekom.Payments.U19 on Umbraco 19 ([#1195](https://github.com/Vettvangur/Ekom/issues/1195)) ([958b96c](https://github.com/Vettvangur/Ekom/commit/958b96cbf99274b9c8dd233c45f6bf77b32faaeb))

## [0.2.105](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.104...Ekom.Klaviyo-v0.2.105) (2026-11-12)


### Miscellaneous Chores

* **Ekom.Klaviyo:** Synchronize Ekom.Klaviyo versions

## [0.2.104](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.103...Ekom.Klaviyo-v0.2.104) (2026-11-12)


### Features

* **u19:** add Umbraco 19 support ([#1170](https://github.com/Vettvangur/Ekom/issues/1170)) ([e724838](https://github.com/Vettvangur/Ekom/commit/e7248384f9161973955e5766bf7be8bea9e9711d))

## [0.2.103](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.102...Ekom.Klaviyo-v0.2.103) (2026-10-27)


### Features

* **klaviyo:** support separate checkout marketing consent channels ([#1048](https://github.com/Vettvangur/Ekom/issues/1048)) ([0709b9c](https://github.com/Vettvangur/Ekom/commit/0709b9cf64629c9499dae062e7fdc45cd7f0fb02))

## [0.2.102](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.101...Ekom.Klaviyo-v0.2.102) (2026-09-11)


### Features

* **reservations:** replace Hangfire with native SQL reservations ([#858](https://github.com/Vettvangur/Ekom/issues/858)) ([5e5e095](https://github.com/Vettvangur/Ekom/commit/5e5e09545a7349cf9067a3e3588ab856972488bf))

## [0.2.101](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.100...Ekom.Klaviyo-v0.2.101) (2026-09-02)


### Features

* **u18:** add Umbraco 18 support ([#808](https://github.com/Vettvangur/Ekom/issues/808)) ([84b9c19](https://github.com/Vettvangur/Ekom/commit/84b9c1902900b6e3fdfc593545a1a4c6bb7c4be8))

## [0.2.100](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.99...Ekom.Klaviyo-v0.2.100) (2026-07-13)


### Bug Fixes

* **klaviyo:** resolve categories in order culture ([#695](https://github.com/Vettvangur/Ekom/issues/695)) ([e19d862](https://github.com/Vettvangur/Ekom/commit/e19d862087f43c5a2fdbaa5e990705cdd23f77e8))

## [0.2.99](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.98...Ekom.Klaviyo-v0.2.99) (2026-07-07)


### Bug Fixes

* **ci:** build Ekom packages before plugins ([#668](https://github.com/Vettvangur/Ekom/issues/668)) ([1d536ac](https://github.com/Vettvangur/Ekom/commit/1d536ac5ba503e220060dee82f7d7e8d3779441e))

## [0.2.98](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.97...Ekom.Klaviyo-v0.2.98) (2026-07-07)


### Features

* **umbraco:** add Umbraco 17 support ([#666](https://github.com/Vettvangur/Ekom/issues/666)) ([d07ff17](https://github.com/Vettvangur/Ekom/commit/d07ff171f811cee90ba39637da32e2babfc988df))

## [0.2.97](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.96...Ekom.Klaviyo-v0.2.97) (2026-07-07)


### Features

* **umbraco:** add Umbraco 17 support ([#664](https://github.com/Vettvangur/Ekom/issues/664)) ([c757fa5](https://github.com/Vettvangur/Ekom/commit/c757fa5686b851d3c58eb80237c7afdeb74bcc71))

## [0.2.96](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.95...Ekom.Klaviyo-v0.2.96) (2026-07-07)


### Bug Fixes

* **payments:** update provider packages ([#662](https://github.com/Vettvangur/Ekom/issues/662)) ([bc63e58](https://github.com/Vettvangur/Ekom/commit/bc63e58bcdf27ec29472ba55e4678e4084ad6896))

## [0.2.95](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.94...Ekom.Klaviyo-v0.2.95) (2026-07-06)


### Bug Fixes

* **klaviyo:** resolve feed URLs by request culture ([#660](https://github.com/Vettvangur/Ekom/issues/660)) ([27052d7](https://github.com/Vettvangur/Ekom/commit/27052d7b381861fd4ccd13bc0f8fc8ee2891bb19))

## [0.2.94](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.93...Ekom.Klaviyo-v0.2.94) (2026-07-06)


### Bug Fixes

* **klaviyo:** support separate image base URL ([#658](https://github.com/Vettvangur/Ekom/issues/658)) ([981dc41](https://github.com/Vettvangur/Ekom/commit/981dc4107fb7f0ebc0c1ccf7d1d2d2ce683b59ad))

## [0.2.93](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.92...Ekom.Klaviyo-v0.2.93) (2026-06-23)


### Bug Fixes

* **klaviyo:** support phone-only sms subscriptions ([#642](https://github.com/Vettvangur/Ekom/issues/642)) ([65c106a](https://github.com/Vettvangur/Ekom/commit/65c106ac20290f31be07f15a887b598b890e1dc6))

## [0.2.92](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.91...Ekom.Klaviyo-v0.2.92) (2026-06-23)


### Bug Fixes

* **klaviyo:** add sms and push subscription helpers ([#638](https://github.com/Vettvangur/Ekom/issues/638)) ([7a5a191](https://github.com/Vettvangur/Ekom/commit/7a5a191e6dd785bbab473a670aa9dd840529b636))

## [0.2.91](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.90...Ekom.Klaviyo-v0.2.91) (2026-06-08)


### Bug Fixes

* stock buffer fallback ([#622](https://github.com/Vettvangur/Ekom/issues/622)) ([ea14a8d](https://github.com/Vettvangur/Ekom/commit/ea14a8dc60df30ae450bc49dd2cf19213a351a7e))

## [0.2.90](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.89...Ekom.Klaviyo-v0.2.90) (2026-06-08)


### Bug Fixes

* **stock:** resolve buffer values dynamically ([#620](https://github.com/Vettvangur/Ekom/issues/620)) ([620177f](https://github.com/Vettvangur/Ekom/commit/620177f055a5ad18ea8b69d4f54a7a8bae4c33f4))

## [0.2.89](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.88...Ekom.Klaviyo-v0.2.89) (2026-06-07)


### Bug Fixes

* **payments:** update package versions ([#614](https://github.com/Vettvangur/Ekom/issues/614)) ([21800dc](https://github.com/Vettvangur/Ekom/commit/21800dcf499aeb20b42990e14d0e2e51c87d880c))

## [0.2.88](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.87...Ekom.Klaviyo-v0.2.88) (2026-06-07)


### Bug Fixes

* **klaviyo:** add formatted order VAT total ([#612](https://github.com/Vettvangur/Ekom/issues/612)) ([6113c21](https://github.com/Vettvangur/Ekom/commit/6113c21aed762c1ff46b282ff5a012a06a8c6408))

## [0.2.87](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.86...Ekom.Klaviyo-v0.2.87) (2026-06-05)


### Bug Fixes

* **klaviyo:** add orderline VAT fields ([#608](https://github.com/Vettvangur/Ekom/issues/608)) ([e4df6b1](https://github.com/Vettvangur/Ekom/commit/e4df6b104fe7d613b0ca0b731861510c7020c1a9))

## [0.2.86](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.85...Ekom.Klaviyo-v0.2.86) (2026-06-03)


### Bug Fixes

* **payments:** update payment packages ([#577](https://github.com/Vettvangur/Ekom/issues/577)) ([acc9adb](https://github.com/Vettvangur/Ekom/commit/acc9adb1ce51a1bdc1bc9c88253b6fda7ca6e8de))

## [0.2.85](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.84...Ekom.Klaviyo-v0.2.85) (2026-06-01)


### Bug Fixes

* **klaviyo:** include locale on profile updates ([#561](https://github.com/Vettvangur/Ekom/issues/561)) ([417b0f7](https://github.com/Vettvangur/Ekom/commit/417b0f7e787936087a284aa70872f7b1f6a67753))

## [0.2.84](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.83...Ekom.Klaviyo-v0.2.84) (2026-05-30)


### Bug Fixes

* **klaviyo:** include language on placed orders ([#557](https://github.com/Vettvangur/Ekom/issues/557)) ([0acb728](https://github.com/Vettvangur/Ekom/commit/0acb728393cecb1613aa8dd286ebd3646e1986d2))

## [0.2.83](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.82...Ekom.Klaviyo-v0.2.83) (2026-05-29)


### Bug Fixes

* **klaviyo:** scope feed ids by language ([#555](https://github.com/Vettvangur/Ekom/issues/555)) ([88d8e16](https://github.com/Vettvangur/Ekom/commit/88d8e1658e55393e1534ec1c68e7de37a7485297))

## [0.2.82](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.81...Ekom.Klaviyo-v0.2.82) (2026-05-29)


### Bug Fixes

* **klaviyo:** use public store API for feed ([#553](https://github.com/Vettvangur/Ekom/issues/553)) ([bf6890c](https://github.com/Vettvangur/Ekom/commit/bf6890c961c9d7ec18b1a64d7c58dd0c4d1b5164))

## [0.2.81](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.80...Ekom.Klaviyo-v0.2.81) (2026-05-29)


### Bug Fixes

* Fix Klaviyo feed culture context ([#551](https://github.com/Vettvangur/Ekom/issues/551)) ([586534d](https://github.com/Vettvangur/Ekom/commit/586534d99545e2d172b923715d825d1c0e1bac67))

## [0.2.80](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.79...Ekom.Klaviyo-v0.2.80) (2026-05-20)


### Bug Fixes

* **klaviyo:** request profile subscriptions correctly ([#547](https://github.com/Vettvangur/Ekom/issues/547)) ([4994a87](https://github.com/Vettvangur/Ekom/commit/4994a87b1be0e740b827fea7398533150f0a5fd6))

## [0.2.79](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.78...Ekom.Klaviyo-v0.2.79) (2026-05-15)


### Bug Fixes

* **vat:** parse rates using invariant culture ([#543](https://github.com/Vettvangur/Ekom/issues/543)) ([f567af6](https://github.com/Vettvangur/Ekom/commit/f567af695342bb8a984a731b0ac27294f3dbac06))

## [0.2.78](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.77...Ekom.Klaviyo-v0.2.78) (2026-05-15)


### Bug Fixes

* **umbraco:** use decimal VAT fields ([#541](https://github.com/Vettvangur/Ekom/issues/541)) ([c7f9647](https://github.com/Vettvangur/Ekom/commit/c7f96478f18fb6e3d0bd6507c10b03eaca01a8fd))

## [0.2.77](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.76...Ekom.Klaviyo-v0.2.77) (2026-05-12)


### Features

* **klaviyo:** enrich product feed pricing ([#537](https://github.com/Vettvangur/Ekom/issues/537)) ([7a75957](https://github.com/Vettvangur/Ekom/commit/7a759573f6fa5a031d4aeac3f94eb901e20500af))

## [0.2.76](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.75...Ekom.Klaviyo-v0.2.76) (2026-05-06)


### Bug Fixes

* **klaviyo:** exclude feed products without images ([#535](https://github.com/Vettvangur/Ekom/issues/535)) ([a5ee422](https://github.com/Vettvangur/Ekom/commit/a5ee422c9f21868104d383bd9ac99e030c33efad))

## [0.2.75](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.74...Ekom.Klaviyo-v0.2.75) (2026-05-06)


### Bug Fixes

* **klaviyo:** add formatted discount value ([#531](https://github.com/Vettvangur/Ekom/issues/531)) ([8c03a56](https://github.com/Vettvangur/Ekom/commit/8c03a5659777497266e39b582332bee6ce80d921))

## [0.2.74](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.73...Ekom.Klaviyo-v0.2.74) (2026-05-05)


### Bug Fixes

* **klaviyo:** format event dates invariantly ([#529](https://github.com/Vettvangur/Ekom/issues/529)) ([d0d1db5](https://github.com/Vettvangur/Ekom/commit/d0d1db5da8b8bd8366698acd8e6a9d741fff3f5f))

## [0.2.73](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.72...Ekom.Klaviyo-v0.2.73) (2026-05-05)


### Features

* **klaviyo:** add generic event service ([#525](https://github.com/Vettvangur/Ekom/issues/525)) ([15ec145](https://github.com/Vettvangur/Ekom/commit/15ec145cb23e46f22d5b29dc278896727173ea46))

## [0.2.72](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.71...Ekom.Klaviyo-v0.2.72) (2026-04-17)


### Bug Fixes

* handle non-json slugs from Ekom ([#462](https://github.com/Vettvangur/Ekom/issues/462)) ([6e79ccc](https://github.com/Vettvangur/Ekom/commit/6e79cccf251b809953db6383701f74fce61b0d9e))

## [0.2.71](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.70...Ekom.Klaviyo-v0.2.71) (2026-04-16)


### Bug Fixes

* flatten placed order item fields for Klaviyo ([#460](https://github.com/Vettvangur/Ekom/issues/460)) ([484692e](https://github.com/Vettvangur/Ekom/commit/484692e399eebd31e04dcc3cb0fd6d67f4243b8b))

## [0.2.70](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.69...Ekom.Klaviyo-v0.2.70) (2026-04-15)


### Features

* add core tracking with built-in CookieHub consent ([#458](https://github.com/Vettvangur/Ekom/issues/458)) ([c71ac4b](https://github.com/Vettvangur/Ekom/commit/c71ac4b9fac0933ee96c95e9c547d36ab0c171e3))

## [0.2.69](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.68...Ekom.Klaviyo-v0.2.69) (2026-04-15)


### Bug Fixes

* add ordernumber in payments settings ([#452](https://github.com/Vettvangur/Ekom/issues/452)) ([2c3b664](https://github.com/Vettvangur/Ekom/commit/2c3b664365d5aea8c834224be27d4387b9ed7e43))

## [0.2.68](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.67...Ekom.Klaviyo-v0.2.68) (2026-04-13)


### Bug Fixes

* add value attributes to Klaviyo placed order event ([#448](https://github.com/Vettvangur/Ekom/issues/448)) ([c115397](https://github.com/Vettvangur/Ekom/commit/c11539731a7260e91db70d50ac52aeaaa28ccabc))

## [0.2.67](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.66...Ekom.Klaviyo-v0.2.67) (2026-03-27)


### Bug Fixes

* resolve Klaviyo subscribe list ids ([#440](https://github.com/Vettvangur/Ekom/issues/440)) ([007bda2](https://github.com/Vettvangur/Ekom/commit/007bda28428feb116f854e11752433312d751fa9))

## [0.2.66](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.65...Ekom.Klaviyo-v0.2.66) (2026-03-23)


### Bug Fixes

* new started checkout events and cleared cart event ([#425](https://github.com/Vettvangur/Ekom/issues/425)) ([8efb3ee](https://github.com/Vettvangur/Ekom/commit/8efb3ee396b14084931d63230c63439aaed63085))

## [0.2.65](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.64...Ekom.Klaviyo-v0.2.65) (2026-03-19)


### Bug Fixes

* import saved enable backorder ([#417](https://github.com/Vettvangur/Ekom/issues/417)) ([6dfc43f](https://github.com/Vettvangur/Ekom/commit/6dfc43f1037686202a13d5f8d748f458d7357b2e))

## [0.2.64](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.63...Ekom.Klaviyo-v0.2.64) (2026-03-17)


### Bug Fixes

* algolia reindex and product index fields ([#411](https://github.com/Vettvangur/Ekom/issues/411)) ([f6c4c06](https://github.com/Vettvangur/Ekom/commit/f6c4c0695f8fa2f33a90c9fd7ea9e2e4822be3f8))

## [0.2.63](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.62...Ekom.Klaviyo-v0.2.63) (2026-03-17)


### Bug Fixes

* algolia, add primary image url ([#409](https://github.com/Vettvangur/Ekom/issues/409)) ([104720c](https://github.com/Vettvangur/Ekom/commit/104720cc5ebf6ced9e262c7d0024c9d785e0c97d))

## [0.2.62](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.61...Ekom.Klaviyo-v0.2.62) (2026-03-17)


### Bug Fixes

* algolia controller to rebuild index ([#407](https://github.com/Vettvangur/Ekom/issues/407)) ([3ae1be5](https://github.com/Vettvangur/Ekom/commit/3ae1be524818e61ded7a96e380a43fd9b7201248))

## [0.2.61](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.60...Ekom.Klaviyo-v0.2.61) (2026-03-16)


### Bug Fixes

* preserve Klaviyo order timing details and related category discounts ([#405](https://github.com/Vettvangur/Ekom/issues/405)) ([d3f6917](https://github.com/Vettvangur/Ekom/commit/d3f69173f46941fe199ea6372d7783ed8cd2b792))

## [0.2.60](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.59...Ekom.Klaviyo-v0.2.60) (2026-03-16)


### Bug Fixes

* klaviyo, update placed order date ([#403](https://github.com/Vettvangur/Ekom/issues/403)) ([c1631af](https://github.com/Vettvangur/Ekom/commit/c1631af52a931b5477465b80ea806b2efffd72b3))

## [0.2.59](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.58...Ekom.Klaviyo-v0.2.59) (2026-03-16)


### Bug Fixes

* klaviyo, add dates in events to be able to debug timestamps ([#401](https://github.com/Vettvangur/Ekom/issues/401)) ([1c939e2](https://github.com/Vettvangur/Ekom/commit/1c939e2a294b62d47bb19419c3861710d14648d8))

## [0.2.58](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.57...Ekom.Klaviyo-v0.2.58) (2026-03-16)


### Bug Fixes

* klaviyo, update placed order date ([#399](https://github.com/Vettvangur/Ekom/issues/399)) ([94f5d26](https://github.com/Vettvangur/Ekom/commit/94f5d26afad5a2d658424edd161618e4b62b3d50))

## [0.2.57](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.56...Ekom.Klaviyo-v0.2.57) (2026-03-13)


### Bug Fixes

* algolia product index update ([#393](https://github.com/Vettvangur/Ekom/issues/393)) ([d5b7676](https://github.com/Vettvangur/Ekom/commit/d5b76766e93373a682275cfada21b89b1ecb2e0b))

## [0.2.56](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.55...Ekom.Klaviyo-v0.2.56) (2026-03-04)


### Bug Fixes

* sql lite support ([6a6cbaa](https://github.com/Vettvangur/Ekom/commit/6a6cbaaf4e2af09a6d4322b7426002e740b82417))
* sql lite support ([3d228d5](https://github.com/Vettvangur/Ekom/commit/3d228d52fcec61ea0e29145f8f1f61d13c448b8a))

## [0.2.55](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.54...Ekom.Klaviyo-v0.2.55) (2026-02-26)


### Bug Fixes

* ekom, remove request limit. klaviyo, add to background thread ([3d17025](https://github.com/Vettvangur/Ekom/commit/3d17025e4c1408c77668d9b85f3d653b9314726e))

## [0.2.54](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.53...Ekom.Klaviyo-v0.2.54) (2026-02-26)


### Bug Fixes

* klaviyo remove subscription enabled in profile list ([95011da](https://github.com/Vettvangur/Ekom/commit/95011da8a172fabbe7d774bda91b9232f82b50f0))
* klaviyo remove subscription enabled in profile list ([3c420e5](https://github.com/Vettvangur/Ekom/commit/3c420e56de688e30cf2e11ef3b557154bf0a66a1))
* klaviyo started checkout refactoring ([9b93f27](https://github.com/Vettvangur/Ekom/commit/9b93f27aac5b6ebf48f32ec106ed1a9397ba6def))
* klaviyo started checkout refactoring ([4fa6a8e](https://github.com/Vettvangur/Ekom/commit/4fa6a8eef3a25b4dd6e4ec23b507e006ca0423c4))
* merge versions ([6f0580b](https://github.com/Vettvangur/Ekom/commit/6f0580b209a7f770df4aad345040a54ac5daba67))

## [0.2.54](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.53...Ekom.Klaviyo-v0.2.54) (2026-02-26)


### Bug Fixes

* klaviyo started checkout refactoring ([9b93f27](https://github.com/Vettvangur/Ekom/commit/9b93f27aac5b6ebf48f32ec106ed1a9397ba6def))
* klaviyo started checkout refactoring ([4fa6a8e](https://github.com/Vettvangur/Ekom/commit/4fa6a8eef3a25b4dd6e4ec23b507e006ca0423c4))

## [0.2.53](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.52...Ekom.Klaviyo-v0.2.53) (2026-02-25)


### Bug Fixes

* klaviyo. refactor subscribe and checkout started ([b452ea4](https://github.com/Vettvangur/Ekom/commit/b452ea4fb0cc74056baa95c167e5b8403f985fcd))
* klaviyo. refactor subscribe and checkout started ([656d8c7](https://github.com/Vettvangur/Ekom/commit/656d8c7132de856a2f875a86021eb1fbf8065ac4))

## [0.2.52](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.51...Ekom.Klaviyo-v0.2.52) (2026-02-20)


### Bug Fixes

* klaviyo updates and ekom original price refactor ([419fef4](https://github.com/Vettvangur/Ekom/commit/419fef40a52c4155bab0cb108923844237bd8bb7))
* klaviyo updates and ekom original price refactor ([8cdab69](https://github.com/Vettvangur/Ekom/commit/8cdab69c6e14afc3679a3815160013002670abc3))

## [0.2.51](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.50...Ekom.Klaviyo-v0.2.51) (2026-02-19)


### Bug Fixes

* merge subscriptions to profiles, simplify requests. ([2077e50](https://github.com/Vettvangur/Ekom/commit/2077e50d859077462a70a354a24b101c61d1ee24))
* merge subscriptions to profiles, simplify requests. ([48ac7a6](https://github.com/Vettvangur/Ekom/commit/48ac7a68faa880a80f4cf2eed7f90f36a953fc6a))

## [0.2.50](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.49...Ekom.Klaviyo-v0.2.50) (2026-02-19)


### Bug Fixes

* remove if statement around restore in import. update klaviyo eko… ([d1db770](https://github.com/Vettvangur/Ekom/commit/d1db7703e481e51cc8a33adc16d3794d40159aa3))
* remove if statement around restore in import. update klaviyo ekom version ([16dbe78](https://github.com/Vettvangur/Ekom/commit/16dbe784d1144694d0d2afeaa2608bf209d9715a))

## [0.2.49](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.48...Ekom.Klaviyo-v0.2.49) (2026-02-19)


### Bug Fixes

* restore products from recyclebin in import. ([4d13f6e](https://github.com/Vettvangur/Ekom/commit/4d13f6ecca486b5a0eaa30903718bfb47ab9ee55))
* restore products from recyclebin in import. ([4b3be3b](https://github.com/Vettvangur/Ekom/commit/4b3be3bc15fd382d6c67b77c6c91a4d2005cbf24))

## [0.2.48](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.47...Ekom.Klaviyo-v0.2.48) (2026-02-17)


### Bug Fixes

* klaviyo profile service ([731449e](https://github.com/Vettvangur/Ekom/commit/731449e40ba0a870c6289559a9daf84ead558706))
* klaviyo profile service ([e5deb75](https://github.com/Vettvangur/Ekom/commit/e5deb75f6310072175063d625a35ee952f9d050c))

## [0.2.47](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.46...Ekom.Klaviyo-v0.2.47) (2026-02-13)


### Bug Fixes

* filter async event, started checkout event change ([6ad3d4d](https://github.com/Vettvangur/Ekom/commit/6ad3d4dc1e1a9c5c50d8fb7f420702a175695c92))
* filter async event, started checkout event change ([3c8ede2](https://github.com/Vettvangur/Ekom/commit/3c8ede2438effdc7ae738f05a197baccf16e3753))

## [0.2.46](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.45...Ekom.Klaviyo-v0.2.46) (2026-02-12)


### Bug Fixes

* add username to add to cart event ([501ac2f](https://github.com/Vettvangur/Ekom/commit/501ac2ff772a3a7591dfb396e623ae4522344f33))
* add username to add to cart event ([879e1af](https://github.com/Vettvangur/Ekom/commit/879e1af79ca2e332f7b48c472fc93a7e91cbdfd6))

## [0.2.45](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.44...Ekom.Klaviyo-v0.2.45) (2026-02-12)


### Bug Fixes

* default options to false, finish events for add to cart ([6bbbcbf](https://github.com/Vettvangur/Ekom/commit/6bbbcbf01e2918931862d7b0b14e9d96c9dfd350))
* default options to false, finish events for add to cart ([399d642](https://github.com/Vettvangur/Ekom/commit/399d6428c869129b0b899150f8750d50e7002a05))

## [0.2.44](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.43...Ekom.Klaviyo-v0.2.44) (2026-02-12)


### Bug Fixes

* orderline in addedorderline event, checkout started klaviyo event ([96ed4e2](https://github.com/Vettvangur/Ekom/commit/96ed4e244e53c983c6ec72038aab389f6e066b91))
* orderline in addedorderline event, checkout started klaviyo event ([dc39ba6](https://github.com/Vettvangur/Ekom/commit/dc39ba6e6522de78258e6fde12cb314615e01624))

## [0.2.43](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.42...Ekom.Klaviyo-v0.2.43) (2026-02-12)


### Bug Fixes

* Ekom - Order customer email change. Rate Limit. Klaviyo - Tracki… ([f6d8266](https://github.com/Vettvangur/Ekom/commit/f6d82663cc1108da7eb87117b9adb7d639156fd8))
* Ekom - Order customer email change. Rate Limit. Klaviyo - Tracking service ([9fd10bf](https://github.com/Vettvangur/Ekom/commit/9fd10bf99ed68c89b33b6da318cf55c5c23a5e12))

## [0.2.42](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.41...Ekom.Klaviyo-v0.2.42) (2026-02-05)


### Bug Fixes

* ekom: adding cancellation tokens, klaviyo: update ekom version ([9b173b5](https://github.com/Vettvangur/Ekom/commit/9b173b5421d5ed2835901aa39df964ea41531f5a))
* ekom: adding cancellation tokens, klaviyo: update ekom version ([f0b732c](https://github.com/Vettvangur/Ekom/commit/f0b732c6bfacb68b4ab00c2004a19b4b8ed9366b))

## [0.2.41](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.40...Ekom.Klaviyo-v0.2.41) (2026-02-05)


### Bug Fixes

* add ct to catalog api ([07f1147](https://github.com/Vettvangur/Ekom/commit/07f11473cc73ba51b8b054066c6859236af20f44))
* add ct to catalog api ([62f2a32](https://github.com/Vettvangur/Ekom/commit/62f2a321278c4c74d370eedec950344653a94c80))
* klaviyo, update ekom version and add async ([b4f8548](https://github.com/Vettvangur/Ekom/commit/b4f8548b96e69cfb7f1d10e941af13a1030a339a))
* klaviyo, update ekom version and add async ([d5712b0](https://github.com/Vettvangur/Ekom/commit/d5712b07b0f865d40a3cd984e2fc9ce85d34f02c))

## [0.2.40](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.39...Ekom.Klaviyo-v0.2.40) (2026-02-05)


### Bug Fixes

* fix nuget package referenced, klaviyo subscription service ([324874a](https://github.com/Vettvangur/Ekom/commit/324874a36895a2626cbc947047548f200c30396e))

## [0.2.39](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.38...Ekom.Klaviyo-v0.2.39) (2026-02-04)


### Features

* dynamic prices on shipping provider, klaviyo update ekom ([9f3e2de](https://github.com/Vettvangur/Ekom/commit/9f3e2defce0a96a52cacd12cd28f58632d4ae8d2))
* dynamic prices on shipping provider, klaviyo update ekom ([da9c2b1](https://github.com/Vettvangur/Ekom/commit/da9c2b117eaebb9fd61579b4dee169008de26bb5))

## [0.2.38](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.37...Ekom.Klaviyo-v0.2.38) (2026-02-04)


### Bug Fixes

* ekom performance in product response, klaviyo update ekom version ([fbbfe80](https://github.com/Vettvangur/Ekom/commit/fbbfe80231c6aae2718da4154fa5fbcfaf1d292d))
* ekom performance in product response, klaviyo update ekom version ([9e98c0e](https://github.com/Vettvangur/Ekom/commit/9e98c0e427a24b3853e84a54e3890a315bd5e0aa))

## [0.2.37](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.36...Ekom.Klaviyo-v0.2.37) (2026-02-04)


### Bug Fixes

* klaviyo, update ekom version 0.2.37 ([495b2e6](https://github.com/Vettvangur/Ekom/commit/495b2e6798dc3401718936c37aa32d856a88051f))

## [0.2.36](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.35...Ekom.Klaviyo-v0.2.36) (2026-02-04)


### Bug Fixes

* update registrations for new per store cache ([39e3611](https://github.com/Vettvangur/Ekom/commit/39e36115825006f3cc02c8291276b673987ca8f1))
* update registrations for new per store cache ([7f6d302](https://github.com/Vettvangur/Ekom/commit/7f6d30259c378bfe7c3fd11eb55fd61e13f9fede))

## [0.2.35](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.34...Ekom.Klaviyo-v0.2.35) (2026-02-04)


### Bug Fixes

* klaviyo update ekom ([406849e](https://github.com/Vettvangur/Ekom/commit/406849ef8745fabfb461f764cad637ba63455a38))
* klaviyo update ekom ([bd7ae93](https://github.com/Vettvangur/Ekom/commit/bd7ae93494f7ba3fb1707d8a9b571ba40b888b0a))

## [0.2.34](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.33...Ekom.Klaviyo-v0.2.34) (2026-02-04)


### Features

* new cache indexer for more performant lookups ([e4e4bdc](https://github.com/Vettvangur/Ekom/commit/e4e4bdce5aeb398141b1c13e974dabc8f5458f24))
* new cache indexer for more performant lookups ([5e2c976](https://github.com/Vettvangur/Ekom/commit/5e2c976a419a761bb83cd886b2b414e4c076b7ee))

## [0.2.33](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.32...Ekom.Klaviyo-v0.2.33) (2026-02-03)


### Bug Fixes

* change init to set, klaviyo: update ekom ([3184d80](https://github.com/Vettvangur/Ekom/commit/3184d808e5efbde0b43547177a43196d3ec4b047))
* change init to set, klaviyo: update ekom ([36e17cf](https://github.com/Vettvangur/Ekom/commit/36e17cf84fd455ee4b7c30f2013b064a0f6a6a84))

## [0.2.32](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.31...Ekom.Klaviyo-v0.2.32) (2026-02-03)


### Bug Fixes

* ekom, append metafield. klaviyo: update ekom version ([bd4982d](https://github.com/Vettvangur/Ekom/commit/bd4982d340d362db191c0eb6c558dc139161fd5b))
* ekom, append metafield. klaviyo: update ekom version ([d2e6511](https://github.com/Vettvangur/Ekom/commit/d2e651146955a27cd250ef68f4a0b40bc1ae5aa9))

## [0.2.31](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.30...Ekom.Klaviyo-v0.2.31) (2026-01-30)


### Bug Fixes

* url lookup for sub level urls ([ad0f0ba](https://github.com/Vettvangur/Ekom/commit/ad0f0ba46e57bf522b508726ae65f8f8939dba2e))
* url lookup for sub level urls ([96f694b](https://github.com/Vettvangur/Ekom/commit/96f694be4cd0a6708bd160c891dff4696284e061))

## [0.2.30](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.29...Ekom.Klaviyo-v0.2.30) (2026-01-29)


### Bug Fixes

* klaviyo time format, remove retry in cache ([85c145c](https://github.com/Vettvangur/Ekom/commit/85c145c05502fd2817ad52a8be4a5ebb4f74fa02))
* klaviyo time format, remove retry in cache ([73e6bdf](https://github.com/Vettvangur/Ekom/commit/73e6bdfbc1ace399df3615e89ffd2b10fdc9563c))

## [0.2.29](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.28...Ekom.Klaviyo-v0.2.29) (2026-01-29)


### Bug Fixes

* update ekom version in klaviyo ([8789920](https://github.com/Vettvangur/Ekom/commit/8789920805fb351858bb2ffa813e82f1181e1167))
* update ekom version in klaviyo ([91d1a46](https://github.com/Vettvangur/Ekom/commit/91d1a46c7decc1f077047014931e2b8cb38c768c))

## [0.2.28](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.27...Ekom.Klaviyo-v0.2.28) (2026-01-29)


### Bug Fixes

* klaviyo, add address2 ([79e42f9](https://github.com/Vettvangur/Ekom/commit/79e42f9bfd2b4edbfc47d4f2a195ef42f3e41c76))
* update ekom version on klaviyo ([f638b69](https://github.com/Vettvangur/Ekom/commit/f638b69d60c4c408c619998c9c4bb3af2ca1bcf0))

## [0.2.27](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.26...Ekom.Klaviyo-v0.2.27) (2026-01-29)


### Bug Fixes

* add orderline discount ([4a1bd5c](https://github.com/Vettvangur/Ekom/commit/4a1bd5cc0aadff33d4d62899edfa3d5cf19dfc58))
* klaviyo: add prices without vat in orderlines ([702741c](https://github.com/Vettvangur/Ekom/commit/702741c07e3b5387633a0c07f8e1794b451a6b51))

## [0.2.26](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.25...Ekom.Klaviyo-v0.2.26) (2026-01-28)


### Bug Fixes

* reactor namespaces, fix klaviyo comma ([722ee9a](https://github.com/Vettvangur/Ekom/commit/722ee9a380b1c34c8e24c76702278c0bb8c71e8b))
* reactor namespaces, fix klaviyo comma ([b0c6038](https://github.com/Vettvangur/Ekom/commit/b0c6038749ea02c54671277a69e4637b72b8c02f))
* updated readme ([ff0c033](https://github.com/Vettvangur/Ekom/commit/ff0c0334a761b47ddb822ed6cbf328a90825132c))
* updated readme ([641c59d](https://github.com/Vettvangur/Ekom/commit/641c59d8553ec25db3ee3d93ac1261ce736f81a5))

## [0.2.25](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.24...Ekom.Klaviyo-v0.2.25) (2026-01-28)


### Bug Fixes

* shipping method not read in json. added variant to klaviyo ([be68dc2](https://github.com/Vettvangur/Ekom/commit/be68dc2edf2c1f12dca1f63325fa50008a047604))
* shipping method not read in json. added variant to klaviyo ([5572080](https://github.com/Vettvangur/Ekom/commit/5572080b97492ab146ece52f69bb1f397b8e975e))

## [0.2.24](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.23...Ekom.Klaviyo-v0.2.24) (2026-01-28)


### Bug Fixes

* remove klaviyo from ekom build, add shipping method to klaviyo o… ([63175b4](https://github.com/Vettvangur/Ekom/commit/63175b461807315a3bb7951ad9a998f1c6f5cb25))
* remove klaviyo from ekom build, add shipping method to klaviyo order ([240b110](https://github.com/Vettvangur/Ekom/commit/240b110d709f5fe3293402d07e418d249fd24e57))

## [0.2.23](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.22...Ekom.Klaviyo-v0.2.23) (2026-01-28)


### Bug Fixes

* shipping provider method added, klaviyo shipping and payment prov… ([da87286](https://github.com/Vettvangur/Ekom/commit/da87286c9b43d44c2829073275ef990453a8429c))
* shipping provider method added, klavti shipping and payment provider refactor ([fe43c3d](https://github.com/Vettvangur/Ekom/commit/fe43c3d40d9e00ab228bc91be32eee849dc72437))

## [0.2.22](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.21...Ekom.Klaviyo-v0.2.22) (2026-01-28)


### Bug Fixes

* klaviyo, add formatted values and testing ([b317f7b](https://github.com/Vettvangur/Ekom/commit/b317f7b25e355162ba088ae32576655065b340a2))
* klaviyo, add formatted values and testing ([6f92783](https://github.com/Vettvangur/Ekom/commit/6f9278347e4e0fa158f28bba6a6e254f3e32f4cb))

## [0.2.21](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.20...Ekom.Klaviyo-v0.2.21) (2026-01-28)


### Bug Fixes

* klaviyo, update objects ([05107cd](https://github.com/Vettvangur/Ekom/commit/05107cd976d8d44ee9e6521c4fc564de093827ae))
* klaviyo, update objects ([7a8381f](https://github.com/Vettvangur/Ekom/commit/7a8381f3fd3ce23734609dc72f2d909a1d16d2f6))

## [0.2.20](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.19...Ekom.Klaviyo-v0.2.20) (2026-01-28)


### Bug Fixes

* update revision in sample, init to set and log out errors ([2076596](https://github.com/Vettvangur/Ekom/commit/20765960d41a7d0fefdfd210a945c2ec5aa4f6d7))
* update revision in sample, init to set and log out errors ([f5baad9](https://github.com/Vettvangur/Ekom/commit/f5baad956cb80dd6fe46ec1896aa1b8043899c22))

## [0.2.19](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.18...Ekom.Klaviyo-v0.2.19) (2026-01-28)


### Bug Fixes

* update klaviyo ekom version ([0bdcbcb](https://github.com/Vettvangur/Ekom/commit/0bdcbcb200d78dab39f60f9fc99784768c03544d))
* update klaviyo ekom version ([1c1e396](https://github.com/Vettvangur/Ekom/commit/1c1e396d807b52f59e60944a613d0cb07357ba63))

## [0.2.18](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.17...Ekom.Klaviyo-v0.2.18) (2026-01-28)


### Bug Fixes

* update klaviyo ekom package ([38ec96e](https://github.com/Vettvangur/Ekom/commit/38ec96ed82e77e5382792aa8aaa8d2ebe58943b8))
* update klaviyo ekom package ([64bf15f](https://github.com/Vettvangur/Ekom/commit/64bf15fd0b5e5a7e398d25d6a474031328bb77ca))

## [0.2.17](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.16...Ekom.Klaviyo-v0.2.17) (2026-01-27)


### Bug Fixes

* update ekom version in klaviyo ([9767768](https://github.com/Vettvangur/Ekom/commit/9767768336d5d59fe6607f148db7cbf886309971))
* update ekom version in klaviyo ([7824869](https://github.com/Vettvangur/Ekom/commit/78248691ca95364bf8495a0797af7912ba3f47ef))

## [0.2.16](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.15...Ekom.Klaviyo-v0.2.16) (2026-01-26)


### Bug Fixes

* make mappers public ([58d5cb1](https://github.com/Vettvangur/Ekom/commit/58d5cb10698a823e9d14470fcd0f37769b1d6fdd))
* update docs ([db85b1e](https://github.com/Vettvangur/Ekom/commit/db85b1e0960151ccf561e2b13ecb378d1536cbdc))
* update docs ([41fbe8f](https://github.com/Vettvangur/Ekom/commit/41fbe8fe8dc3ca95264b0e7d4dce176b3522a68c))

## [0.2.15](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.14...Ekom.Klaviyo-v0.2.15) (2026-01-26)


### Bug Fixes

* update placed order date ([47d8953](https://github.com/Vettvangur/Ekom/commit/47d8953f9026e3f1b468493afcdfd836d044d997))
* update placed order date ([476c0c4](https://github.com/Vettvangur/Ekom/commit/476c0c48b62b5efc717f1c0b00630ae089aa8440))

## [0.2.14](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.13...Ekom.Klaviyo-v0.2.14) (2026-01-26)


### Bug Fixes

* klaviyo ship to address and make properties with setters. ekom: … ([8de4e9c](https://github.com/Vettvangur/Ekom/commit/8de4e9c0f128b2621a6c71d3726727e153dfac53))
* klaviyo ship to address and make properties with setters. ekom: refactor price objects ([5cd6e1c](https://github.com/Vettvangur/Ekom/commit/5cd6e1ce2327d663f3495716bd826058659d23ee))

## [0.2.13](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.12...Ekom.Klaviyo-v0.2.13) (2026-01-26)


### Bug Fixes

* klaviyo - refactor profile object and add custom properties ([ec1290f](https://github.com/Vettvangur/Ekom/commit/ec1290fb1a05b44d83c24f14463ca403a3c5281c))

## [0.2.12](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.11...Ekom.Klaviyo-v0.2.12) (2026-01-25)


### Bug Fixes

* Ekom - Customer last name update, klaviyo placed order functionality and updated readme ([623aa1a](https://github.com/Vettvangur/Ekom/commit/623aa1a521da5c61ab434fabd715ef15ac5aef9c))
* klaviyo placed order events, enricher and service. Updated readme. ([cae3108](https://github.com/Vettvangur/Ekom/commit/cae31084733e3994a1e5b19b32c1ae12c9505671))

## [0.2.11](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.10...Ekom.Klaviyo-v0.2.11) (2026-01-22)


### Bug Fixes

* Update ekom version on klaviyo and add ct ([1769cf3](https://github.com/Vettvangur/Ekom/commit/1769cf36226b6bcdf0de9b9ebb89b139bd12d881))
* Update ekom version on klaviyo and add ct ([260d3f1](https://github.com/Vettvangur/Ekom/commit/260d3f1ac283125229e753bd035a4637734ffe0f))

## [0.2.10](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.9...Ekom.Klaviyo-v0.2.10) (2026-01-22)


### Bug Fixes

* Added klaviyo placed order tracking, Ekom events refactor to add inn ct ([bd6ed4d](https://github.com/Vettvangur/Ekom/commit/bd6ed4d850054ff0b715724964a6e762120d2c40))
* Added klaviyo placed order tracking, Ekom events refactor to add… ([4df125f](https://github.com/Vettvangur/Ekom/commit/4df125f403fb083900da704acdba88b7b8409551))

## [0.2.9](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.8...Ekom.Klaviyo-v0.2.9) (2026-01-22)


### Bug Fixes

* remove old namespace using and remove IsCatalogEnabled ([3b919bb](https://github.com/Vettvangur/Ekom/commit/3b919bbc4160fed77ee3c18a00d65fc90ecea245))
* remove old namespace using and remove IsCatalogEnabled ([3fdeb25](https://github.com/Vettvangur/Ekom/commit/3fdeb25d16f096698f1358856258ecbe5adc1f42))

## [0.2.8](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.7...Ekom.Klaviyo-v0.2.8) (2026-01-22)


### Bug Fixes

* Add conditionals on catalog sync modes ([4977cb4](https://github.com/Vettvangur/Ekom/commit/4977cb46128a0024d2fa8364d74e6c9faf7f175a))
* Add conditionals on catalog sync modes ([1c43650](https://github.com/Vettvangur/Ekom/commit/1c436506fdf1043072d4b2ec3b13907867021b88))

## [0.2.7](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.6...Ekom.Klaviyo-v0.2.7) (2026-01-22)


### Bug Fixes

* Klaviyo. Refactor options and settings to scale with more options ([7eed63f](https://github.com/Vettvangur/Ekom/commit/7eed63f3413f571c0ca57e0824a9a84d3c89c33c))

## [0.2.6](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.5...Ekom.Klaviyo-v0.2.6) (2026-01-21)


### Bug Fixes

* New ImageCrop settings on Klaviyo product feed ([70e10a2](https://github.com/Vettvangur/Ekom/commit/70e10a2184c969a672a0ad715804a0d967c8c357))
* New ImageCrop settings on Klaviyo product feed ([95a13e4](https://github.com/Vettvangur/Ekom/commit/95a13e4c4bb0cc4379abf0d4d4435a8c569105ab))

## [0.2.5](https://github.com/Vettvangur/Ekom/compare/Ekom.Klaviyo-v0.2.4...Ekom.Klaviyo-v0.2.5) (2026-01-20)


### Bug Fixes

* bump versions ([20d66ad](https://github.com/Vettvangur/Ekom/commit/20d66ada58cbd69bb9f4973fb7f7185b5a282cf5))
* klaviyo changelog path fixed ([f9bc239](https://github.com/Vettvangur/Ekom/commit/f9bc239db208b501fa609ea41484800716076746))
* **klaviyo:** cleanup release config ([4c3fc6e](https://github.com/Vettvangur/Ekom/commit/4c3fc6ec5ec92486f6389f3e190f16b68b1f3e7e))
* **klaviyo:** cleanup release config ([bb70aeb](https://github.com/Vettvangur/Ekom/commit/bb70aeb80852ad19b5b6eede09016630028d16aa))
* more refactoring ([74936f4](https://github.com/Vettvangur/Ekom/commit/74936f42a15c5acca7db481f419be27862a3b9c0))
* update changelog path ([ab16511](https://github.com/Vettvangur/Ekom/commit/ab16511eb217a414a6850f3b971873ceaebcc6c4))
* update changelog path ([88b2b13](https://github.com/Vettvangur/Ekom/commit/88b2b13cc73315b2ead67995133eefff93969141))
