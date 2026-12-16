import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UMB_DOCUMENT_SEARCH_PROVIDER_ALIAS, UMB_DOCUMENT_WORKSPACE_CONTEXT } from '@umbraco-cms/backoffice/document';
import type { UmbConditionConfigBase, UmbConditionControllerArguments } from '@umbraco-cms/backoffice/extension-api';
import { UmbConditionBase } from '@umbraco-cms/backoffice/extension-registry';
import { loadCatalogDetails, type Detail } from './catalog-details';
import { UMB_PICKER_CONTEXT, type UmbPickerContext } from '@umbraco-cms/backoffice/picker';
import type { UmbSearchResultItemModel } from '@umbraco-cms/backoffice/search';

type Config = UmbConditionConfigBase<'Ekom.Condition.CatalogResults'>;

// Umbraco creates a condition per row. Share requests only within this result page.
const requests = new WeakMap<UmbSearchResultItemModel[], Promise<boolean>>();
export const details = new WeakMap<UmbSearchResultItemModel, Detail>();

export default class CatalogResultsCondition extends UmbConditionBase<Config> {
  constructor(host: UmbControllerHost, args: UmbConditionControllerArguments<Config>) {
    super(host, args);
    let revision = 0;
    this.consumeContext(UMB_PICKER_CONTEXT, picker => {
      ++revision;
      const config = picker?.search.getConfig();
      if (!picker || config?.providerAlias !== UMB_DOCUMENT_SEARCH_PROVIDER_ALIAS ||
          !config.searchFrom?.unique || !Array.isArray(config.queryParams?.allowedContentTypes) ||
          !config.queryParams.allowedContentTypes.length) {
        this.permitted = false;
        return;
      }
      this.observe(picker.search.resultItems, async items => {
        // A keyed row can survive a query change. Ignore stale page responses.
        const page = ++revision;
        this.permitted = false;
        if (!items.length) return;
        let request = requests.get(items);
        if (!request) {
          // A previous row can be removed while the next page loads. Keep the
          // request on the picker, which survives the change of results.
          request = CatalogResultsCondition.loadPage(picker, items).catch(() => false);
          requests.set(items, request);
        }
        const permitted = await request;
        if (page === revision) this.permitted = permitted;
      });
    });
  }

  private static async loadPage(picker: UmbPickerContext, items: UmbSearchResultItemModel[]): Promise<boolean> {
    const workspace = await picker.getContext(UMB_DOCUMENT_WORKSPACE_CONTEXT);
    const byKey = await loadCatalogDetails(picker, items.map(item => item.unique), workspace?.getUnique());
    if (!byKey.size) return false;
    for (const item of items) {
      const row = byKey.get(item.unique);
      if (row) details.set(item, row);
    }
    return true;
  }
}

declare global {
  interface UmbExtensionConditionConfigMap { EkomCatalogResults: Config; }
}
