import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';
import { JSDOM } from 'jsdom';
import ts from 'typescript';

function loadModule(relativePath, modules = {}, globals = {}) {
  const source = readFileSync(new URL(relativePath, import.meta.url), 'utf8');
  const compiled = ts.transpileModule(source, {
    compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.CommonJS },
  }).outputText;
  const exports = {};
  runInNewContext(compiled, {
    exports, URLSearchParams, location: { search: '', pathname: '/' },
    require: name => {
      assert.ok(modules[name], `Unexpected module: ${name}`);
      return modules[name];
    },
    HTMLElement: class { hasAttribute() { return false; } },
    customElements: { define() {} }, AbortController,
    ...globals,
  });
  return exports;
}

function loadOrdersView(globals = {}) {
  const shared = loadModule('../src/manager/manager-shared.ts');
  const { EkomOrdersSectionViewElement } = loadModule('../src/manager/orders-section-view.element.ts', {
    './manager-shared': shared,
    '@umbraco-cms/backoffice/element-api': { UmbElementMixin: Base => Base },
    '@umbraco-cms/backoffice/notification': { UMB_NOTIFICATION_CONTEXT: Symbol('notification') },
  }, globals);
  return { shared, EkomOrdersSectionViewElement };
}

function createFixture(globals = {}) {
  const { shared, EkomOrdersSectionViewElement } = loadOrdersView(globals);
  const element = new EkomOrdersSectionViewElement();
  const notifications = [];
  element.render = () => {};
  element.api.giftcardRecovery = async () => [];
  element.showNotification = (...args) => notifications.push(args);
  return { shared, state: shared.managerState, element, notifications };
}

function createSearchView(t) {
  const { window } = new JSDOM('<main></main><button>Outside</button>');
  t.after(() => window.close());
  const { document, customElements, HTMLElement, HTMLSelectElement } = window;
  const { shared, EkomOrdersSectionViewElement } = loadOrdersView({ window, document, HTMLElement, HTMLSelectElement });
  EkomOrdersSectionViewElement.prototype.connectedCallback = () => {};
  EkomOrdersSectionViewElement.prototype.disconnectedCallback = () => {};
  customElements.define('ekom-orders-section-view', EkomOrdersSectionViewElement);
  const root = document.querySelector('main').attachShadow({ mode: 'open' });
  const view = document.createElement('ekom-orders-section-view');
  shared.managerStyles = '';
  shared.managerState.filters.store = 'main';
  root.append(view);
  return { window, document, view, root };
}

test('order search keeps focus and selection across loading and results unless focus moves away', async t => {
  const { window, document, view, root } = createSearchView(t);
  view.api.searchOrders = async () => ({ orders: [], count: 0, totalPages: 0 });
  view.api.orderViewCounts = async () => [];
  view.render();

  const search = () => view.querySelector('[data-field="query"]');
  search().focus();
  search().value = '12345';
  search().dispatchEvent(new window.Event('input'));
  search().setSelectionRange(2, 2);
  const loading = view.loadOrders();
  assert.equal(root.activeElement, search());
  assert.equal(search().selectionStart, 2);

  search().value = '123456';
  search().dispatchEvent(new window.Event('input'));
  search().setSelectionRange(1, 4, 'backward');
  await loading;
  assert.equal(root.activeElement, search());
  assert.equal(search().value, '123456');
  assert.equal(search().selectionStart, 1);
  assert.equal(search().selectionEnd, 4);
  assert.equal(search().selectionDirection, 'backward');

  const next = view.loadOrders();
  document.querySelector('button').focus();
  await next;
  assert.equal(document.activeElement, document.querySelector('button'));
});

