var d = Object.defineProperty;
var u = (n, o, e) => o in n ? d(n, o, { enumerable: !0, configurable: !0, writable: !0, value: e }) : n[o] = e;
var s = (n, o, e) => u(n, typeof o != "symbol" ? o + "" : o, e);
import { UMB_DOCUMENT_WORKSPACE_CONTEXT as l } from "@umbraco-cms/backoffice/document";
import { UmbElementMixin as h } from "@umbraco-cms/backoffice/element-api";
import { UmbChangeEvent as c } from "@umbraco-cms/backoffice/event";
import { createExtensionElement as y } from "@umbraco-cms/backoffice/extension-api";
import { umbExtensionsRegistry as m } from "@umbraco-cms/backoffice/extension-registry";
import { UmbPropertyEditorConfigCollection as v } from "@umbraco-cms/backoffice/property-editor";
class f extends h(HTMLElement) {
  constructor() {
    super(...arguments);
    s(this, "manifest");
    s(this, "name");
    s(this, "dataSourceAlias");
    s(this, "config");
    s(this, "mandatory");
    s(this, "mandatoryMessage");
    s(this, "nativeEditor");
    s(this, "skus", []);
    s(this, "documentKey");
    s(this, "requestId", 0);
    s(this, "resolving", !0);
    s(this, "status");
    s(this, "resolvedValue", []);
  }
  get value() {
    return this.skus;
  }
  set value(e) {
    this.skus = this.normalizeSkus(e), this.syncNativeValue();
  }
  get readonly() {
    return this.hasAttribute("readonly");
  }
  set readonly(e) {
    this.toggleAttribute("readonly", e), this.syncReadOnlyState();
  }
  connectedCallback() {
    super.connectedCallback(), this.consumeContext(l, (e) => {
      e != null && this.observe(e.unique, (t) => {
        this.documentKey = t ?? void 0, this.syncNativeValue();
      }, "ekomSkuPickerDocument");
    }), this.createNativeEditor();
  }
  disconnectedCallback() {
    var e, t;
    ++this.requestId, (t = (e = this.nativeEditor) == null ? void 0 : e.destroy) == null || t.call(e), super.disconnectedCallback();
  }
  async createNativeEditor() {
    const e = m.getByAlias("Umb.PropertyEditorUi.ContentPicker");
    if (e == null)
      throw new Error("Could not find the Umbraco Content Picker property editor UI.");
    const t = await y(e);
    if (t == null)
      throw new Error("Could not create the Umbraco Content Picker property editor UI.");
    t.manifest = e, t.name = this.name, t.config = this.config ?? new v([]), t.readonly = this.readonly, t.mandatory = this.mandatory, t.mandatoryMessage = this.mandatoryMessage, t.toggleAttribute("readonly", this.readonly), t.addEventListener("change", (r) => this.onNativeEditorChange(r)), t.addEventListener("property-value-change", (r) => this.onNativeEditorChange(r)), this.nativeEditor = t, this.status = document.createElement("div"), this.status.setAttribute("role", "alert"), this.replaceChildren(t, this.status), await this.syncNativeValue();
  }
  async syncNativeValue() {
    const e = ++this.requestId;
    if (this.nativeEditor != null) {
      if (this.resolving = !0, this.syncReadOnlyState(), !this.documentKey) {
        this.showError("Save the document before selecting products.");
        return;
      }
      try {
        const t = await this.post("skus", { skus: this.skus, documentKey: this.documentKey });
        if (e !== this.requestId) return;
        this.resolvedValue = t.map((r) => ({ type: "document", unique: r.key })), this.nativeEditor.value = this.resolvedValue, this.showError(""), this.resolving = !1;
      } catch (t) {
        if (e !== this.requestId) return;
        this.showError(t instanceof Error ? t.message : "Could not load the saved products.");
      }
      this.syncReadOnlyState();
    }
  }
  async onNativeEditorChange(e) {
    if (e.stopPropagation(), this.nativeEditor == null || this.resolving || this.readonly || !this.documentKey) return;
    const t = ++this.requestId, r = this.getKeys(this.nativeEditor.value);
    this.resolving = !0, this.syncReadOnlyState();
    try {
      const i = await this.post("keys", { keys: r, documentKey: this.documentKey });
      if (t !== this.requestId) return;
      if (i.length !== new Set(r).size) throw new Error("Some selected products could not be resolved. The previous selection has been preserved.");
      this.skus = i.map((a) => a.sku), this.resolvedValue = i.map((a) => ({ type: "document", unique: a.key })), this.nativeEditor.value = this.resolvedValue, this.showError(""), this.resolving = !1, this.dispatchEvent(new c());
    } catch (i) {
      if (t !== this.requestId) return;
      this.nativeEditor.value = this.resolvedValue, this.showError(i instanceof Error ? i.message : "Could not resolve the selected products."), this.resolving = !1;
    }
    this.syncReadOnlyState();
  }
  showError(e) {
    this.status && (this.status.textContent = e);
  }
  getKeys(e) {
    return Array.isArray(e) ? e.map((t) => typeof t == "object" && t != null && "unique" in t ? t.unique : void 0).filter((t) => typeof t == "string") : [];
  }
  normalizeSkus(e) {
    return Array.isArray(e) ? e.filter((t) => typeof t == "string").map((t) => t.trim()).filter((t) => t.length > 0) : [];
  }
  syncReadOnlyState() {
    this.nativeEditor != null && (this.nativeEditor.readonly = this.readonly || this.resolving, this.nativeEditor.toggleAttribute("readonly", this.readonly || this.resolving));
  }
  async post(e, t) {
    const r = await fetch(`/ekom/backoffice/SkuProductPicker/${e}`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json"
      },
      body: JSON.stringify(t)
    });
    if (!r.ok) {
      const i = await r.json().catch(() => null);
      throw new Error((i == null ? void 0 : i.message) ?? `Could not resolve selected products (${r.status}).`);
    }
    return r.json();
  }
}
customElements.define("ekom-sku-product-picker", f);
export {
  f as EkomSkuProductPickerElement,
  f as default
};
