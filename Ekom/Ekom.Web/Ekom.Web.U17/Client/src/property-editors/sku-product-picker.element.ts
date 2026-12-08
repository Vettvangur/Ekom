import { UMB_DOCUMENT_WORKSPACE_CONTEXT } from '@umbraco-cms/backoffice/document';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UmbChangeEvent } from '@umbraco-cms/backoffice/event';
import { createExtensionElement } from '@umbraco-cms/backoffice/extension-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import {
  UmbPropertyEditorConfigCollection,
  type ManifestPropertyEditorUi,
  type UmbPropertyEditorConfigCollection as UmbPropertyEditorConfigCollectionType,
  type UmbPropertyEditorUiElement,
} from '@umbraco-cms/backoffice/property-editor';

type DocumentReference = {
  type: 'document';
  unique: string;
};

type SkuProductPickerItem = {
  key: string;
  sku: string;
};

export class EkomSkuProductPickerElement extends UmbElementMixin(HTMLElement) implements UmbPropertyEditorUiElement {
  manifest?: ManifestPropertyEditorUi;
  name?: string;
  dataSourceAlias?: string;
  config?: UmbPropertyEditorConfigCollectionType;
  mandatory?: boolean;
  mandatoryMessage?: string;

  private nativeEditor?: UmbPropertyEditorUiElement;
  private skus: string[] = [];
  private documentKey?: string;
  private requestId = 0;
  private resolving = true;
  private status?: HTMLDivElement;
  private resolvedValue: DocumentReference[] = [];

  get value(): string[] {
    return this.skus;
  }

  set value(value: unknown) {
    this.skus = this.normalizeSkus(value);
    void this.syncNativeValue();
  }

  get readonly(): boolean {
    return this.hasAttribute('readonly');
  }

  set readonly(value: boolean) {
    this.toggleAttribute('readonly', value);
    this.syncReadOnlyState();
  }

  override connectedCallback(): void {
    super.connectedCallback();
    this.consumeContext(UMB_DOCUMENT_WORKSPACE_CONTEXT, context => {
      if (context == null) return;
      this.observe(context.unique, key => {
        this.documentKey = key ?? undefined;
        void this.syncNativeValue();
      }, 'ekomSkuPickerDocument');
    });
    void this.createNativeEditor();
  }

  override disconnectedCallback(): void {
    ++this.requestId;
    this.nativeEditor?.destroy?.();
    super.disconnectedCallback();
  }

  private async createNativeEditor(): Promise<void> {
    const manifest = umbExtensionsRegistry.getByAlias<ManifestPropertyEditorUi>('Umb.PropertyEditorUi.ContentPicker');
    if (manifest == null) {
      throw new Error('Could not find the Umbraco Content Picker property editor UI.');
    }

    const editor = await createExtensionElement<UmbPropertyEditorUiElement>(manifest);
    if (editor == null) {
      throw new Error('Could not create the Umbraco Content Picker property editor UI.');
    }

    editor.manifest = manifest;
    editor.name = this.name;
    editor.config = this.config ?? new UmbPropertyEditorConfigCollection([]);
    editor.readonly = this.readonly;
    editor.mandatory = this.mandatory;
    editor.mandatoryMessage = this.mandatoryMessage;
    editor.toggleAttribute('readonly', this.readonly);
    editor.addEventListener('change', event => this.onNativeEditorChange(event));
    editor.addEventListener('property-value-change', event => this.onNativeEditorChange(event));

    this.nativeEditor = editor;
    this.status = document.createElement('div');
    this.status.setAttribute('role', 'alert');
    this.replaceChildren(editor, this.status);
    await this.syncNativeValue();
  }

  private async syncNativeValue(): Promise<void> {
    const requestId = ++this.requestId;
    if (this.nativeEditor == null) return;
    this.resolving = true;
    this.syncReadOnlyState();
    if (!this.documentKey) {
      this.showError('Save the document before selecting products.');
      return;
    }
    try {
      const items = await this.post<SkuProductPickerItem[]>('skus', { skus: this.skus, documentKey: this.documentKey });
      if (requestId !== this.requestId) return;
      this.resolvedValue = items.map(item => ({ type: 'document', unique: item.key }));
      this.nativeEditor.value = this.resolvedValue;
      this.showError('');
      this.resolving = false;
    } catch (error) {
      if (requestId !== this.requestId) return;
      this.showError(error instanceof Error ? error.message : 'Could not load the saved products.');
      // Keep unresolved saved SKUs intact and prevent edits to a partial selection.
    }
    this.syncReadOnlyState();
  }

  private async onNativeEditorChange(event: Event): Promise<void> {
    event.stopPropagation();
    if (this.nativeEditor == null || this.resolving || this.readonly || !this.documentKey) return;
    const requestId = ++this.requestId;
    const keys = this.getKeys(this.nativeEditor.value);
    this.resolving = true;
    this.syncReadOnlyState();
    try {
      const items = await this.post<SkuProductPickerItem[]>('keys', { keys, documentKey: this.documentKey });
      if (requestId !== this.requestId) return;
      if (items.length !== new Set(keys).size) throw new Error('Some selected products could not be resolved. The previous selection has been preserved.');
      this.skus = items.map(item => item.sku);
      this.resolvedValue = items.map(item => ({ type: 'document', unique: item.key }));
      this.nativeEditor.value = this.resolvedValue;
      this.showError('');
      this.resolving = false;
      this.dispatchEvent(new UmbChangeEvent());
    } catch (error) {
      if (requestId !== this.requestId) return;
      this.nativeEditor.value = this.resolvedValue;
      this.showError(error instanceof Error ? error.message : 'Could not resolve the selected products.');
      this.resolving = false;
    }
    this.syncReadOnlyState();
  }

  private showError(message: string): void {
    if (this.status) this.status.textContent = message;
  }

  private getKeys(value: unknown): string[] {
    if (!Array.isArray(value)) {
      return [];
    }

    return value
      .map(item => typeof item === 'object' && item != null && 'unique' in item ? item.unique : undefined)
      .filter((key): key is string => typeof key === 'string');
  }

  private normalizeSkus(value: unknown): string[] {
    if (!Array.isArray(value)) {
      return [];
    }

    return value
      .filter((sku): sku is string => typeof sku === 'string')
      .map(sku => sku.trim())
      .filter(sku => sku.length > 0);
  }

  private syncReadOnlyState(): void {
    if (this.nativeEditor == null) {
      return;
    }

    this.nativeEditor.readonly = this.readonly || this.resolving;
    this.nativeEditor.toggleAttribute('readonly', this.readonly || this.resolving);
  }

  private async post<T>(route: string, body: unknown): Promise<T> {
    const response = await fetch(`/ekom/backoffice/SkuProductPicker/${route}`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(body),
    });

    if (!response.ok) {
      const error = await response.json().catch(() => null) as { message?: string } | null;
      throw new Error(error?.message ?? `Could not resolve selected products (${response.status}).`);
    }

    return response.json() as Promise<T>;
  }
}

customElements.define('ekom-sku-product-picker', EkomSkuProductPickerElement);

declare global {
  interface HTMLElementTagNameMap {
    'ekom-sku-product-picker': EkomSkuProductPickerElement;
  }
}

export default EkomSkuProductPickerElement;
