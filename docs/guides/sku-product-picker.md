# SKU product picker

The Ekom SKU product picker stores an array of SKU strings. Both selecting product documents and loading saved SKUs resolve within the edited document's store.

The store is identified by the closest configured Ekom store root in the document's path. For catalog documents, Ekom's inherited category store availability is used when no storefront root matches. The context must identify exactly one store; the picker does not default to the backoffice host's store. Save new documents before selecting products.

Products are filtered using their category store availability before checking SKU uniqueness. A SKU can therefore exist in separate IS and FI catalogs. Multiple products with the same SKU enabled in the same store remain ambiguous and produce an error. Resolution errors preserve the saved SKU array; unresolved saved selections cannot be edited as a partial list.

## Backoffice API

Both authenticated POST endpoints now require `documentKey`, the GUID of the edited document:

- `/ekom/backoffice/SkuProductPicker/keys`: `{ "documentKey": "...", "keys": ["..."] }`
- `/ekom/backoffice/SkuProductPicker/skus`: `{ "documentKey": "...", "skus": ["12619105"] }`

Successful responses remain arrays of `{ "key": "...", "sku": "..." }`. Missing store context, products outside the selected store, and ambiguous SKUs return HTTP 400 with a `message`. Update the backend and web assets together.
