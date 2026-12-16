import type { UmbDeselectedEvent, UmbSelectedEvent } from '@umbraco-cms/backoffice/event';
import { css, html, nothing } from '@umbraco-cms/backoffice/external/lit';
import { UmbPickerSearchResultItemElementBase } from '@umbraco-cms/backoffice/picker';
import type { UmbSearchResultItemModel } from '@umbraco-cms/backoffice/search';
import { details } from './catalog-results.condition';

export class EkomCatalogResultElement extends UmbPickerSearchResultItemElementBase<UmbSearchResultItemModel> {
  override render() {
    const item = this.item;
    if (!item) return nothing;
    const row = details.get(item);
    const disabled = this.disabled || (row?.available === false && !this._isSelected);

    // Retain Umbraco's localized name, breadcrumb, draft badge and selection handling.
    return html`
      ${row?.thumbnail ? html`
        <img src=${row.thumbnail} alt="" loading="lazy"
             @error=${(event: Event) => { (event.currentTarget as HTMLImageElement).hidden = true; }} />
      ` : nothing}
      <umb-entity-item-ref
        .item=${item}
        select-only
        ?selectable=${!disabled}
        ?selected=${this._isSelected}
        ?disabled=${disabled}
        @selected=${(event: UmbSelectedEvent) => {
          if (!disabled && event.unique === item.unique) this.pickerContext?.selection.select(item.unique);
        }}
        @deselected=${(event: UmbDeselectedEvent) => {
          if (event.unique === item.unique) this.pickerContext?.selection.deselect(item.unique);
        }}>
      </umb-entity-item-ref>
      ${row ? html`
        <div>
          ${row.sku ? html`<span>SKU ${row.sku}</span>` : nothing}
          ${!row.available ? html`<uui-tag color="warning">Outside this store</uui-tag>`
            : row.published ? html`<uui-tag color="positive">Published</uui-tag>` : nothing}
        </div>` : nothing}
    `;
  }

  static override styles = css`
    :host { display: flex; align-items: center; gap: var(--uui-size-3); }
    img { width: 44px; height: 44px; object-fit: contain; }
    umb-entity-item-ref { flex: 1; min-width: 0; }
    div { display: grid; justify-items: end; gap: var(--uui-size-1); font-size: 12px; }
    span { overflow-wrap: anywhere; max-width: 11em; }
  `;
}
customElements.define('ekom-catalog-result', EkomCatalogResultElement);
export { EkomCatalogResultElement as element };
