var m = Object.defineProperty;
var c = (i, t, e) => t in i ? m(i, t, { enumerable: !0, configurable: !0, writable: !0, value: e }) : i[t] = e;
var r = (i, t, e) => c(i, typeof t != "symbol" ? t + "" : t, e);
import { nothing as a, html as s, css as o } from "@umbraco-cms/backoffice/external/lit";
import { UmbPickerSearchResultItemElementBase as h } from "@umbraco-cms/backoffice/picker";
import { details as p } from "./catalog-results.condition.js";
class d extends h {
  render() {
    const t = this.item;
    if (!t) return a;
    const e = p.get(t), u = this.disabled || (e == null ? void 0 : e.available) === !1 && !this._isSelected;
    return s`
      ${e != null && e.thumbnail ? s`
        <img src=${e.thumbnail} alt="" loading="lazy"
             @error=${(l) => {
      l.currentTarget.hidden = !0;
    }} />
      ` : a}
      <umb-entity-item-ref
        .item=${t}
        select-only
        ?selectable=${!u}
        ?selected=${this._isSelected}
        ?disabled=${u}
        @selected=${(l) => {
      var n;
      !u && l.unique === t.unique && ((n = this.pickerContext) == null || n.selection.select(t.unique));
    }}
        @deselected=${(l) => {
      var n;
      l.unique === t.unique && ((n = this.pickerContext) == null || n.selection.deselect(t.unique));
    }}>
      </umb-entity-item-ref>
      ${e ? s`
        <div>
          ${e.sku ? s`<span>SKU ${e.sku}</span>` : a}
          ${e.available ? e.published ? s`<uui-tag color="positive">Published</uui-tag>` : a : s`<uui-tag color="warning">Outside this store</uui-tag>`}
        </div>` : a}
    `;
  }
}
r(d, "styles", o`
    :host { display: flex; align-items: center; gap: var(--uui-size-3); }
    img { width: 44px; height: 44px; object-fit: contain; }
    umb-entity-item-ref { flex: 1; min-width: 0; }
    div { display: grid; justify-items: end; gap: var(--uui-size-1); font-size: 12px; }
    span { overflow-wrap: anywhere; max-width: 11em; }
  `);
customElements.define("ekom-catalog-result", d);
export {
  d as EkomCatalogResultElement,
  d as element
};
