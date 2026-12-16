var _ = (t) => {
  throw TypeError(t);
};
var w = (t, e, a) => e.has(t) || _("Cannot " + a);
var c = (t, e, a) => (w(t, e, "read from private field"), a ? a.call(t) : e.get(t)), u = (t, e, a) => e.has(t) ? _("Cannot add the same private member more than once") : e instanceof WeakSet ? e.add(t) : e.set(t, a), l = (t, e, a, s) => (w(t, e, "write to private field"), s ? s.call(t, a) : e.set(t, a), a), y = (t, e, a) => (w(t, e, "access private method"), a);
var b = (t, e, a, s) => ({
  set _(i) {
    l(t, e, i, a);
  },
  get _() {
    return c(t, e, s);
  }
});
import { UMB_DOCUMENT_TYPE_ENTITY_TYPE as N } from "@umbraco-cms/backoffice/document-type";
import { UMB_NOTIFICATION_CONTEXT as P } from "@umbraco-cms/backoffice/notification";
import { UmbGlobalSearchBase as D } from "@umbraco-cms/backoffice/search";
import { UMB_VARIANT_CONTEXT as O } from "@umbraco-cms/backoffice/variant";
import { l as U } from "./catalog-details.js";
var f, h, m, p, v, k;
class S extends D {
  constructor() {
    super(...arguments);
    u(this, p);
    u(this, f);
    u(this, h, 0);
    u(this, m, !1);
  }
  async search(a) {
    const s = ++b(this, h)._;
    try {
      const i = await y(this, p, k).call(this, a);
      return s === c(this, h) && l(this, m, !1), i;
    } catch (i) {
      if (s === c(this, h) && !c(this, m) && !(i instanceof DOMException && i.name === "AbortError")) {
        l(this, m, !0);
        const o = await this.getContext(P);
        o == null || o.peek("danger", {
          data: { headline: "Catalog search unavailable", message: "Please try searching again in a moment." }
        });
      }
      return { data: { items: [], total: 0 } };
    }
  }
}
f = new WeakMap(), h = new WeakMap(), m = new WeakMap(), p = new WeakSet(), v = async function() {
  const a = await fetch("/ekom/backoffice/CatalogPicker/types");
  if (!a.ok) throw new Error("Unable to load Ekom catalog types");
  return a.json();
}, k = async function(a) {
  var E;
  await this._init;
  const s = { data: { items: [], total: 0 } };
  if (!this._searchProvider) throw new Error("Document search provider unavailable");
  const i = await (c(this, f) ?? l(this, f, y(this, p, v).call(this))).catch((r) => {
    throw l(this, f, void 0), r;
  }), o = ((E = this.manifest) == null ? void 0 : E.alias) === "Ekom.GlobalSearch.Products" ? i.products : i.categories;
  if (!(o != null && o.length)) return s;
  const d = await this.getContext(O), n = await this._searchProvider.search({
    ...a,
    culture: await (d == null ? void 0 : d.getDisplayCulture()),
    allowedContentTypes: o.map((r) => ({ unique: r, entityType: N }))
  });
  if (n.error || !n.data) throw n.error ?? new Error("Document search failed");
  if (!n.data.items.length) return n;
  const T = n.data.items, g = await U(this, T.map((r) => r.unique)).catch(() => {
  });
  return { data: { items: T.map((r) => {
    const C = g == null ? void 0 : g.get(r.unique);
    return C ? {
      entityType: "ekom-catalog-result",
      unique: r.unique,
      name: r.name,
      href: r.href,
      document: r,
      detail: C
    } : r;
  }), total: n.data.total } };
};
export {
  S as CatalogGlobalSearch,
  S as api
};