test('new input cancels obsolete searches and counts, and Enter runs a pending search once', async t => {
  const { window, view } = createSearchView(t);
  const pending = Promise.withResolvers();
  const calls = [];
  view.api.getJson = (url, params, signal) => {
    calls.push({ url, query: params.query, signal });
    if (calls.length === 1) return pending.promise;
    if (url.endsWith('OrderViewCounts')) return Promise.resolve([]);
    return Promise.resolve({ orders: [], count: 1, totalPages: 1 });
  };
  const input = value => {
    const field = view.querySelector('[data-field="query"]');
    field.value = value;
    field.dispatchEvent(new window.Event('input'));
    return field;
  };

  const original = view.loadOrders();
  input('IS');
  assert.equal(calls[0].signal.aborted, true);
  pending.resolve({ orders: [], count: 99, totalPages: 5 });
  await original;
  assert.equal(calls.length, 1);
  assert.equal(view.result.count, 0);

  input('IS-123').dispatchEvent(new window.KeyboardEvent('keydown', { key: 'Enter' }));
  assert.equal(calls.length, 2);
  assert.equal(calls[1].query, 'IS-123');
  assert.equal(view.searchTimer, 0);
  await new Promise(resolve => setImmediate(resolve));
  assert.equal(view.result.count, 1);
  assert.equal(calls[2].url, '/ekom/manager/OrderViewCounts');
  input('IS-1234');
  assert.equal(calls[2].signal.aborted, true);
});

test('the filter overlay includes shipping providers and escaped coupon and gift card inputs', () => {
  const { state, element } = createFixture();
  state.filters.couponCode = 'SPRING"<10>';
  state.filters.giftcardCode = '0012"<3456>';
  state.filters.shippingProvider = 'shipping-key';
  state.shippingFilterProviders = [{ key: 'shipping-key', title: 'Delivery <Express>' }];
  const html = element.renderFilterOverlay();

  assert.ok(html.includes('data-filter-field="shippingProvider"'));
  assert.ok(html.includes('value="">All shipping providers</option>'));
  assert.ok(html.includes('value="shipping-key" selected>Delivery &lt;Express&gt;</option>'));
  assert.ok(html.includes('data-filter-field="couponCode" value="SPRING&quot;&lt;10&gt;"'));
  assert.ok(html.includes('Exact order-level coupon code'));
  assert.ok(html.includes('Gift card number:'));
  assert.ok(html.includes('data-filter-field="giftcardCode" value="0012&quot;&lt;3456&gt;"'));
  assert.ok(html.includes('Full gift card number'));
});

test('applying the overlay captures filters and trims the full gift card number without changing the store', () => {
  const { state, element } = createFixture();
  state.filters.store = 'main';
  element.querySelectorAll = () => [
    { dataset: { filterField: 'couponCode' }, value: 'SPRING10' },
    { dataset: { filterField: 'giftcardCode' }, value: '  001234567890  ' },
    { dataset: { filterField: 'shippingProvider' }, value: 'shipping-key' },
  ];
  element.applyFilterOverlay();

  assert.equal(state.filters.couponCode, 'SPRING10');
  assert.equal(state.filters.giftcardCode, '001234567890');
  assert.equal(state.filters.shippingProvider, 'shipping-key');
  assert.equal(state.filters.store, 'main');
});

test('search and both export modes forward the same new filters', async () => {
  const { shared, state } = createFixture();
  state.filters.couponCode = 'SPRING10';
  state.filters.giftcardCode = '001234567890';
  state.filters.shippingProvider = 'shipping-key';
  state.filters.store = 'main';
  const api = new shared.EkomManagerApi();
  const calls = [];
  api.getJson = async (url, parameters) => { calls.push({ url, parameters }); return {}; };
  api.getBlob = async (url, parameters) => { calls.push({ url, parameters }); return {}; };

  await api.searchOrders(state.filters, 2);
  await api.exportOrders(state.filters, 50, false);
  await api.exportOrders(state.filters, 50, true);

  assert.equal(calls.length, 3);
  assert.equal('views' in calls[0].parameters, false, 'a search asks for view counts only when given views');
  await api.searchOrders(state.filters, 1, 20, ['Open', 'NeedsReview']);
  assert.deepEqual(calls.pop().parameters.views, ['states:Open;;', 'NeedsReview']);
  assert.equal(calls[0].parameters.statusCounts, true, 'a search asks for the counts of the column filters');
  for (const { parameters } of calls) {
    assert.equal(parameters.orderStatus, 'states:Open;;');
    assert.equal('paymentStatus' in parameters, false);
    assert.equal('fulfillmentStatus' in parameters, false);
    assert.equal(parameters.couponCode, 'SPRING10');
    assert.equal(parameters.giftcardCode, '001234567890');
    assert.equal(parameters.shippingProvider, 'shipping-key');
    assert.equal(parameters.store, 'main');
  }
  assert.equal(calls[1].parameters.includeOrderLines, false);
  assert.equal(calls[2].parameters.includeOrderLines, true);
});

