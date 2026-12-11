# Changelog

## Unreleased

### Bug Fixes

* **mailchimp:** resolve root-relative product and image URLs against `SiteBaseUrl` instead of treating them as file URLs; preserve root and CDN URL semantics

### Features

* **mailchimp:** add independent configurable subscribe/unsubscribe admission limits (60 requests per minute by default) per configured store and application instance; reject excess or queue-full subscription requests explicitly without per-request log noise. Unknown store aliases share a bounded fallback partition.

* **mailchimp:** add queued raw and template Mailchimp Transactional messages with attachments and inline images
* **mailchimp:** expose cached global audience tags through `IMailchimpService`
* **mailchimp:** automatically use consent-aware, first-touch `mc_cid` and `mc_tc` order attribution

## [1.6.2](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.6.1...Ekom.Mailchimp-v1.6.2) (2026-12-11)


### Miscellaneous Chores

* **Ekom.Mailchimp:** Synchronize Ekom.Mailchimp versions

## [1.6.1](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.6.0...Ekom.Mailchimp-v1.6.1) (2026-11-18)


### Bug Fixes

* **packaging:** prepare the Ekom packages for the Umbraco Marketplace ([#1240](https://github.com/Vettvangur/Ekom/issues/1240)) ([d531094](https://github.com/Vettvangur/Ekom/commit/d53109423f7d86b25345dea950fff144e7fa1be7))

## [1.6.0](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.5.3...Ekom.Mailchimp-v1.6.0) (2026-11-12)


### Features

* **u19:** add Umbraco 19 support ([#1170](https://github.com/Vettvangur/Ekom/issues/1170)) ([e724838](https://github.com/Vettvangur/Ekom/commit/e7248384f9161973955e5766bf7be8bea9e9711d))

## [1.5.3](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.5.2...Ekom.Mailchimp-v1.5.3) (2026-11-03)


### Bug Fixes

* **mailchimp:** rate limit subscribe and unsubscribe requests ([#1073](https://github.com/Vettvangur/Ekom/issues/1073)) ([3bee6be](https://github.com/Vettvangur/Ekom/commit/3bee6be1a0bdd6bb2246ece00d51276edcf1a62a))

## [1.5.2](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.5.1...Ekom.Mailchimp-v1.5.2) (2026-10-28)


### Bug Fixes

* **mailchimp:** resolve product and image URLs against site base URL ([#1051](https://github.com/Vettvangur/Ekom/issues/1051)) ([a5d15c6](https://github.com/Vettvangur/Ekom/commit/a5d15c65d9c77ffad8969188e1596a1f28ce7249))

## [1.5.1](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.5.0...Ekom.Mailchimp-v1.5.1) (2026-09-23)


### Bug Fixes

* **mailchimp:** log API error details ([#917](https://github.com/Vettvangur/Ekom/issues/917)) ([760803e](https://github.com/Vettvangur/Ekom/commit/760803e9b8202cf39adf1e78262f9296fa729745))

## [1.5.0](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.4.0...Ekom.Mailchimp-v1.5.0) (2026-09-21)


### Features

* **mailchimp:** add transactional email queue ([#903](https://github.com/Vettvangur/Ekom/issues/903)) ([8b686be](https://github.com/Vettvangur/Ekom/commit/8b686bed199cbeea49438bb0f04afe111811c51c))

## [1.4.0](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.3.0...Ekom.Mailchimp-v1.4.0) (2026-09-15)


### Features

* **tracking:** capture Mailchimp attribution ([#885](https://github.com/Vettvangur/Ekom/issues/885)) ([ee6a9a4](https://github.com/Vettvangur/Ekom/commit/ee6a9a49c91ae7e4b232f0cc82ddfe81340bb925))

## [1.3.0](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.2.2...Ekom.Mailchimp-v1.3.0) (2026-09-15)


### Features

* **mailchimp:** expose cached audience tags ([#883](https://github.com/Vettvangur/Ekom/issues/883)) ([4a39019](https://github.com/Vettvangur/Ekom/commit/4a39019c96d3f2b6acb44fe824992f69fabd1b8a))

## [1.2.2](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.2.1...Ekom.Mailchimp-v1.2.2) (2026-09-14)


### Bug Fixes

* **mailchimp:** allow store-specific configuration ([#878](https://github.com/Vettvangur/Ekom/issues/878)) ([91f98b0](https://github.com/Vettvangur/Ekom/commit/91f98b00eb5e9188182a8c9b5dff5983e77b7e81))

## [1.2.1](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.2.0...Ekom.Mailchimp-v1.2.1) (2026-09-14)


### Miscellaneous Chores

* **Ekom.Mailchimp:** Synchronize Ekom.Mailchimp versions

## [1.2.0](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.1.0...Ekom.Mailchimp-v1.2.0) (2026-09-14)


### Bug Fixes

* **mailchimp:** correct U18 package version parsing ([#871](https://github.com/Vettvangur/Ekom/issues/871)) ([1dff81c](https://github.com/Vettvangur/Ekom/commit/1dff81c50325b10630965f2b08fc29c4d9b8b437))

## [1.1.0](https://github.com/Vettvangur/Ekom/compare/Ekom.Mailchimp-v1.0.0...Ekom.Mailchimp-v1.1.0) (2026-09-14)


### Miscellaneous Chores

* **Ekom.Mailchimp:** Synchronize Ekom.Mailchimp versions

## 1.0.0 (2026-09-14)


### Features

* **mailchimp:** add audience and purchase integration ([#865](https://github.com/Vettvangur/Ekom/issues/865)) ([aaa4b56](https://github.com/Vettvangur/Ekom/commit/aaa4b56d46fe47824b55ab00b0c323e0cf06ab85))


### Bug Fixes

* **mailchimp:** add U17 support and publish workflows ([#866](https://github.com/Vettvangur/Ekom/issues/866)) ([708fb23](https://github.com/Vettvangur/Ekom/commit/708fb230533a89199b26f1ca72379bd68350f41f))
* **release:** register linked Mailchimp packages ([#867](https://github.com/Vettvangur/Ekom/issues/867)) ([18e430f](https://github.com/Vettvangur/Ekom/commit/18e430fba5fba924afa2c3d663d6e4bce1d10970))
