import { UMB_DOCUMENT_SEARCH_PROVIDER_ALIAS as d, UMB_DOCUMENT_WORKSPACE_CONTEXT as g } from "@umbraco-cms/backoffice/document";
import { UmbConditionBase as h } from "@umbraco-cms/backoffice/extension-registry";
import { UmbImagingRepository as y } from "@umbraco-cms/backoffice/imaging";
import { UMB_PICKER_CONTEXT as p } from "@umbraco-cms/backoffice/picker";
const f = /* @__PURE__ */ new WeakMap(), w = /* @__PURE__ */ new WeakMap();
class c extends h {
  constructor(l, m) {
    super(l, m);
    let a = 0;
    this.consumeContext(p, (s) => {
      var i, u;
      ++a;
      const t = s == null ? void 0 : s.search.getConfig();
      if (!s || (t == null ? void 0 : t.providerAlias) !== d || !((i = t.searchFrom) != null && i.unique) || !Array.isArray((u = t.queryParams) == null ? void 0 : u.allowedContentTypes) || !t.queryParams.allowedContentTypes.length) {
        this.permitted = !1;
        return;
      }
      this.observe(s.search.resultItems, async (e) => {
        const o = ++a;
        if (this.permitted = !1, !e.length) return;
        let r = f.get(e);
        r || (r = c.loadPage(s, e).catch(() => !1), f.set(e, r));
        const n = await r;
        o === a && (this.permitted = n);
      });
    });
  }
  static async loadPage(l, m) {
    const a = await l.getContext(g), s = await fetch("/ekom/backoffice/CatalogPicker/details", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ keys: m.map((e) => e.unique), documentKey: a == null ? void 0 : a.getUnique() })
    });
    if (!s.ok) return !1;
    const t = await s.json();
    if (!t.length) return !1;
    const i = [...new Set(t.map((e) => e.image).filter(Boolean))];
    if (i.length) {
      const e = new y(l);
      try {
        const { data: o } = await e.requestResizedItems(i, { width: 88, height: 88, mode: "Max" }), r = new Map(o == null ? void 0 : o.map((n) => [n.unique, n.url]));
        for (const n of t) n.thumbnail = r.get(n.image) ?? void 0;
      } catch {
      } finally {
        e.destroy();
      }
    }
    const u = new Map(t.map((e) => [e.key, e]));
    for (const e of m) {
      const o = u.get(e.unique);
      o && w.set(e, o);
    }
    return !0;
  }
}
export {
  c as default,
  w as details
};