test('the gift card filter defaults to empty and can be cleared with whitespace', () => {
  const { state, element } = createFixture();
  assert.equal(state.filters.giftcardCode, '');
  state.filters.giftcardCode = '001234567890';
  element.querySelectorAll = () => [{ dataset: { filterField: 'giftcardCode' }, value: '   ' }];
  element.applyFilterOverlay();
  assert.equal(state.filters.giftcardCode, '');
});

test('reservation actions require confirmation and refresh the order, logs and available actions', async () => {
  const confirmations = [];
  const { element } = createFixture({ window: { confirm: message => { confirmations.push(message); return true; } } });
  const key = 'ekom.release-checkout:token';
  element.selectedOrder = { uniqueId: 'order-id', orderStatus: 'WaitingForPayment' };
  element.orderActions = [{ key, label: 'Release checkout reservations', enabled: true, confirmMessage: 'Release all reservations?' }];
  const calls = [];
  element.api.executeOrderAction = async (orderId, actionKey) => {
    calls.push(['execute', orderId, actionKey]);
    return { blob: async () => ({ text: async () => '{"message":"Reservations released successfully."}' }), headers: { get: () => '' } };
  };
  element.api.orderInfo = async orderId => {
    calls.push(['order', orderId]);
    return { uniqueId: orderId, orderStatus: 'Incomplete' };
  };
  element.loadOrderLogs = async orderId => { calls.push(['logs', orderId]); };
  element.loadOrderActions = async orderId => { calls.push(['actions', orderId]); };

  await element.executeOrderAction(key);

  assert.deepEqual(confirmations, ['Release all reservations?']);
  assert.deepEqual(calls, [['execute', 'order-id', key], ['order', 'order-id'], ['logs', 'order-id'], ['actions', 'order-id']]);
  assert.equal(element.selectedOrder.orderStatus, 'Incomplete');
  assert.equal(element.executingActionKey, '');
});

test('declining a gift card release confirmation does not send the action', async () => {
  const { element } = createFixture({ window: { confirm: () => false } });
  const key = 'ekom.release-giftcards:token';
  element.selectedOrder = { uniqueId: 'order-id' };
  element.orderActions = [{ key, confirmMessage: 'Release the gift card reservation?' }];
  element.api.executeOrderAction = async () => assert.fail('Declined action must not execute');

  await element.executeOrderAction(key);

  assert.equal(element.executingActionKey, '');
});

function createLegacyDashboard(timeout = () => {}) {
  const registrations = {};
  const calls = [];
  const handlers = {};
  const angular = {
    module: () => ({
      directive: (name, factory) => { registrations[name] = factory; },
      factory: (name, dependencies) => { registrations[name] = dependencies.at(-1); },
      controller: (name, dependencies) => { registrations[name] = dependencies.at(-1); },
    }),
    noop() {},
    isDate: value => value instanceof Date,
    isString: value => typeof value === 'string',
    forEach: (object, callback) => Object.entries(object).forEach(([key, value]) => callback(value, key)),
    element: () => ({ ready() {} }),
  };
  const document = {
    body: { appendChild() {}, classList: { remove() {} } },
    createElement: () => ({}),
  };
  const base = '../../../Ekom.Web/App_Plugins/Ekom/Manager/';
  for (const file of [
    'services/ekmManager.state.js',
    'controllers/ekmFilter.controller.js',
    'controllers/ekmManager.controller.js',
    'resources/ekmManager.resources.js',
  ]) {
    runInNewContext(readFileSync(new URL(base + file, import.meta.url), 'utf8'), {
      angular,
      document,
      URL: { createObjectURL: () => 'blob:export' },
      Umbraco: { Sys: { ServerVariables: { ekom: { managerEndpoint: '/ekom/manager/', backofficeApiEndpoint: '/ekom/backoffice/' } } } },
    });
  }
  const state = registrations['Ekom.Manager.State']();
  assert.equal(state.getState().filters.giftcardCode, '');
  const resources = registrations['Ekom.Manager.Resources'](async request => {
    calls.push(request);
    if (request.url === '/ekom/backoffice/Config') return { data: {} };
    return { data: { count: 1, orders: [] } };
  });
  const events = {
    on: (name, callback) => { handlers[name] = callback; },
    emit: (name, args) => handlers[name](null, args),
  };
  const dashboard = { $on() {}, $evalAsync(callback) { callback(); } };
  registrations['Ekom.Manager.Dashboard'](
    dashboard, { error: () => assert.fail('Unexpected legacy request error') }, resources,
    { path: () => '/orders' }, { on() {} }, events, state, {}, timeout, { defer: () => Promise.withResolvers() },
  );
  const filter = {};
  registrations['Ekom.Manager.Filter'](filter, events, state);
  return { dashboard, filter, calls, state, base };
}

