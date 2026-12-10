import { test } from 'node:test';
import { createRequire } from 'node:module';
import { resolve } from 'node:path';
import assert from 'node:assert/strict';
import { createReleaseFetch, describeError, runReleasePlease } from './run-release-please.mjs';

const labels = 'https://api.github.com/repos/Vettvangur/Ekom/issues/1332/labels';
const labelOptions = { method: 'POST', body: JSON.stringify({ labels: ['autorelease: tagged'] }) };

function fixture(results) {
    const calls = [];
    const waits = [];
    const warnings = [];
    const fetch = createReleaseFetch({
        fetchFn: async (...args) => {
            calls.push(args);
            const result = results.shift();
            if (result instanceof Error) throw result;
            assert.ok(result, 'Unexpected extra request');
            return result;
        },
        sleep: async milliseconds => waits.push(milliseconds),
        warn: message => warnings.push(message),
    });
    return { fetch, calls, waits, warnings };
}

const ok = () => new Response('[]', { status: 200 });
const disconnected = () => new AggregateError([Object.assign(new Error('connection reset'), { code: 'ECONNRESET' })]);

test('retries a lost label response without changing the payload', async () => {
    const f = fixture([disconnected(), ok()]);
    assert.equal((await f.fetch(labels, labelOptions)).status, 200);
    assert.equal(f.calls.length, 2);
    assert.deepEqual(f.calls[0], f.calls[1]);
    assert.deepEqual(f.waits, [1000]);
    assert.match(f.warnings[0], /AggregateError.*ECONNRESET/);
});

test('retries an empty transient GitHub response and respects Retry-After', async () => {
    const f = fixture([new Response('', { status: 503, headers: { 'retry-after': '2' } }), ok()]);
    assert.equal((await f.fetch(labels, labelOptions)).status, 200);
    assert.deepEqual(f.waits, [2000]);
});

test('bounds transient HTTP retries and returns the final failure to release-please', async () => {
    const f = fixture(Array.from({ length: 3 }, () => new Response('', { status: 502 })));
    assert.equal((await f.fetch(labels, labelOptions)).status, 502);
    assert.equal(f.calls.length, 3);
    assert.deepEqual(f.waits, [1000, 2000]);
});

test('bounds transport retries and propagates the final exception', async () => {
    const failures = [disconnected(), disconnected(), disconnected()];
    const last = failures[2];
    const f = fixture(failures);
    await assert.rejects(f.fetch(labels, labelOptions), error => error === last);
    assert.equal(f.calls.length, 3);
});

test('does not retry permanent API errors or an excessive Retry-After', async () => {
    for (const response of [new Response('', { status: 401 }), new Response('', { status: 403 }),
        new Response('', { status: 422 }), new Response('', { status: 429, headers: { 'retry-after': '120' } })]) {
        const f = fixture([response]);
        assert.equal(await f.fetch(labels, labelOptions), response);
        assert.equal(f.calls.length, 1);
        assert.deepEqual(f.waits, []);
    }
});

test('never blindly retries release creation, PR creation, GraphQL or label deletion', async () => {
    for (const [url, method] of [
        ['https://api.github.com/repos/Vettvangur/Ekom/releases', 'POST'],
        ['https://api.github.com/repos/Vettvangur/Ekom/pulls', 'POST'],
        ['https://api.github.com/graphql', 'POST'],
        [labels + '/autorelease%3A%20pending', 'DELETE'],
        ['https://other.example/repos/Vettvangur/Ekom/issues/1332/labels', 'POST'],
    ]) {
        const f = fixture([disconnected()]);
        await assert.rejects(f.fetch(url, { method }), AggregateError);
        assert.equal(f.calls.length, 1);
    }
});

test('safe GET retries work for Request inputs too', async () => {
    const f = fixture([new Response('', { status: 500 }), ok()]);
    assert.equal((await f.fetch(new Request('https://api.github.com/repos/Vettvangur/Ekom'))).status, 200);
    assert.equal(f.calls.length, 2);
});

test('does not retry programming or cancellation errors', async () => {
    for (const error of [new TypeError('bad input'), new DOMException('aborted', 'AbortError')]) {
        const f = fixture([error]);
        await assert.rejects(f.fetch(labels, labelOptions), actual => actual === error);
        assert.equal(f.calls.length, 1);
    }
});

test('reports empty error messages with status and nested network causes without exposing credentials', () => {
    const error = Object.assign(new Error(''), { name: 'GitHubAPIError', status: 503, cause: disconnected() });
    error.request = { method: 'POST', url: labels + '?token=secret-query', headers: { authorization: 'secret-header' } };
    const description = describeError(error);
    assert.match(description, /GitHubAPIError: HTTP 503/);
    assert.match(description, /ECONNRESET: connection reset/);
    assert.doesNotMatch(description, /secret-header|secret-query/);
    assert.match(description, /POST \/repos\/Vettvangur\/Ekom\/issues\/1332\/labels/);
    assert.equal(describeError(new Error('token=a+b and a%2Bb'), 'a+b'), 'Error: token=[REDACTED] and [REDACTED]');
});

test('cyclic causes do not break diagnostics', () => {
    const error = new Error('cycle');
    error.cause = error;
    assert.equal(describeError(error), 'Error: cycle');
});

test('runner preserves failure and reports detail instead of marking the job successful', async () => {
    const reports = [];
    const success = await runReleasePlease(async () => { throw Object.assign(new Error(''), { status: 503 }); },
        { report: message => reports.push(message) });
    assert.equal(success, false);
    assert.match(reports[0], /release-please failed: Error: HTTP 503/);
});

test('runner supplies its fetch override and invokes release-please only once', async () => {
    let calls = 0;
    assert.equal(await runReleasePlease(async fetch => {
        calls++;
        assert.equal(typeof fetch, 'function');
    }), true);
    assert.equal(calls, 1);
});

// Exercises the exact upstream bundle without allowing any real network or release writes.
test('pinned upstream action passes API requests through the runner and preserves an empty-message error',
    { skip: !process.env.RELEASE_PLEASE_BUNDLE }, async () => {
        const require = createRequire(import.meta.url);
        const { main } = require(resolve(process.env.RELEASE_PLEASE_BUNDLE));
        const inputs = { INPUT_TOKEN: 'local-test-token', 'INPUT_TARGET-BRANCH': 'Ekom', GITHUB_REPOSITORY: 'Vettvangur/Ekom' };
        const previous = Object.fromEntries(Object.keys(inputs).map(key => [key, process.env[key]]));
        Object.assign(process.env, inputs);
        const calls = [];
        const reports = [];
        try {
            const result = await runReleasePlease(main, {
                token: inputs.INPUT_TOKEN,
                report: message => reports.push(message),
                fetchFn: async (url, init) => {
                    calls.push({ url, method: init?.method ?? 'GET' });
                    return new Response('', { status: 403 });
                },
            });
            assert.equal(result, false);
            assert.equal(calls.length, 2); // Config and manifest are fetched in parallel.
            assert.ok(calls.every(call => call.method === 'GET'));
            assert.match(reports[0], /HTTP 403/);
            assert.doesNotMatch(reports[0], /local-test-token/);
        } finally {
            for (const [key, value] of Object.entries(previous)) {
                if (value === undefined) delete process.env[key];
                else process.env[key] = value;
            }
        }
    });
