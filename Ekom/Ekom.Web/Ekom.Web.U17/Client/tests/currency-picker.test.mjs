import assert from 'node:assert/strict';
import test from 'node:test';
import { readFileSync } from 'node:fs';
import { runInNewContext } from 'node:vm';
import { JSDOM } from 'jsdom';
import ts from 'typescript';

function fixture(value) {
  const dom = new JSDOM('<main></main>');
  const exports = {};
  const modules = { '@umbraco-cms/backoffice/event': { UmbChangeEvent: class extends dom.window.Event { constructor() { super('change'); } } } };
  runInNewContext(ts.transpileModule(readFileSync(new URL('../src/property-editors/currency-picker.element.ts', import.meta.url), 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 },
  }).outputText, { exports, require: name => modules[name], HTMLElement: dom.window.HTMLElement, customElements: dom.window.customElements });
  const element = dom.window.document.createElement('ekom-currency-picker');
  let changes = 0;
  element.addEventListener('change', event => { if (event.target === element) changes += 1; });
  if (value !== undefined) element.value = value;
  dom.window.document.querySelector('main').append(element);
  const plain = () => JSON.parse(JSON.stringify(element.value));
  const search = text => {
    const input = element.querySelector('.ekom-currency-add input');
    input.value = text;
    input.dispatchEvent(new dom.window.Event('input'));
    return [...element.querySelectorAll('[data-result]')];
  };
  const pick = option => option.dispatchEvent(new dom.window.MouseEvent('mousedown', { bubbles: true, cancelable: true }));
  return { dom, exports, element, plain, search, pick, changes: () => changes };
}

test('stored currencies are listed by name with the first marked as default', () => {
  const { dom, element } = fixture([
    { currencyFormat: 'C', currencyValue: 'en-US', sort: 1 },
    { currencyFormat: 'C', currencyValue: 'is-IS', sort: 0 },
  ]);
  const rows = [...element.querySelectorAll('.ekom-currency-row')];
  assert.deepEqual(rows.map(row => row.querySelector('.ekom-currency-code').textContent), ['ISK', 'USD']);
  assert.match(rows[0].querySelector('.ekom-currency-name').textContent, /Icelandic Kr.na\s*Default/);
  assert.match(rows[0].querySelector('small').textContent, /Icelandic \(Iceland\) . is-IS/);
  assert.equal(element.querySelectorAll('.ekom-currency-default').length, 1);
  assert.equal(rows[0].querySelector('.ekom-currency-preview').firstChild.textContent, '12.346 kr');
  dom.window.close();
});

test('searching by code, country or culture finds the currency and adding keeps the stored shape', () => {
  const { dom, element, plain, search, pick, changes } = fixture([]);
  assert.match(element.querySelector('.ekom-currency-empty').textContent, /No currencies added/);
  assert.ok(search('EUR').length > 10);
  assert.equal(search('iceland')[0].querySelector('.ekom-currency-code').textContent, 'ISK');
  assert.equal(search('dan')[0].querySelector('.ekom-currency-code').textContent, 'DKK');
  assert.match(search('fr-CH')[0].textContent, /CHF[\s\S]*French \(Switzerland\)/);
  pick(search('isk')[0]);
  pick(search('da-DK')[0]);
  assert.deepEqual(plain(), [
    { currencyFormat: 'C', currencyValue: 'is-IS', sort: 0 },
    { currencyFormat: 'C', currencyValue: 'da-DK', sort: 1 },
  ]);
  assert.equal(changes(), 2);

  const again = search('isk')[0];
  assert.equal(again.getAttribute('aria-disabled'), 'true');
  pick(again);
  assert.equal(element.value.length, 2);
  dom.window.close();
});

test('rows can be reordered and removed, renumbering sort', () => {
  const { dom, element, plain } = fixture([
    { currencyFormat: 'C', currencyValue: 'is-IS', sort: 0 },
    { currencyFormat: 'C2', currencyValue: 'en-US', Sort: 1 },
    { currencyFormat: 'C', currencyValue: 'de-DE', sort: 2 },
  ]);
  assert.equal(element.querySelector('[data-index="0"] [data-action=up]').disabled, true);
  element.querySelector('[data-index="1"] [data-action=up]').click();
  assert.deepEqual(plain().map(item => [item.currencyValue, item.sort]), [['en-US', 0], ['is-IS', 1], ['de-DE', 2]]);
  element.querySelector('[data-index="1"] [data-action=remove]').click();
  assert.deepEqual(plain().map(item => [item.currencyValue, item.currencyFormat, item.sort]), [['en-US', 'C2', 0], ['de-DE', 'C', 1]]);
  dom.window.close();
});

test('decimals map to .NET format strings and custom formats survive', () => {
  const { dom, exports, element, plain } = fixture([
    { currencyFormat: 'C', currencyValue: 'en-US', sort: 0 },
    { currencyFormat: '#,##0 kr', currencyValue: 'is-IS', sort: 1 },
  ]);
  const change = (selector, value) => {
    const control = element.querySelector(selector);
    control.value = value;
    control.dispatchEvent(new dom.window.Event('change', { bubbles: true }));
  };
  assert.equal(element.querySelector('[data-index="1"] [data-format]').value, 'custom');
  assert.equal(element.querySelector('[data-index="1"] [data-custom-format]').value, '#,##0 kr');
  assert.equal(element.querySelector('[data-index="0"] [data-custom-format]'), null);
  assert.equal(element.querySelector('[data-index="0"] .ekom-currency-preview').firstChild.textContent, '$12,345.68');

  change('[data-index="0"] [data-format]', 'C0');
  assert.equal(plain()[0].currencyFormat, 'C0');
  assert.equal(element.querySelector('[data-index="0"] .ekom-currency-preview').firstChild.textContent, '$12,346');

  change('[data-index="0"] [data-format]', 'custom');
  assert.equal(plain()[0].currencyFormat, 'C0');
  change('[data-index="0"] [data-custom-format]', 'N1');
  assert.equal(plain()[0].currencyFormat, 'N1');
  assert.equal(element.querySelector('[data-index="0"] .ekom-currency-preview').textContent, '');

  assert.equal(exports.standardFormatDecimals('c3'), 3);
  assert.equal(exports.standardFormatDecimals('N2'), undefined);
  assert.equal(exports.describeCulture('xx'), undefined);
  dom.window.close();
});

test('readonly disables every control', () => {
  const { dom, element, search } = fixture([{ currencyFormat: 'C', currencyValue: 'is-IS', sort: 0 }]);
  element.readonly = true;
  assert.equal(element.querySelectorAll('.ekom-currency-row :is(button, select):not(:disabled)').length, 0);
  assert.equal(element.querySelector('.ekom-currency-add input').disabled, true);
  assert.equal(search('usd').length, 0);
  dom.window.close();
});