test('legacy order search cancels previous requests and runs the pending search once on Enter', async () => {
  const timers = new Set();
  const timeout = (fn, ms) => { assert.equal(ms, 300); timers.add(fn); return fn; };
  timeout.cancel = fn => timers.delete(fn);
  const { dashboard, calls } = createLegacyDashboard(timeout);
  const first = dashboard.GetData();
  const previous = calls.at(-1);
  let cancelled = false;
  previous.timeout.then(() => { cancelled = true; });
  dashboard.search();
  dashboard.search();
  assert.equal(timers.size, 1);
  dashboard.onSearchKeyDown({ key: 'Enter', preventDefault() {} });
  await first;
  assert.equal(cancelled, true);
  assert.equal(timers.size, 0);
  assert.equal(calls.filter(call => call.url.includes('SearchOrders')).length, 2);
});

test('legacy gift card input trims state and reaches search and both export query strings', async () => {
  const { dashboard, filter, calls, state, base } = createLegacyDashboard();
  filter.filters.giftcardCode = '  001234567890  ';
  filter.onGiftcardCodeChanged();
  assert.equal(state.getState().filters.giftcardCode, '001234567890');
  await dashboard.GetData();
  await dashboard.ExportCsv(null, false);
  await dashboard.ExportCsv(null, true);

  const configCalls = calls.filter(call => call.url === '/ekom/backoffice/Config');
  const orderCalls = calls.filter(call => call.url !== '/ekom/backoffice/Config' && call.url !== '/ekom/printer/manager/capabilities');
  assert.equal(configCalls.length, 1);
  assert.equal(orderCalls.length, 4);
  for (const call of orderCalls) {
    assert.equal(new URL(call.url, 'https://example.test').searchParams.get('giftcardCode'), '001234567890');
  }
  assert.equal(new URL(orderCalls[2].url, 'https://example.test').searchParams.get('includeOrderLines'), 'false');
  assert.equal(new URL(orderCalls[3].url, 'https://example.test').searchParams.get('includeOrderLines'), 'true');
  filter.filters.giftcardCode = '   ';
  filter.onGiftcardCodeChanged();
  assert.equal(state.getState().filters.giftcardCode, '');

  const html = readFileSync(new URL(base + 'views/overlays/ekmFilter.html', import.meta.url), 'utf8');
  assert.ok(html.includes('Gift card number:'));
  assert.ok(html.includes('ng-model="filters.giftcardCode"'));
  assert.ok(html.includes('ng-change="onGiftcardCodeChanged()"'));
});

