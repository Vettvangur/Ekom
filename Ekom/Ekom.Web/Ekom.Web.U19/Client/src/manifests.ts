import { UMB_CONTENT_SECTION_ALIAS } from '@umbraco-cms/backoffice/content';
import { UMB_DOCUMENT_SEARCH_PROVIDER_ALIAS } from '@umbraco-cms/backoffice/document';
import { UMB_SECTION_USER_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/section';
import type { ManifestGlobalSearch } from '@umbraco-cms/backoffice/search';
import type { ManifestWithDynamicConditions } from '@umbraco-cms/backoffice/extension-api';
import { manifests as shared } from '../../../Ekom.Web.U17/Client/src/manifests';

type PickerRow = UmbExtensionManifestMap['umbPickerSearchResultItem'] & ManifestWithDynamicConditions;

function catalogSearch(label: 'Products' | 'Categories', weight: number): ManifestGlobalSearch {
  return {
    type: 'globalSearch',
    alias: `Ekom.GlobalSearch.${label}`,
    name: `Ekom ${label} Global Search`,
    weight,
    api: () => import('./catalog-global-search'),
    meta: { label, searchProviderAlias: UMB_DOCUMENT_SEARCH_PROVIDER_ALIAS },
    conditions: [{ alias: UMB_SECTION_USER_PERMISSION_CONDITION_ALIAS, match: UMB_CONTENT_SECTION_ALIAS }],
  };
}

export const manifests: (UmbExtensionManifest | PickerRow)[] = [
  ...shared,
  catalogSearch('Products', 790),
  catalogSearch('Categories', 780),
  {
    type: 'searchResultItem',
    alias: 'Ekom.SearchResultItem.Catalog',
    name: 'Ekom catalog search result',
    forEntityTypes: ['ekom-catalog-result'],
    element: () => import('./catalog-global-result.element'),
  },
  {
    type: 'condition',
    alias: 'Ekom.Condition.CatalogResults',
    name: 'Ekom catalog picker results',
    api: () => import('./catalog-results.condition'),
  },
  {
    type: 'pickerSearchResultItem',
    kind: 'default',
    alias: 'Ekom.PickerSearchResultItem.Catalog',
    name: 'Ekom catalog picker result',
    forEntityTypes: ['document'],
    overwrites: 'Umb.PickerSearchResultItem.Document',
    conditions: [{ alias: 'Ekom.Condition.CatalogResults' }],
    element: () => import('./catalog-result.element'),
  } satisfies PickerRow,
];
