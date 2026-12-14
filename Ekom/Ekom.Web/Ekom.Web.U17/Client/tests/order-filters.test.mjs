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
    customElements: { define() {} },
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

test('order search keeps focus and selection across loading and results unless focus moves away', async t => {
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
  view.api.searchOrders = async () => ({ orders: [], count: 0, totalPages: 0 });
  view.api.orderViewCounts = async () => [];
  root.append(view);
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
  await api.searchOrders(state.filters, 1, 20, ['states:Open;;', 'NeedsReview']);
  assert.deepEqual(calls.pop().parameters.views, ['states:Open;;', 'NeedsReview']);
  for (const { parameters } of calls) {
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

test('legacy gift card input trims state and reaches search and both export query strings', async () => {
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
    { path: () => '/orders' }, { on() {} }, events, state, {}, () => {}, {},
  );
  const filter = {};
  registrations['Ekom.Manager.Filter'](filter, events, state);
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
  api.getJson = async (url, parameters) => { calls.push(url + shared.buildQueryString(parameters)); return []; };
  const views = shared.orderViews.map(view => view.key).filter(key => key !== state.filters.orderStatus);

  await api.orderViewCounts(state.filters, views);
  await api.orderViewCounts(state.filters, []);

  assert.equal(calls.length, 1);
  const request = new URL(calls[0], 'https://example.test');
  assert.equal(request.pathname, '/ekom/manager/OrderViewCounts');
  assert.deepEqual(request.searchParams.getAll('views'), Array.from(views));
  assert.equal(request.searchParams.get('couponCode'), 'SPRING10');
  assert.equal(request.searchParams.get('store'), 'main');
  assert.equal(request.searchParams.has('orderStatus'), false);
});

test('the order status filter names what it lists and offers drafts, while payment and fulfillment keep Any', () => {
  const { shared } = createFixture();
  const labels = html => [...html.matchAll(/<option value="([^"]*)"[^>]*>([^<]*)<\/option>/g)].map(match => [match[1], match[2]]);

  const order = labels(shared.renderStatusFilterOptions(0, ['Draft', 'Open', 'Closed', 'Cancelled'], ''));
  // Without an order status the server lists Open and Closed: "Any" would be untrue.
  assert.deepEqual(order.slice(0, 2), [['', 'Open and closed'], ['Draft,Open,Closed,Cancelled', 'All']]);
  // Cancelled orders are left out by default, so they must stay selectable.
  assert.ok(order.some(([value, label]) => value === 'Cancelled' && label === 'Cancelled'));
  assert.ok(!order.some(([, label]) => label === 'Any'));
  assert.deepEqual(labels(shared.renderStatusFilterOptions(1, ['Pending', 'PartiallyPaid'], ''))
    , [['', 'Any'], ['Pending', 'Pending'], ['PartiallyPaid', 'Partially Paid']]);
  assert.match(shared.renderStatusFilterOptions(0, ['Draft'], 'Draft,Open,Closed,Cancelled'),
    /value="Draft,Open,Closed,Cancelled" selected/);
});

test('drafts have a view of their own, last, and All still leaves them out', () => {
  const { shared } = createFixture();
  const last = shared.orderViews.at(-1);
  assert.equal(last.key, 'states:Draft;;');
  assert.equal(last.label, 'Drafts');
  assert.equal(shared.orderViews[0].key, 'AllOrders');
  // The filter's "All" includes drafts; this view does not, so it is named differently.
  assert.equal(shared.orderViews[0].label, 'All orders');
});

test('cancelled orders have a view of their own, since All orders leaves them out', () => {
  const { shared, state } = createFixture();
  const cancelled = shared.orderViews.find(view => view.label === 'Cancelled');
  assert.equal(cancelled?.key, 'states:Cancelled;;');
  assert.ok(shared.orderViews.indexOf(cancelled) < shared.orderViews.length - 1);
  // The shared status filter names the same default for the order status, and keeps Any for the others.
  state.filters.orderStatus = 'AllOrders';
  const summaries = [...shared.renderStatusFilters().matchAll(/<summary>([^<]*)</g)].map(match => match[1]);
  assert.deepEqual(summaries, ['Open and closed', 'Any', 'Any']);
  assert.match(shared.renderStatusFilters(), /data-shared-status="0" value="Cancelled"/);
});