test('changing stores reloads options and clears both provider filters, not the coupon', async () => {
  const { state, element } = createFixture();
  state.filters.store = 'other';
  state.filters.paymentProvider = 'old-payment';
  state.filters.shippingProvider = 'old-shipping';
  state.filters.couponCode = 'SPRING10';
  element.shippingProviders = [{ key: 'editing-provider', title: 'Order editor provider' }];
  element.api.paymentProviders = async store => {
    assert.equal(store, 'other');
    return [{ key: 'new-payment', title: 'Card' }];
  };
  element.api.shippingProviders = async store => {
    assert.equal(store, 'other');
    return [{ key: 'new-shipping', title: 'Delivery' }];
  };
  await element.loadFilterProviders(true);

  assert.equal(state.filters.paymentProvider, '');
  assert.equal(state.filters.shippingProvider, '');
  assert.equal(state.filters.couponCode, 'SPRING10');
  assert.equal(state.shippingFilterProviders[0].key, 'new-shipping');
  assert.equal(element.shippingProviders[0].key, 'editing-provider');
});

test('loading options preserves valid shipping selections and removes unavailable ones', async () => {
  const { state, element } = createFixture();
  state.filters.store = 'main';
  state.filters.shippingProvider = 'available';
  element.api.paymentProviders = async () => [];
  element.api.shippingProviders = async () => [{ key: 'available', title: 'Delivery' }];
  await element.loadFilterProviders();
  assert.equal(state.filters.shippingProvider, 'available');

  element.api.shippingProviders = async () => [];
  await element.loadFilterProviders();
  assert.equal(state.filters.shippingProvider, '');
});

test('without a selected store, provider filters and options are cleared without requests', async () => {
  const { state, element } = createFixture();
  state.filters.paymentProvider = 'old-payment';
  state.filters.shippingProvider = 'old-shipping';
  state.shippingFilterProviders = [{ key: 'old-shipping', title: 'Delivery' }];
  element.api.paymentProviders = async () => assert.fail('Unexpected provider request');
  element.api.shippingProviders = async () => assert.fail('Unexpected provider request');
  await element.loadFilterProviders();

  assert.equal(state.filters.paymentProvider, '');
  assert.equal(state.filters.shippingProvider, '');
  assert.equal(state.shippingFilterProviders.length, 0);
});

test('late provider responses from the previous store cannot replace current options', async () => {
  const { state, element } = createFixture();
  let resolveOld;
  const oldProviders = new Promise(resolve => { resolveOld = resolve; });
  element.api.paymentProviders = async () => [];
  element.api.shippingProviders = store => store === 'old'
    ? oldProviders
    : Promise.resolve([{ key: 'current', title: 'Current delivery' }]);
  state.filters.store = 'old';
  const oldRequest = element.loadFilterProviders();
  state.filters.store = 'new';
  await element.loadFilterProviders(true);
  resolveOld([{ key: 'obsolete', title: 'Previous delivery' }]);
  await oldRequest;

  assert.equal(state.shippingFilterProviders[0].key, 'current');
});

test('old options are removed and filter controls disabled while a new store loads', async () => {
  const { state, element } = createFixture();
  state.filters.store = 'new';
  state.shippingFilterProviders = [{ key: 'old-provider', title: 'Old delivery' }];
  let resolveProviders;
  element.api.paymentProviders = async () => [];
  element.api.shippingProviders = () => new Promise(resolve => { resolveProviders = resolve; });
  const pending = element.loadFilterProviders(true);

  assert.equal(state.shippingFilterProviders.length, 0);
  const html = element.renderFilterOverlay();
  assert.ok(!html.includes('old-provider'));
  assert.ok(html.includes('data-filter-field="shippingProvider" disabled'));
  assert.ok(html.includes('data-action="apply-filter" disabled'));
  resolveProviders([{ key: 'new-provider', title: 'New delivery' }]);
  await pending;
  assert.equal(element.filterProvidersLoading, false);
});

test('shipping option failure does not prevent loading orders during initialization', async () => {
  const { state, element, notifications } = createFixture();
  element.api.statusList = async () => [];
  element.api.stores = async () => [{ alias: 'main', title: 'Main store' }];
  element.api.paymentProviders = async () => [{ key: 'card', title: 'Card' }];
  element.api.shippingProviders = async () => { throw new Error('Unavailable'); };
  let ordersLoaded = false;
  element.loadOrders = async () => { ordersLoaded = true; };
  await element.initialize();

  assert.equal(ordersLoaded, true);
  assert.equal(state.paymentProviders[0].key, 'card');
  assert.equal(state.shippingFilterProviders.length, 0);
  assert.equal(notifications[0][0], 'warning');
});

