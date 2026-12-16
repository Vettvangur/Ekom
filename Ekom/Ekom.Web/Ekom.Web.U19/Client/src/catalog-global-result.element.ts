import { UmbDocumentVariantState } from '@umbraco-cms/backoffice/document';
import { css, html, nothing } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import type { ManifestSearchResultItem } from '@umbraco-cms/backoffice/search';
import type { CatalogResult } from './catalog-global-search';

export class CatalogGlobalResultElement extends UmbLitElement {
  static override properties = { item: { attribute: false } };
  declare item?: CatalogResult;

  override render() {
    if (!this.item) return nothing;
    const { document, detail } = this.item;
    // Umbraco renders the localized label, breadcrumb and culture-specific draft badge.
    const published = detail.published && !document.variants.some(v => v.state === UmbDocumentVariantState.DRAFT);
    return html`
      ${detail.thumbnail ? html`
        <img src=${detail.thumbnail} alt="" loading="lazy"
             @error=${(event: Event) => { (event.currentTarget as HTMLImageElement).hidden = true; }} />
      ` : nothing}
      <umb-extension-slot type="searchResultItem" .props=${{ item: document }}
        .filter=${(manifest: ManifestSearchResultItem) => manifest.forEntityTypes.includes(document.entityType)}
        default-element="umb-search-result-item"></umb-extension-slot>
      <div>
        ${detail.sku ? html`<span>SKU ${detail.sku}</span>` : nothing}
        ${published ? html`<uui-tag color="positive">Published</uui-tag>` : nothing}
      </div>
    `;
  }

  static override styles = css`
    :host { display: flex; align-items: center; width: 100%; min-width: 0; }
    img { width: 44px; height: 44px; object-fit: contain; margin-left: var(--uui-size-3); }
    umb-extension-slot { display: flex; flex: 1; min-width: 0; overflow-wrap: anywhere; }
    div { display: grid; justify-items: end; gap: var(--uui-size-1); font-size: 12px; padding-right: var(--uui-size-5); }
    span { overflow-wrap: anywhere; max-width: 11em; }
  `;
}

customElements.define('ekom-catalog-global-result', CatalogGlobalResultElement);
export { CatalogGlobalResultElement as element };
