import { readFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import ts from 'typescript';

const clientRoot = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const packageRoot = resolve(clientRoot, 'node_modules/@umbraco-cms/backoffice');
const backoffice = JSON.parse(readFileSync(resolve(packageRoot, 'package.json'), 'utf8'));

// Shared sources live under U17. Resolve every backoffice export against U19,
// otherwise TypeScript silently checks imports against U17's node_modules.
const paths = Object.fromEntries(Object.entries(backoffice.exports)
  .filter(([name, target]) => name.startsWith('./') && typeof target === 'string')
  .map(([name, target]) => [
    `@umbraco-cms/backoffice/${name.slice(2)}`,
    [resolve(packageRoot, target.replace(/\.js$/, '.d.ts'))],
  ]));

const configPath = resolve(clientRoot, 'tsconfig.json');
const config = ts.readConfigFile(configPath, ts.sys.readFile);
const parsed = ts.parseJsonConfigFileContent(config.config ?? {}, ts.sys, clientRoot, {
  baseUrl: clientRoot,
  paths,
  noEmit: true,
});
const program = ts.createProgram(parsed.fileNames, parsed.options);
const diagnostics = [
  ...(config.error ? [config.error] : []),
  ...parsed.errors,
  ...ts.getPreEmitDiagnostics(program),
];
if (diagnostics.length) {
  console.error(ts.formatDiagnosticsWithColorAndContext(diagnostics, {
    getCanonicalFileName: (name) => name,
    getCurrentDirectory: () => clientRoot,
    getNewLine: () => '\n',
  }));
  process.exitCode = 1;
} else {
  console.log(`Type-checked shared client against Umbraco ${backoffice.version}.`);
}
