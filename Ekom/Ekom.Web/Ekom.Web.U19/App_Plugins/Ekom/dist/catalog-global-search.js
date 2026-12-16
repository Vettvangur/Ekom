var y = (t) => {
  throw TypeError(t);
};
var u = (t, e, a) => e.has(t) || y("Cannot " + a);
var _ = (t, e, a) => (u(t, e, "read from private field"), a ? a.call(t) : e.get(t)), p = (t, e, a) => e.has(t) ? y("Cannot add the same private member more than once") : e instanceof WeakSet ? e.add(t) : e.set(t, a), f = (t, e, a, r) => (u(t, e, "write to private field"), r ? r.call(t, a) : e.set(t, a), a), C = (t, e, a) => (u(t, e, "access private method"), a);
import { UMB_DOCUMENT_TYPE_ENTITY_TYPE as b } from "@umbraco-cms/backoffice/document-type";
import { UmbGlobalSearchBase as k } from "@umbraco-cms/backoffice/search";
import { UMB_VARIANT_CONTEXT as P } from "@umbraco-cms/backoffice/variant";
import { l as v } from "./catalog-details.js";
var s, c, E;
class M extends k {
  constructor() {
    super(...arguments);
    p(this, c);
    p(this, s);
  }
  async search(a) {
    var T, g;
    await this._init;
    const r = { data: { items: [], total: 0 } };
    if (!this._searchProvider) return r;
    const o = await (_(this, s) ?? f(this, s, C(this, c, E).call(this))).catch(() => {
      f(this, s, void 0);
    }), n = ((T = this.manifest) == null ? void 0 : T.alias) === "Ekom.GlobalSearch.Products" ? o == null ? void 0 : o.products : o == null ? void 0 : o.categories;
    if (!(n != null && n.length)) return r;
    const h = await this.getContext(P), l = await this._searchProvider.search({
      ...a,
      culture: await (h == null ? void 0 : h.getDisplayCulture()),
      allowedContentTypes: n.map((i) => ({ unique: i, entityType: b }))
    });
    if (!((g = l.data) != null && g.items.length)) return l;
    const d = l.data.items, m = await v(this, d.map((i) => i.unique)).catch(() => {
    });
    return { data: { items: d.map((i) => {
      const w = m == null ? void 0 : m.get(i.unique);
      return w ? {
        entityType: "ekom-catalog-result",
        unique: i.unique,
        name: i.name,
        href: i.href,
        document: i,
        detail: w
      } : i;
    }), total: l.data.total } };
  }
}
s = new WeakMap(), c = new WeakSet(), E = async function() {
  const a = await fetch("/ekom/backoffice/CatalogPicker/types");
  if (!a.ok) throw new Error("Unable to load Ekom catalog types");
  return a.json();
};
export {
  M as CatalogGlobalSearch,
  M as api
};
