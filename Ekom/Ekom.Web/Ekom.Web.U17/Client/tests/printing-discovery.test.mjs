import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';
import ts from 'typescript';

const roots = {
  packaged: '../../../Ekom.Web/App_Plugins/Ekom/Manager/',
};
const settle = () => new Promise(resolve => setImmediate(resolve));

for (const [name, root] of Object.entries(roots)) {
  const source = readFileSync(new URL(`${root}controllers/ekmManager.controller.js`, import.meta.url), 'utf8');
  const block = source.slice(source.indexOf('    $scope.printingEnabled = false;'), source.indexOf('      eventsService.on'));
  const code = ts.transpileModule(block, { compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 } }).outputText;
  function setup({ available = false, enabled = true, failure, discoveryFailure, importFailure, location = 'orders' } = {}) {
    let requests = 0;
    let imports = 0;
    const errors = [];
    const scope = { location, $evalAsync: fn => fn(), navigateTo: value => { scope.location = value; } };
    runInNewContext(code, {
      $scope: scope,
      resources: {
        ManagerCapabilities: () => discoveryFailure ? Promise.reject(discoveryFailure) : Promise.resolve({ data: { printingAvailable: available } }),
        PrintingCapabilities: () => { requests++; return failure ? Promise.reject(failure) : Promise.resolve({ data: { enabled } }); },
      },
      notificationsService: { error: (...args) => errors.push(args) },
      require: () => { imports++; if (importFailure) throw importFailure; return {}; },
    });
    return { scope, errors, get requests() { return requests; }, get imports() { return imports; } };
  }
  for (const available of [false, undefined, null]) test(`${name}: missing printer does not request endpoint or show error (${available})`, async () => {
    const h = setup({ available, location: 'printing' });
    await settle();
    assert.equal(h.requests, 0);
    assert.equal(h.imports, 0);
    assert.equal(h.errors.length, 0);
    assert.equal(h.scope.printingEnabled, false);
    assert.equal(h.scope.location, 'orders');
  });
  test(`${name}: enabled printer loads its view`, async () => {
    const h = setup({ available: true });
    await settle();
    assert.equal(h.requests, 1);
    assert.equal(h.imports, 1);
    assert.equal(h.scope.printingEnabled, true);
    assert.equal(h.errors.length, 0);
  });
  test(`${name}: disabled printer stays hidden`, async () => {
    const h = setup({ available: true, enabled: false, location: 'printing' });
    await settle();
    assert.equal(h.requests, 1);
    assert.equal(h.imports, 0);
    assert.equal(h.scope.printingEnabled, false);
    assert.equal(h.scope.location, 'orders');
    assert.equal(h.errors.length, 0);
  });
  for (const status of [401, 403, 404, 500]) test(`${name}: installed printer failure ${status} remains visible`, async () => {
    const h = setup({ available: true, failure: { status }, location: 'printing' });
    await settle();
    assert.equal(h.errors.length, 1);
    assert.equal(h.imports, 0);
    assert.equal(h.scope.printingEnabled, false);
    assert.equal(h.scope.location, 'orders');
  });
  for (const failure of ['discoveryFailure', 'importFailure']) test(`${name}: ${failure} is reported`, async () => {
    const h = setup({ available: true, [failure]: new Error('offline') });
    await settle();
    assert.equal(h.errors.length, 1);
    assert.equal(h.scope.printingEnabled, false);
  });
  test(`${name}: discovery uses the core endpoint without suppressing HTTP errors`, () => {
    const resource = readFileSync(new URL(`${root}resources/ekmManager.resources.js`, import.meta.url), 'utf8');
    let factory;
    const requests = [];
    runInNewContext(resource, {
      angular: { module: () => ({ factory: (_, args) => { factory = args.at(-1); } }) },
      Umbraco: { Sys: { ServerVariables: { ekom: { managerEndpoint: '/manager/', backofficeApiEndpoint: '/ekom/backoffice/' } } } },
    });
    const api = factory(request => { requests.push(request); return Promise.resolve(); });
    api.ManagerCapabilities();
    assert.equal(requests[0].url, '/ekom/backoffice/ManagerCapabilities');
    assert.equal(requests[0].method, 'GET');
    assert.equal(requests[0].umbIgnoreErrors, undefined);
  });
}

const conditionSource = readFileSync(new URL('../src/manager/printing-enabled.condition.ts', import.meta.url), 'utf8');
const conditionCode = ts.transpileModule(conditionSource, { compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 } }).outputText;
for (const available of [false, true]) test(`modern condition probes printer only when mapped (${available})`, async () => {
  const exports = {};
  const requests = [];
  runInNewContext(conditionCode, {
    exports,
    require: () => ({ UmbConditionBase: class {} }),
    fetch: async url => { requests.push(url); return { ok: true, json: async () => ({ printingAvailable: available, enabled: true }) }; },
  });
  const condition = new exports.default({}, {});
  await settle();
  assert.equal(condition.permitted, available);
  assert.deepEqual(requests, available ? ['/ekom/backoffice/ManagerCapabilities', '/ekom/printer/manager/capabilities'] : ['/ekom/backoffice/ManagerCapabilities']);
});