test('shipping option failure during a store change still reloads the order list', async () => {
  const { state, element, notifications } = createFixture();
  state.filters.store = 'old';
  state.filters.shippingProvider = 'old-provider';
  element.api.paymentProviders = async () => [];
  element.api.shippingProviders = async () => { throw new Error('Unavailable'); };
  let loadedStore;
  element.loadOrders = async () => { loadedStore = state.filters.store; };
  await element.handleFieldChange({ currentTarget: { dataset: { field: 'store' }, value: 'new' } });

  assert.equal(loadedStore, 'new');
  assert.equal(state.filters.shippingProvider, '');
  assert.equal(state.shippingFilterProviders.length, 0);
  assert.equal(element.filterProvidersLoading, false);
  assert.equal(notifications.length, 1);
});

test('view counts are fetched in one request that repeats the views parameter', async () => {
  const { shared, state } = createFixture();
  state.filters.store = 'main';
  state.filters.couponCode = 'SPRING10';
  const api = new shared.EkomManagerApi();
  const calls = [];
  api.getJson = async (url, parameters) => { calls.push(url + shared.buildQueryString(parameters)); return [{ view: 'states:Draft;;', count: 3 }, { view: 'NeedsReview', count: 1 }]; };
  const views = shared.orderViews.map(view => view.key);

  const counts = await api.orderViewCounts(state.filters, views);
  await api.orderViewCounts(state.filters, []);

  assert.equal(calls.length, 1);
  const request = new URL(calls[0], 'https://example.test');
  assert.equal(request.pathname, '/ekom/manager/OrderViewCounts');
  assert.deepEqual(request.searchParams.getAll('views'), ['states:Open;;', 'NeedsReview', 'states:Closed;;', 'states:Cancelled;;', 'states:Draft;;']);
  // The counts come back under the keys of the views, not the filters the server counted them with.
  assert.deepEqual(Array.from(counts, item => [item.view, item.count]), [['Draft', 3], ['NeedsReview', 1]]);
  assert.equal(request.searchParams.get('couponCode'), 'SPRING10');
  assert.equal(request.searchParams.get('store'), 'main');
  assert.equal(request.searchParams.has('orderStatus'), false);
});

test('the views are Open, Needs review, Closed and Cancelled, with Drafts set apart, and Orders opens on Open', () => {
  const { shared, state, element } = createFixture();
  assert.deepEqual(Array.from(shared.orderViews, view => view.label), ['Open', 'Needs review', 'Closed', 'Cancelled', 'Drafts']);
  assert.deepEqual(Array.from(shared.orderViews.filter(view => view.separated), view => view.key), ['Draft']);
  assert.equal(state.filters.orderStatus, 'Open');

  element.viewCounts = { Open: 9, NeedsReview: 2, Closed: 4, Cancelled: 2, Draft: 3 };
  const dom = new JSDOM(element.renderOrderViews());
  const nav = dom.window.document.querySelector('nav');
  assert.deepEqual([...nav.querySelectorAll('button')].map(button => button.textContent), ['Open9', 'Needs review2', 'Closed4', 'Cancelled2', 'Drafts3']);
  assert.equal(nav.querySelector('[aria-pressed=true]').dataset.view, 'Open');
  assert.equal(nav.querySelector('.ekom-order-views-divider').nextElementSibling.dataset.view, 'Draft');
  dom.window.close();
});

test('each view, a search and a figure from Analytics send their own status filter', () => {
  const { shared, state } = createFixture();
  const filter = changes => shared.orderStatusFilter({ ...state.filters, ...changes });

  assert.equal(filter({}), 'states:Open;;');
  assert.equal(filter({ orderStatus: 'Draft' }), 'states:Draft;;');
  assert.equal(filter({ orderStatus: 'NeedsReview' }), 'NeedsReview');
  assert.equal(filter({ orderStatus: shared.salesOrderView }), 'states:Open,Closed;;');
  // The column filters narrow every view, the orders that need review included.
  assert.equal(filter({ orderStatus: 'Closed', paymentStatus: 'Paid,Authorized', fulfillmentStatus: 'Picking' }), 'states:Closed;Paid,Authorized;Picking');
  assert.equal(filter({ orderStatus: 'NeedsReview', paymentStatus: 'Paid' }), 'NeedsReview;Paid;');
  // A search looks in every status, whichever view is selected, and keeps the column filters.
  for (const orderStatus of ['Open', 'NeedsReview', 'Draft', shared.salesOrderView]) {
    assert.equal(filter({ orderStatus, query: 'soph', fulfillmentStatus: 'Picking' }), 'states:Draft,Open,Closed,Cancelled;;Picking');
  }
  assert.equal(filter({ query: '   ' }), 'states:Open;;', 'blank text is not a search');
});

