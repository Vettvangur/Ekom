import assert from 'node:assert/strict';
import test from 'node:test';
import { readFileSync } from 'node:fs';
import { runInNewContext } from 'node:vm';
import { JSDOM } from 'jsdom';
import ts from 'typescript';
function fixture() {
 const dom = new JSDOM('<main></main>'); const exports = {};
 runInNewContext(ts.transpileModule(readFileSync(new URL('../src/manager/manager-shared.ts',import.meta.url),'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText,{exports,HTMLElement:dom.window.HTMLElement,customElements:dom.window.customElements,CustomEvent:dom.window.CustomEvent});
 exports.registerDateRange(); const element=dom.window.document.createElement('ekom-date-range');element.setAttribute('from','2026-01-15');element.setAttribute('to','2026-01-25');dom.window.document.querySelector('main').append(element);return {dom,element,root:element.shadowRoot,exports};
}
test('range calendar stages changes and only commits on Apply',()=>{
 const {dom,element,root}=fixture();const applied=[];element.addEventListener('date-range-apply',e=>applied.push(e.detail));
 root.querySelector('[data-toggle]').click();assert.equal(root.querySelectorAll('.month').length,2);assert.equal(root.querySelectorAll('[data-preset]').length,8);
 root.querySelector('[data-day="2026-01-20"]').click();assert.equal(root.querySelector('[data-apply]').disabled,true);
 root.querySelector('[data-day="2026-02-03"]').click();assert.equal(element.getAttribute('from'),'2026-01-15');assert.equal(applied.length,0);
 root.querySelector('[data-apply]').click();assert.equal(applied[0].from,'2026-01-20');assert.equal(applied[0].to,'2026-02-03');assert.equal(root.querySelector('[role=dialog]'),null);dom.window.close();
});
test('Cancel and Escape discard preset changes without fetching',()=>{
 const {dom,element,root}=fixture();let changes=0;element.addEventListener('date-range-apply',()=>changes++);
 for(const action of ['cancel','escape']){root.querySelector('[data-toggle]').click();root.querySelector('[data-preset="0"]').click();if(action==='cancel')root.querySelector('[data-cancel]').click();else element.dispatchEvent(new dom.window.KeyboardEvent('keydown',{key:'Escape',bubbles:true}));assert.equal(element.getAttribute('from'),'2026-01-15');assert.equal(root.querySelector('[role=dialog]'),null);}
 assert.equal(changes,0);dom.window.close();
});
test('presets handle leap years and January month boundaries',()=>{
 const {dom,exports}=fixture();const ranges=exports.dateRangePresets(new Date(2024,2,1));assert.equal(ranges[5].from,'2024-02-01');assert.equal(ranges[5].to,'2024-02-29');assert.equal(exports.dateRangePresets(new Date(2026,0,1))[5].from,'2025-12-01');dom.window.close();
});
test('calendar fits a right-side anchor and releases the offset on mobile resize',()=>{
 const {dom,root}=fixture();root.querySelector('[data-toggle]').click();
 const popup=root.querySelector('.popover');const anchor=root.querySelector('.anchor');
 anchor.getBoundingClientRect=()=>({left:535});popup.getBoundingClientRect=()=>({width:760});
 dom.window.innerWidth=920;dom.window.dispatchEvent(new dom.window.Event('resize'));
 assert.equal(popup.style.left,'-399px');
 dom.window.innerWidth=551;dom.window.dispatchEvent(new dom.window.Event('resize'));
 assert.equal(popup.style.left,'');dom.window.close();
});

test('rerender keeps styles connected while replacing results and event targets', () => {
 const {dom,exports}=fixture();const root=dom.window.document.createElement('section');dom.window.document.body.append(root);
 const styles='<style>.result{color:red}</style><link rel="stylesheet" href="/manager.css">';
 exports.renderManagerContent(root,styles+'<button>Old result</button>');
 const sheet=root.querySelector('link'),inline=root.querySelector('style'),old=root.querySelector('button');
 const observer=new dom.window.MutationObserver(()=>{});observer.observe(root,{childList:true});
 exports.renderManagerContent(root,styles+'<button>New result</button>');
 assert.equal(root.querySelector('link'),sheet);assert.equal(root.querySelector('style'),inline);
 assert.equal(root.querySelector('button').textContent,'New result');assert.equal(old.isConnected,false);
 assert.ok(observer.takeRecords().every(record=>![...record.removedNodes].includes(sheet)&&![...record.removedNodes].includes(inline)));
 observer.disconnect();dom.window.close();
});

test('a view stays hidden until the stylesheets it adds have loaded, and re-renders do not hide it again', () => {
 const {dom,exports}=fixture();const view=dom.window.document.createElement('section');dom.window.document.body.append(view);
 const event=name=>new dom.window.Event(name);
 const styles='<style>.result{color:red}</style><link rel="stylesheet" href="/manager.css"><link rel="stylesheet" href="/view.css">';
 exports.renderManagerContent(view,styles+'<p>Loading</p>');
 const [manager,own]=view.querySelectorAll('link');
 assert.equal(view.style.visibility,'hidden');
 manager.dispatchEvent(event('load'));
 assert.equal(view.style.visibility,'hidden');
 // Data arriving before the last stylesheet must not reveal the view.
 exports.renderManagerContent(view,styles+'<p>Orders</p>');
 assert.equal(view.style.visibility,'hidden');
 own.dispatchEvent(event('error'));
 assert.equal(view.style.visibility,'');
 exports.renderManagerContent(view,styles+'<p>Filtered orders</p>');
 assert.equal(view.style.visibility,'');
 assert.equal(view.querySelectorAll('link').length,2);

 // A stylesheet that is replaced before it loads no longer holds the view back.
 exports.renderManagerContent(view,'<link rel="stylesheet" href="/manager.css"><link rel="stylesheet" href="/view.css?v=2"><p>Orders</p>');
 assert.equal(view.style.visibility,'hidden');
 exports.renderManagerContent(view,'<link rel="stylesheet" href="/manager.css"><p>Orders</p>');
 assert.equal(view.style.visibility,'');

 // A shadow root hides its host, and inline styles alone never hide anything.
 const host=dom.window.document.createElement('div');dom.window.document.body.append(host);const shadow=host.attachShadow({mode:'open'});
 exports.renderManagerContent(shadow,'<link rel="stylesheet" href="/printing.css"><main>Jobs</main>');
 assert.equal(host.style.visibility,'hidden');
 shadow.querySelector('link').dispatchEvent(event('load'));
 assert.equal(host.style.visibility,'');
 const classic=dom.window.document.createElement('section');dom.window.document.body.append(classic);
 exports.renderManagerContent(classic,'<style>.result{color:red}</style><p>Classic</p>');
 assert.equal(classic.style.visibility,'');
 dom.window.close();
});

test('date ranges after the first are styled inline, so replacing one on every render does not hide it', () => {
 const {dom,element,root}=fixture();
 const next=()=>{const range=dom.window.document.createElement('ekom-date-range');range.setAttribute('from','2026-01-15');range.setAttribute('to','2026-01-25');dom.window.document.querySelector('main').append(range);return range;};
 // The first one loads the stylesheet through a link, and stays hidden until it has.
 const link=root.querySelector('link');
 assert.equal(link.getAttribute('href'),'/App_Plugins/Ekom/dist/date-range.css');
 assert.equal(element.style.visibility,'hidden');
 // Until the link has loaded there are no rules to reuse, and re-rendering keeps the same link.
 assert.ok(next().shadowRoot.querySelector('link'));
 root.querySelector('[data-toggle]').click();root.querySelector('[data-cancel]').click();
 assert.equal(root.querySelector('link'),link);
 Object.defineProperty(link,'sheet',{value:{cssRules:[{cssText:'.range { display: flex; }'},{cssText:'.label { color: red; }'}]}});
 link.dispatchEvent(new dom.window.Event('load'));
 assert.equal(element.style.visibility,'');
 for(const range of [next(),next()]){
  assert.equal(range.shadowRoot.querySelector('link'),null);
  assert.equal(range.shadowRoot.querySelector('style').textContent,'.range { display: flex; }\n.label { color: red; }');
  assert.equal(range.style.visibility,'');
  assert.ok(range.shadowRoot.querySelector('[data-toggle]'));
 }
 // Re-rendering the first one swaps its link for the inline styles without hiding it again.
 root.querySelector('[data-toggle]').click();
 assert.equal(root.querySelector('link'),null);assert.ok(root.querySelector('style'));assert.equal(element.style.visibility,'');
 dom.window.close();
});
