import { UMB_DOCUMENT_SEARCH_PROVIDER_ALIAS as c, UMB_DOCUMENT_WORKSPACE_CONTEXT as h } from "@umbraco-cms/backoffice/document";
import { UmbConditionBase as d } from "@umbraco-cms/backoffice/extension-registry";
import { UmbImagingRepository as g } from "@umbraco-cms/backoffice/imaging";
import { UMB_PICKER_CONTEXT as p } from "@umbraco-cms/backoffice/picker";
const u = /* @__PURE__ */ new WeakMap(), y = /* @__PURE__ */ new WeakMap();
class P extends d {
  constructor(r, i) {
    super(r, i);
    let n = 0;
    this.consumeContext(p, (s) => {
      var l, e;
      ++n;
      const a = s == null ? void 0 : s.search.getConfig();
      if (!s || (a == null ? void 0 : a.providerAlias) !== c || !((l = a.searchFrom) != null && l.unique) || !Array.isArray((e = a.queryParams) == null ? void 0 : e.allowedContentTypes) || !a.queryParams.allowedContentTypes.length) {
        this.permitted = !1;
        return;
      }
      this.observe(s.search.resultItems, async (t) => {
        const m = ++n;
        if (this.permitted = !1, !t.length) return;
        let o = u.get(t);
        o || (o = this.loadPage(t).catch(() => !1), u.set(t, o));
        const f = await o;
        m === n && (this.permitted = f);
      });
    });
  }
  async loadPage(r) {
    const i = await this.getContext(h), n = await fetch("/ekom/backoffice/CatalogPicker/details", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ keys: r.map((e) => e.unique), documentKey: i == null ? void 0 : i.getUnique() })
    });
    if (!n.ok) return !1;
    const s = await n.json();
    if (!s.length) return !1;
    const a = [...new Set(s.map((e) => e.image).filter(Boolean))];
    if (a.length) {
      const e = new g(this);
      try {
        const { data: t } = await e.requestResizedItems(a, { width: 88, height: 88, mode: "Max" }), m = new Map(t == null ? void 0 : t.map((o) => [o.unique, o.url]));
        for (const o of s) o.thumbnail = m.get(o.image) ?? void 0;
      } catch {
      } finally {
        e.destroy();
      }
    }
    const l = new Map(s.map((e) => [e.key, e]));
    for (const e of r) {
      const t = l.get(e.unique);
      t && y.set(e, t);
    }
    return !0;
  }
}
export {
  P as default,
  y as details
};