test('a search selects no view and says what it searches, and going back to a view ends it', async () => {
  const { state, element } = createFixture();
  state.filters.store = 'main';
  state.filters.orderStatus = 'Closed';
  assert.equal(element.renderOrderScope(), '');

  state.filters.query = 'soph';
  assert.match(element.renderOrderViews(), /class="ekom-order-views is-searching"/);
  assert.doesNotMatch(element.renderOrderViews(), /aria-pressed="true"/);
  const scope = element.renderOrderScope();
  assert.match(scope, /Searching Open, Closed, Cancelled and Drafts\./);
  assert.match(scope, /data-action="select-order-view" data-view="Closed">Back to Closed</);

  const searches = [];
  element.api.searchOrders = async filters => { searches.push({ ...filters }); return { orders: [], count: 0, totalPages: 0, viewCounts: [] }; };
  await element.handleAction({ currentTarget: { dataset: { action: 'select-order-view', view: 'Closed' } } });
  assert.equal(state.filters.query, '');
  assert.equal(state.filters.orderStatus, 'Closed');
  assert.equal(searches.at(-1).query, '');
});

test('orders opened from Analytics list Open and Closed together until a view is picked', () => {
  const { shared, state, element } = createFixture();
  state.filters.orderStatus = shared.salesOrderView;
  assert.doesNotMatch(element.renderOrderViews(), /aria-pressed="true"/);
  assert.match(element.renderOrderScope(), /Showing Open and Closed orders\..*data-view="Open">Back to Open</);
});

test('the Payment and Fulfillment headers filter by status, with counts, and list only statuses that have orders', () => {
  const { state, element } = createFixture();
  state.filters.paymentStatus = 'Refunded';
  element.result = {
    orders: [{ uniqueId: 'a' }], count: 1, totalPages: 1,
    paymentCounts: [{ status: 'Paid', count: 5 }, { status: 'Authorized', count: 1 }, { status: 'PartiallyPaid', count: 1 }, { status: 'Refunded', count: 0 }, { status: 'Voided', count: 0 }],
    fulfillmentCounts: [{ status: 'Unfulfilled', count: 4 }, { status: 'Picking', count: 0 }],
  };
  const dom = new JSDOM(element.renderOrderTableHead() + '</div>');
  const options = column => [...dom.window.document.querySelectorAll(`[data-column-status="${column}"]`)]
    .map(input => [input.value, input.checked, input.closest('label').textContent]);

  // In the order of the statuses; a selected status stays listed when no order has it, so it can be unticked.
  assert.deepEqual(options('payment'), [['Authorized', false, 'Authorized1'], ['Paid', false, 'Paid5'], ['PartiallyPaid', false, 'Partially Paid1'], ['Refunded', true, 'Refunded0']]);
  assert.deepEqual(options('fulfillment'), [['Unfulfilled', false, 'Unfulfilled4']]);
  const [payment, fulfillment] = dom.window.document.querySelectorAll('[data-column-filter]');
  assert.equal(payment.querySelector('summary').getAttribute('aria-label'), 'Filter by payment status, 1 selected');
  assert.ok(payment.querySelector('[data-action="clear-column-filter"][data-column="payment"]'));
  assert.equal(fulfillment.querySelector('[data-action="clear-column-filter"]'), null);
  dom.window.close();

  // A server that does not count the statuses lists them all, without counts.
  element.result = { orders: [], count: 0, totalPages: 0 };
  assert.equal(element.renderColumnFilter('fulfillment').match(/data-column-status/g).length, 6);
  assert.doesNotMatch(element.renderColumnFilter('fulfillment'), /<small>/);
});

