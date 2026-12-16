import { UMB_DOCUMENT_SEARCH_PROVIDER_ALIAS as C, UMB_DOCUMENT_WORKSPACE_CONTEXT as c } from "@umbraco-cms/backoffice/document";
import { UmbConditionBase as g } from "@umbraco-cms/backoffice/extension-registry";
import { l as h } from "./catalog-details.js";
import { UMB_PICKER_CONTEXT as y } from "@umbraco-cms/backoffice/picker";
const u = /* @__PURE__ */ new WeakMap(), p = /* @__PURE__ */ new WeakMap();
class f extends g {
  constructor(o, r) {
    super(o, r);
    let s = 0;
    this.consumeContext(y, (e) => {
      var a, l;
      ++s;
      const t = e == null ? void 0 : e.search.getConfig();
      if (!e || (t == null ? void 0 : t.providerAlias) !== C || !((a = t.searchFrom) != null && a.unique) || !Array.isArray((l = t.queryParams) == null ? void 0 : l.allowedContentTypes) || !t.queryParams.allowedContentTypes.length) {
        this.permitted = !1;
        return;
      }
      this.observe(e.search.resultItems, async (n) => {
        const m = ++s;
        if (this.permitted = !1, !n.length) return;
        let i = u.get(n);
        i || (i = f.loadPage(e, n).catch(() => !1), u.set(n, i));
        const d = await i;
        m === s && (this.permitted = d);
      });
    });
  }
  static async loadPage(o, r) {
    const s = await o.getContext(c), e = await h(o, r.map((t) => t.unique), s == null ? void 0 : s.getUnique());
    if (!e.size) return !1;
    for (const t of r) {
      const a = e.get(t.unique);
      a && p.set(t, a);
    }
    return !0;
  }
}
export {
  f as default,
  p as details
};
