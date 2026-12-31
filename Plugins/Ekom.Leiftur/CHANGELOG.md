# Changelog

## Unreleased

- Report completed checkouts to a Leiftur shop connection: the order for every buyer with a phone number, and SMS consent, name and email for buyers who ticked the consent box.
- Add ILeifturShopService for subscribing, unsubscribing and reporting an order from site code.
- Send from a background queue with retries, so Leiftur being slow or unreachable never holds up or fails a checkout.
- Support Umbraco 17, 18 and 19, with a connection per store.
