import type { ManifestWithDynamicConditions } from '@umbraco-cms/backoffice/extension-api';
import { manifests as shared } from '../../../Ekom.Web.U17/Client/src/manifests';

type PickerRow = UmbExtensionManifestMap['umbPickerSearchResultItem'] & ManifestWithDynamicConditions;

export const manifests: (UmbExtensionManifest | PickerRow)[] = [
  ...shared,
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
