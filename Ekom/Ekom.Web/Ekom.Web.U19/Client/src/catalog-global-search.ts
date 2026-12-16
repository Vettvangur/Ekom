import type { UmbDocumentSearchItemModel, UmbDocumentSearchRequestArgs } from '@umbraco-cms/backoffice/document';
import { UMB_DOCUMENT_TYPE_ENTITY_TYPE } from '@umbraco-cms/backoffice/document-type';
import { UmbGlobalSearchBase, type UmbSearchProvider, type UmbSearchRequestArgs } from '@umbraco-cms/backoffice/search';
import { UMB_VARIANT_CONTEXT } from '@umbraco-cms/backoffice/variant';
import { loadCatalogDetails, type Detail } from './catalog-details';

type CatalogTypes = { products: string[]; categories: string[] };
type DocumentProvider = UmbSearchProvider<UmbDocumentSearchItemModel, UmbDocumentSearchRequestArgs>;
export type CatalogResult = { document: UmbDocumentSearchItemModel; detail: Detail };

export class CatalogGlobalSearch extends UmbGlobalSearchBase<DocumentProvider> {
  #types?: Promise<CatalogTypes>;

  async #loadTypes(): Promise<CatalogTypes> {
    const response = await fetch('/ekom/backoffice/CatalogPicker/types');
    if (!response.ok) throw new Error('Unable to load Ekom catalog types');
    return response.json();
  }

  override async search(args: UmbSearchRequestArgs) {
    await this._init;
    const empty = { data: { items: [], total: 0 } };
    if (!this._searchProvider) return empty;

    // Cache only for this dialog. An empty allowedContentTypes would search all documents.
    const types = await (this.#types ??= this.#loadTypes()).catch(() => {
      this.#types = undefined;
      return undefined;
    });
    const keys = this.manifest?.alias === 'Ekom.GlobalSearch.Products' ? types?.products : types?.categories;
    if (!keys?.length) return empty;

    const context = await this.getContext(UMB_VARIANT_CONTEXT);
    const result = await this._searchProvider.search({
      ...args,
      culture: await context?.getDisplayCulture(),
      allowedContentTypes: keys.map(unique => ({ unique, entityType: UMB_DOCUMENT_TYPE_ENTITY_TYPE })),
    });
    if (!result.data?.items.length) return result;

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