test('a column filter reloads the first page, stays open, and can be cleared from an empty list', async () => {
  const { state, element } = createFixture();
  state.filters.store = 'main';
  element.page = 3;
  const searches = [];
  element.api.searchOrders = async filters => { searches.push(filters.paymentStatus + '|' + filters.fulfillmentStatus); return { orders: [], count: 0, totalPages: 0, viewCounts: [] }; };

  element.openColumnFilter = 'payment';
  await element.setColumnFilter('payment', ['Paid', 'Authorized']);
  assert.equal(state.filters.paymentStatus, 'Paid,Authorized');
  assert.equal(element.page, 1);
  assert.match(element.renderColumnFilter('payment'), /data-column-filter="payment" open/);

  // The filters are in the table head, so an empty list keeps it while one of them is set.
  assert.match(element.renderOrderTable(), /data-column-filter="payment"[\s\S]*No orders match these filters/);
  await element.handleAction({ currentTarget: { dataset: { action: 'clear-column-filter', column: 'payment' } } });
  assert.equal(state.filters.paymentStatus, '');
  assert.doesNotMatch(element.renderOrderTable(), /data-column-filter/);

  state.filters.fulfillmentStatus = 'Picking';
  state.filters.query = 'soph';
  await element.handleAction({ currentTarget: { dataset: { action: 'clear-order-filters' } } });
  assert.deepEqual(searches, ['Paid,Authorized|', '|', '|']);
  assert.equal(state.filters.query, '');
  assert.equal(state.filters.orderStatus, 'Open', 'clearing the filters keeps the view');
});

test('the filter overlay has no status filters and the Filter button counts only its own fields', () => {
  const { state, element } = createFixture();
  Object.assign(state.filters, { orderStatus: 'Closed', paymentStatus: 'Paid', fulfillmentStatus: 'Picking,Picked', couponCode: 'SPRING10' });
  const html = element.renderFilterOverlay();
  assert.doesNotMatch(html, /data-status-dimension|<h3>Status<\/h3>|Analytics and Customers/);
  assert.equal(element.activeFilterCount(), 1);

  element.querySelectorAll = () => [{ dataset: { filterField: 'couponCode' }, value: '' }];
  element.applyFilterOverlay();
  assert.equal(state.filters.orderStatus, 'Closed');
  assert.equal(state.filters.paymentStatus, 'Paid');
  assert.equal(state.filters.fulfillmentStatus, 'Picking,Picked');
});

test('the Needs review view moves on to Open when its last order is resolved, not when a filter finds nothing', () => {
  const { state, element } = createFixture();
  state.filters.orderStatus = 'NeedsReview';
  assert.equal(element.leaveEmptyNeedsReview({ ...state.filters }, 2), false);
  assert.equal(element.leaveEmptyNeedsReview({ ...state.filters, paymentStatus: 'Paid' }, 0), false);
  assert.equal(element.leaveEmptyNeedsReview({ ...state.filters, query: 'soph' }, 0), false);
  assert.equal(state.filters.orderStatus, 'NeedsReview');
  assert.equal(element.leaveEmptyNeedsReview({ ...state.filters }, 0), true);
  assert.equal(state.filters.orderStatus, 'Open');
});

test('Analytics always reports on Open and Closed orders, whatever view Orders shows', async () => {
  const { shared, state } = createFixture();
  Object.assign(state.filters, { store: 'main', orderStatus: 'Cancelled', paymentStatus: 'Paid' });
  const api = new shared.EkomManagerApi();
  const sent = [];
  api.getJson = async (url, parameters) => { sent.push(parameters); return {}; };
  await api.charts(state.filters);
  await api.customerInsights(state.filters);
  await api.mostSoldProducts(state.filters, 1);
  assert.deepEqual(sent.map(parameters => parameters.orderStatus), ['AllOrders', 'AllOrders', 'AllOrders']);
  assert.ok(sent.every(parameters => !('paymentStatus' in parameters)));
});
