import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { setImmediate } from 'node:timers/promises';
import { runInNewContext } from 'node:vm';
import ts from 'typescript';

const source = readFileSync(new URL('../src/property-editors/sku-product-picker.element.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, { compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.CommonJS } }).outputText;

function setup() {
  const requests = [];
  const responses = [];
  class Element {
    attributes = new Set();
    events = [];
    children = [];
    listeners = {};
    hasAttribute(name) { return this.attributes.has(name); }
    toggleAttribute(name, enabled) { if (enabled) this.attributes.add(name); else this.attributes.delete(name); }
    setAttribute() {}
    addEventListener(name, callback) { this.listeners[name] = callback; }
    replaceChildren(...children) { this.children = children; }
    dispatchEvent(event) { this.events.push(event); }
  }
  const native = new Element();
  const modules = {
    '@umbraco-cms/backoffice/document': { UMB_DOCUMENT_WORKSPACE_CONTEXT: {} },
    '@umbraco-cms/backoffice/element-api': { UmbElementMixin: Base => class extends Base {
      connectedCallback() {}
      disconnectedCallback() {}
      consumeContext(token, callback) { this.contextCallback = callback; }
      observe(source, callback) { this.documentChanged = callback; callback(source); }
    } },
    '@umbraco-cms/backoffice/event': { UmbChangeEvent: class {} },
    '@umbraco-cms/backoffice/extension-api': { createExtensionElement: async () => native },
    '@umbraco-cms/backoffice/extension-registry': { umbExtensionsRegistry: { getByAlias: () => ({}) } },
    '@umbraco-cms/backoffice/property-editor': { UmbPropertyEditorConfigCollection: class {} },
  };
  const exports = {};
  runInNewContext(compiled, {
    exports, require: name => modules[name], HTMLElement: Element,
    customElements: { define() {} }, document: { createElement: () => new Element() },
    fetch: async (url, options) => {
      requests.push({ url, ...JSON.parse(options.body) });
      const response = responses.shift();
      assert.ok(response, 'Expected a mocked response');
      return typeof response === 'function' ? response() : response;
    },
  });
  const editor = new exports.EkomSkuProductPickerElement();
  const success = items => ({ ok: true, json: async () => items });
  const failure = message => ({ ok: false, status: 400, json: async () => ({ message }) });
  return { editor, native, requests, responses, success, failure };
}

async function initialize(s, skus = ['ornament']) {
  s.editor.value = skus;
  s.responses.push(s.success(skus.map(sku => ({ sku, key: sku + '-is' }))));
  s.editor.connectedCallback();
  s.editor.contextCallback({ unique: 'package-is' });
  await setImmediate();
}

test('loads and saves NanoFoamer with document store context and survives reload', async () => {
  const s = setup();
  await initialize(s);
  s.native.value = [{ unique: 'ornament-is' }, { unique: 'nano-is' }];
  s.responses.push(s.success([{ sku: 'ornament', key: 'ornament-is' }, { sku: '12619105', key: 'nano-is' }]));
  await s.native.listeners.change({ stopPropagation() {} });
  assert.deepEqual(Array.from(s.editor.value), ['ornament', '12619105']);
  assert.equal(s.requests.at(-1).documentKey, 'package-is');
  s.responses.push(s.success([{ sku: 'ornament', key: 'ornament-is' }, { sku: '12619105', key: 'nano-is' }]));
  s.editor.value = ['ornament', '12619105'];
  await setImmediate();
  assert.equal(s.native.value[1].unique, 'nano-is');
  assert.equal(s.requests.at(-1).documentKey, 'package-is');
});

test('failed selection preserves the saved SKU and displays the server error', async () => {
  const s = setup();
  await initialize(s);
  s.native.value = [{ unique: 'nano-fi' }];
  s.responses.push(s.failure('Product does not belong to IS.'));
  await s.native.listeners.change({ stopPropagation() {} });
  assert.deepEqual(Array.from(s.editor.value), ['ornament']);
  assert.equal(s.native.value[0].unique, 'ornament-is');
  assert.equal(s.editor.children[1].textContent, 'Product does not belong to IS.');
  assert.equal(s.editor.events.length, 0);
});

test('an unresolved saved selection is preserved and locked against partial edits', async () => {
  const s = setup();
  s.editor.value = ['12619105'];
  s.responses.push(s.failure('SKU is ambiguous in IS.'));
  s.editor.connectedCallback();
  s.editor.contextCallback({ unique: 'package-is' });
  await setImmediate();
  assert.deepEqual(Array.from(s.editor.value), ['12619105']);
  assert.equal(s.native.readonly, true);
  assert.equal(s.editor.children[1].textContent, 'SKU is ambiguous in IS.');
});

test('stale responses cannot replace selections after switching document context', async () => {
  const s = setup();
  await initialize(s);
  let resolve;
  s.responses.push(() => new Promise(done => { resolve = done; }));
  s.editor.value = ['12619105'];
  s.responses.push(s.success([{ sku: '12619105', key: 'nano-fi' }]));
  s.editor.documentChanged('package-fi');
  await setImmediate();
  resolve(s.success([{ sku: '12619105', key: 'nano-is' }]));
  await setImmediate();
  assert.equal(s.native.value[0].unique, 'nano-fi');
});
