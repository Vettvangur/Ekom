var l = Object.defineProperty;
var u = (i, e, t) => e in i ? l(i, e, { enumerable: !0, configurable: !0, writable: !0, value: t }) : i[e] = t;
var a = (i, e, t) => u(i, typeof e != "symbol" ? e + "" : e, t);
import { UmbDocumentVariantState as d } from "@umbraco-cms/backoffice/document";
import { nothing as r, html as n, css as p } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement as h } from "@umbraco-cms/backoffice/lit-element";
class m extends h {
  render() {
    if (!this.item) return r;
    const { document: e, detail: t } = this.item, o = t.published && !e.variants.some((s) => s.state === d.DRAFT);
    return n`
      ${t.thumbnail ? n`
        <img src=${t.thumbnail} alt="" loading="lazy"
             @error=${(s) => {
      s.currentTarget.hidden = !0;
    }} />
      ` : r}
      <umb-extension-slot type="searchResultItem" .props=${{ item: e }}
        .filter=${(s) => s.forEntityTypes.includes(e.entityType)}
        default-element="umb-search-result-item"></umb-extension-slot>
      <div>
        ${t.sku ? n`<span>SKU ${t.sku}</span>` : r}
        ${o ? n`<uui-tag color="positive">Published</uui-tag>` : r}
      </div>
    `;
  }
}
a(m, "properties", { item: { attribute: !1 } }), a(m, "styles", p`
    :host { display: flex; align-items: center; width: 100%; min-width: 0; }
    img { width: 44px; height: 44px; object-fit: contain; margin-left: var(--uui-size-3); }
    umb-extension-slot { display: flex; flex: 1; min-width: 0; overflow-wrap: anywhere; }
    div { display: grid; justify-items: end; gap: var(--uui-size-1); font-size: 12px; padding-right: var(--uui-size-5); }
    span { overflow-wrap: anywhere; max-width: 11em; }
  `);
customElements.define("ekom-catalog-global-result", m);
export {
  m as CatalogGlobalResultElement,
  m as element
};
