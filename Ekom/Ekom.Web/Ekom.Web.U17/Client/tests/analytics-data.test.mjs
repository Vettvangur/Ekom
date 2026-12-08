import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import test from 'node:test';
import {runInNewContext} from 'node:vm';
import ts from 'typescript';
function module(name, globals = {}) {
 const exports = {};
 runInNewContext(ts.transpileModule(readFileSync(new URL(`../src/manager/${name}.ts`, import.meta.url),'utf8'), {compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText,{exports,...globals});
 return exports;
}
const data = module('analytics-data');
function chart(start, amounts, orders) {
 const points = values => values.map((y,i)=>({x:new Date(Date.parse(start)+i*86400000).toISOString().slice(0,10),y}));
 return {revenueChart:{points:points(amounts)},ordersChart:{points:points(orders)},avarageChart:{points:[]}};
}
test('comparison and presets cross leap day and year boundaries',()=>{
 assert.equal(data.previousPeriod('2024-03-01','2024-03-02').dateFrom,'2023-03-01');
 assert.equal(data.previousPeriod('2024-01-01','2024-01-07').dateTo,'2023-01-07');
 assert.equal(data.presetRange('7',new Date(2026,0,3)).dateFrom,'2025-12-28');
 assert.equal(data.presetRange('year',new Date(2026,10,8)).dateFrom,'2026-01-01');
});
test('calendar groups are clipped and averages are weighted by orders',()=>{
 const current=chart('2026-01-31',[100,900,0],[1,3,0]);
 const previous=chart('2025-01-31',[10,20,0],[1,1,0]);
 const months=data.groupAnalytics(current,previous,'month');
 assert.equal(months.length,2);
 assert.equal(months[1].end,'2026-02-02');
 assert.equal(months[1].average,300);
 assert.equal(months[1].previousStart,'2025-02-01');
 assert.equal(data.analyticsSummary(current).average,250);
 const weeks=data.groupAnalytics(current,previous,'week');
 assert.equal(weeks[0].end,'2026-02-01');
 assert.equal(weeks[1].average,null);
});
function view(globals = {}) {
 const shared=module('manager-shared');
 shared.renderManagerContent=(root,html)=>{root.innerHTML=html;};
 const exports=module('analytics-section-view.element',{
 require:name=>name==='./manager-shared'?shared:name==='./analytics-data'?data:{UmbElementMixin:Base=>Base},
 HTMLElement:class {hasAttribute(){return true;} dispatchEvent(event){this.event=event;}},
 customElements:{define(){}},AbortController,CustomEvent:class {constructor(type,options){this.type=type;this.detail=options.detail;}},...globals
 });
 const instance=new exports.EkomAnalyticsSectionViewElement();
 instance.querySelector=()=>null;instance.render=()=>{};instance.compare=false;
 shared.managerState.filters.store='main';
 return {instance,shared};
}
test('late chart response cannot overwrite the latest filters or loading state',async()=>{
 const {instance,shared}=view();const pending=[];
 instance.api.charts=(filters,signal)=>new Promise(resolve=>pending.push({resolve,signal}));
 const old=instance.loadCharts();shared.managerState.filters.store='other';const latest=instance.loadCharts();
 assert.equal(pending[0].signal.aborted,true);
 const latestData=chart('2026-01-01',[22],[2]);pending[1].resolve(latestData);await latest;
 pending[0].resolve(chart('2026-01-01',[99],[9]));await old;
 assert.equal(instance.chartData,latestData);assert.equal(instance.chartFilters.store,'other');assert.equal(instance.loading,false);
});
test('product queries are on demand and late failures do not replace current results',async()=>{
 const {instance}=view();let calls=0;instance.loadCharts=async()=>{};instance.loadCustomerInsights=async()=>{};
 instance.api.mostSoldProducts=()=>{calls++;};await instance.loadAnalytics();assert.equal(calls,0);
 const pending=[];instance.api.mostSoldProducts=()=>new Promise((resolve,reject)=>pending.push({resolve,reject}));
 const old=instance.loadMostSoldProducts(),latest=instance.loadMostSoldProducts();
 pending[1].resolve({products:[{title:'latest'}],page:1});await latest;
 pending[0].reject(new Error('old error'));await old;
 assert.equal(instance.mostSoldProducts.products[0].title,'latest');assert.equal(instance.productError,'');
});
test('customer insights load beside the charts and never hold them back',async()=>{
 const {instance}=view();const insights=[];let renders=0;instance.render=()=>renders++;
 const slot={innerHTML:''};instance.querySelector=selector=>selector==='[data-customer-insights]'?slot:null;
 const shown=chart('2026-01-01',[5],[1]);instance.api.charts=async()=>shown;
 instance.api.customerInsights=(filters,signal)=>new Promise((resolve,reject)=>insights.push({resolve,reject,signal}));
 const loading=instance.loadAnalytics();await instance.loadCharts();
 assert.equal(instance.chartData,shown);assert.equal(instance.loading,false,'the charts are shown while the insights are still calculating');
 assert.equal(instance.loadingCustomerInsights,true);assert.ok(slot.innerHTML.includes('Calculating customer insights'));
 const painted=renders;insights[0].reject(new Error('Timed out'));await loading;
 assert.equal(instance.chartData,shown,'a failed insights request leaves the charts alone');assert.equal(instance.error,'');
 assert.equal(renders,painted,'only the insights are redrawn');
 assert.ok(slot.innerHTML.includes('Unable to load customer insights.'));assert.ok(slot.innerHTML.includes('data-insights-retry'));
 const old=instance.loadCustomerInsights(),latest=instance.loadCustomerInsights();
 assert.equal(insights[1].signal.aborted,true);
 const data={uniqueCustomers:7,newCustomers:1,returningCustomers:6,returningCustomerRate:85.7,firstOrders:1,repeatOrders:6,firstOrderAmount:1,repeatOrderAmount:6,missingIdentifiers:0,identityField:'CustomerEmail',orderTimes:[]};
 insights[2].resolve(data);await latest;insights[1].resolve({...data,uniqueCustomers:99});await old;
 assert.equal(instance.customerInsights,data);assert.equal(instance.loadingCustomerInsights,false);
 assert.ok(slot.innerHTML.includes('Unique purchasing customers'));
});
test('polling refreshes the charts and never asks for customer insights or most-sold products',async()=>{
 const {instance}=view({document:{hidden:false,activeElement:null}});
 instance.contains=()=>false;instance.loading=false;instance.pollingSeconds=5;instance.productsVisible=true;instance.compare=true;
 const products={products:[{title:'shown'}],page:1};instance.mostSoldProducts=products;instance.productError='kept';
 let chartCalls=0,productCalls=0,renders=0;instance.render=()=>renders++;
 const fresh=chart('2026-01-01',[5],[1]);
 instance.api.charts=async()=>{chartCalls++;return fresh;};
 instance.api.mostSoldProducts=async()=>{productCalls++;return {products:[{title:'polled'}],page:1};};
 instance.api.customerInsights=async()=>{productCalls++;};
 await instance.pollAnalytics();
 assert.equal(chartCalls,2,'current and comparison period');assert.equal(productCalls,0);
 assert.equal(instance.chartData,fresh);assert.equal(renders,1);
 assert.equal(instance.mostSoldProducts,products);assert.equal(instance.productError,'kept');
 instance.loadingMostSoldProducts=true;await instance.pollAnalytics();
 assert.equal(chartCalls,3,'a product request in flight does not hold the charts back, and the comparison period is reused');
 assert.equal(productCalls,0);assert.equal(instance.previousData,fresh);
 instance.previousLoadedAt=0;await instance.pollAnalytics();
 assert.equal(chartCalls,5,'the comparison period is refreshed once it is a minute old');
});
test('polling skips the chart queries while the change marker is the same',async()=>{
 const {instance}=view({document:{hidden:false,activeElement:null}});
 instance.contains=()=>false;instance.loading=false;instance.pollingSeconds=5;instance.compare=false;
 let marker='a',chartCalls=0,markerCalls=0;
 instance.api.orderChangeMarker=async()=>{markerCalls++;return marker;};
 instance.api.charts=async()=>{chartCalls++;return chart('2026-01-01',[chartCalls],[1]);};
 await instance.pollAnalytics();assert.equal(chartCalls,1,'the first poll has nothing to compare with');
 await instance.pollAnalytics();await instance.pollAnalytics();
 assert.equal(chartCalls,1);assert.equal(markerCalls,3);
 marker='b';await instance.pollAnalytics();assert.equal(chartCalls,2,'an order changed');
 instance.error='failed';await instance.pollAnalytics();assert.equal(chartCalls,3,'an error on screen is always retried');
 instance.api.orderChangeMarker=async()=>{throw new Error('unavailable');};
 await instance.pollAnalytics();assert.equal(chartCalls,4,'without a marker every poll refreshes');
});
test('drill through uses the selected bucket and clears hidden order filters',()=>{
 const {instance,shared}=view();instance.chartFilters={...shared.managerState.filters,store:'main',query:'hidden',productSku:'old'};
 instance.chartData=chart('2026-01-31',[100,900,0],[1,3,0]);instance.grouping='month';instance.openOrders(1);
 assert.equal(instance.event.type,'analytics-open-orders');assert.equal(instance.event.detail.dateFrom,'2026-02-01');
 assert.equal(instance.event.detail.dateTo,'2026-02-02');assert.equal(instance.event.detail.store,'main');
 assert.equal(instance.event.detail.query,'');assert.equal(instance.event.detail.productSku,'');
});

test('customer insight cards and time charts include zero buckets and accessible count tooltips', () => {
 const {instance}=view();
 instance.chartData=chart('2026-01-05',[350],[3]);
 instance.customerInsights={uniqueCustomers:2,newCustomers:1,returningCustomers:2,returningCustomerRate:100,firstOrders:1,repeatOrders:2,firstOrderAmount:100,repeatOrderAmount:250,missingIdentifiers:1,identityField:'CustomerEmail',orderTimes:[{weekday:0,hour:10,orders:3}]};
 instance.hasAttribute=()=>false;
 const html=instance.renderCustomerInsights();
 assert.ok(html.includes('Unique purchasing customers'));
 assert.ok(html.includes('100%'));
 assert.ok(!html.includes('Based on qualifying purchase orders'));
 assert.ok(!html.includes('qualifying orders have no customer identifier'));
 assert.ok(html.includes('data-tooltip="Monday: 3 orders"'));
 assert.ok(html.includes('data-tooltip="10:00: 3 orders"'));
 assert.ok(html.includes('Monday'));assert.ok(html.includes('Sunday'));
 assert.ok(html.includes('00:00'));assert.ok(html.includes('23:00'));
 assert.equal((html.match(/class="analytics-time-row"/g)||[]).length,7);
 assert.equal((html.match(/class="analytics-hour-column"/g)||[]).length,24);
 assert.ok(html.includes('aria-label="10:00: 3 orders"'));
 instance.hasAttribute=()=>true;
 assert.equal((instance.renderCustomerInsights().match(/class="analytics-time-row"/g)||[]).length,31);
 instance.hasAttribute=()=>false;
 instance.customerInsights.returningCustomerRate=null;
 instance.customerInsights.uniqueCustomers=0;
 assert.ok(instance.renderCustomerInsights().includes('<strong>—</strong>'));
});

test('date presets recognize shared ranges and preserve explicit choices when ranges overlap', () => {
 const now=new Date(2026,0,1);
 assert.equal(data.matchingPreset('2026-01-01','2026-01-01',undefined,now),'today');
 assert.equal(data.matchingPreset('2026-01-01','2026-01-01','year',now),'year');
 assert.equal(data.matchingPreset('2026-01-01','2026-01-01','month',now),'month');
 assert.equal(data.matchingPreset('2026-01-01','2026-01-01','',now),'');
 assert.equal(data.matchingPreset('2025-12-02','2026-01-01','year',now),'');
 const later=new Date(2026,10,9);
 for (const preset of ['today','7','30','month','year']) {
  const range=data.presetRange(preset,later);
  assert.equal(data.matchingPreset(range.dateFrom,range.dateTo,undefined,later),preset);
 }
});

test('rendered preset selection survives rerenders and follows changed shared dates', () => {
 const {instance,shared}=view();
 instance.bindEvents=()=>{};instance.renderCharts=()=>{};
 const render=Object.getPrototypeOf(instance).render.bind(instance);
 for (const preset of ['year','today','7','30','month']) {
  Object.assign(shared.managerState.filters,data.presetRange(preset));
  instance.datePreset=preset;
  render();render();
  assert.ok(instance.innerHTML.includes(`<option value="${preset}" selected>`));
 }
 Object.assign(shared.managerState.filters,{dateFrom:'2020-02-03',dateTo:'2020-02-05'});
 render();
 assert.doesNotMatch(instance.innerHTML,/<option value="(?:today|7|30|month|year)" selected>/);
});

test('year to date compares the screenshot date with the same date last year', () => {
 const range=data.previousPeriod('2026-01-01','2026-12-04');
 assert.equal(range.dateFrom,'2025-01-01');
 assert.equal(range.dateTo,'2025-12-04');
 const [bucket]=data.groupAnalytics(chart('2026-10-26',[100],[1]),chart('2025-10-26',[40],[2]),'day');
 assert.equal(bucket.previousStart,'2025-10-26');
 assert.equal(bucket.previousAmount,40);
 assert.equal(bucket.previousOrders,2);
});

test('daily comparisons stay aligned after leap days in either year', () => {
 const current=chart('2025-02-28',[1,2],[1,1]);
 const previous=chart('2024-02-28',[10,20,30],[1,2,3]);
 const buckets=data.groupAnalytics(current,previous,'day');
 assert.equal(buckets[1].previousStart,'2024-03-01');
 assert.equal(buckets[1].previousAmount,30);
 // Use the matching prior year, including the February 29 fallback.
 const prior=chart('2023-02-28',[40,50],[4,5]);
 const leap=data.groupAnalytics(previous,prior,'day');
 assert.equal(leap[1].previousStart,'2023-02-28');
 assert.equal(leap[1].previousAmount,40);
 assert.equal(leap[2].previousStart,'2023-03-01');
 assert.equal(leap[2].previousAmount,50);
});

test('grouped comparisons sum the matching date range without duplicating February 28', () => {
 const current=chart('2024-02-28',[100,200,300],[1,2,3]);
 const previous=chart('2023-02-28',[10,20],[1,2]);
 const months=data.groupAnalytics(current,previous,'month');
 assert.equal(months[0].previousAmount,10);
 assert.equal(months[1].previousAmount,20);
 const [week]=data.groupAnalytics(current,previous,'week');
 assert.equal(week.previousStart,'2023-02-28');
 assert.equal(week.previousEnd,'2023-03-01');
 assert.equal(week.previousAmount,30);
 assert.equal(week.previousAverage,10);
});
