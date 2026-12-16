import type { UmbDocumentSearchItemModel, UmbDocumentSearchRequestArgs } from '@umbraco-cms/backoffice/document';
import { UMB_DOCUMENT_TYPE_ENTITY_TYPE } from '@umbraco-cms/backoffice/document-type';
import { UMB_NOTIFICATION_CONTEXT } from '@umbraco-cms/backoffice/notification';
import { UmbGlobalSearchBase, type UmbSearchProvider, type UmbSearchRequestArgs } from '@umbraco-cms/backoffice/search';
import { UMB_VARIANT_CONTEXT } from '@umbraco-cms/backoffice/variant';
import { loadCatalogDetails, type Detail } from './catalog-details';

type CatalogTypes = { products: string[]; categories: string[] };
type DocumentProvider = UmbSearchProvider<UmbDocumentSearchItemModel, UmbDocumentSearchRequestArgs>;
export type CatalogResult = { document: UmbDocumentSearchItemModel; detail: Detail };

export class CatalogGlobalSearch extends UmbGlobalSearchBase<DocumentProvider> {
  #types?: Promise<CatalogTypes>;
  #revision = 0;
  #notified = false;

  async #loadTypes(): Promise<CatalogTypes> {
    const response = await fetch('/ekom/backoffice/CatalogPicker/types');
    if (!response.ok) throw new Error('Unable to load Ekom catalog types');
    return response.json();
  }

  override async search(args: UmbSearchRequestArgs) {
    const revision = ++this.#revision;
    try {
      const result = await this.#search(args);
      if (revision === this.#revision) this.#notified = false;
      return result;
    } catch (error) {
      // Failed searches must settle the modal's loading state. Alert once per outage.
      if (revision === this.#revision && !this.#notified &&
          !(error instanceof DOMException && error.name === 'AbortError')) {
        this.#notified = true;
        const notifications = await this.getContext(UMB_NOTIFICATION_CONTEXT);
        notifications?.peek('danger', {
          data: { headline: 'Catalog search unavailable', message: 'Please try searching again in a moment.' },
        });
      }
      return { data: { items: [], total: 0 } };
    }
  }

  async #search(args: UmbSearchRequestArgs) {
    await this._init;
    const empty = { data: { items: [], total: 0 } };
    if (!this._searchProvider) throw new Error('Document search provider unavailable');

    // Cache only for this dialog. An empty allowedContentTypes would search all documents.
    const types = await (this.#types ??= this.#loadTypes()).catch(error => {
      this.#types = undefined;
      throw error;
    });
    const keys = this.manifest?.alias === 'Ekom.GlobalSearch.Products' ? types.products : types.categories;
    if (!keys?.length) return empty;

    const context = await this.getContext(UMB_VARIANT_CONTEXT);
    const result = await this._searchProvider.search({
      ...args,
      culture: await context?.getDisplayCulture(),
      allowedContentTypes: keys.map(unique => ({ unique, entityType: UMB_DOCUMENT_TYPE_ENTITY_TYPE })),
    });
    if (result.error || !result.data) throw result.error ?? new Error('Document search failed');
    if (!result.data.items.length) return result;

    const documents = result.data.items;
    const details = await loadCatalogDetails(this, documents.map(item => item.unique)).catch(() => undefined);
    const items = documents.map(document => {
      const detail = details?.get(document.unique);
      // Retain native navigation and fall back to the standard row if enrichment fails.
      return detail ? {
        entityType: 'ekom-catalog-result', unique: document.unique, name: document.name,
        href: document.href, document, detail,
      } : document;
    });
    return { data: { items, total: result.data.total } };
  }
}

export { CatalogGlobalSearch as api };
