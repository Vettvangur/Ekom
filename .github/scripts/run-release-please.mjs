import { createRequire } from 'node:module';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { setTimeout as delay } from 'node:timers/promises';

const transientStatuses = new Set([429, 500, 502, 503, 504]);
const networkCodes = new Set(['ECONNRESET', 'ECONNREFUSED', 'ETIMEDOUT', 'EAI_AGAIN', 'ENETUNREACH', 'UND_ERR_CONNECT_TIMEOUT', 'UND_ERR_SOCKET']);

function errorChain(error, seen = new Set()) {
    if (!error || typeof error !== 'object' || seen.has(error) || seen.size >= 8) return [];
    seen.add(error);
    return [error, ...errorChain(error.cause, seen),
        ...(Array.isArray(error.errors) ? error.errors.flatMap(child => errorChain(child, seen)) : [])];
}

export function describeError(error, token = '') {
    const details = errorChain(error).map(item => {
        const status = item.status ?? item.response?.status;
        const requestId = item.response?.headers?.['x-github-request-id'];
        let request;
        if (item.request?.url) {
            try {
                const url = new URL(item.request.url);
                // Keep only the API endpoint, without credentials or query parameters.
                if (url.origin === 'https://api.github.com') request = `${item.request.method || 'GET'} ${url.pathname}`;
            } catch { /* Invalid diagnostic URLs must not hide the original error. */ }
        }
        return [item.name || 'Error', status == null ? item.code : undefined, status && `HTTP ${status}`,
            item.message, request, requestId && `GitHub request ${requestId}`].filter(Boolean).join(': ');
    });
    let message = details.length ? details.join(' -> ') : String(error || 'Unknown error');
    // Never dump request objects/headers: they can contain the release token.
    if (token) message = message.replaceAll(token, '[REDACTED]').replaceAll(encodeURIComponent(token), '[REDACTED]');
    return message.replace(/[\r\n]+/g, ' ').slice(0, 2000);
}

function canRetry(input, init) {
    const url = new URL(input instanceof Request ? input.url : String(input));
    const method = (init?.method ?? (input instanceof Request ? input.method : 'GET')).toUpperCase();
    if (url.origin !== 'https://api.github.com') return false;
    // Adding an existing label is safe to repeat, even if the first response was lost.
    // Never replay release creation, PR creation, GraphQL mutations or label deletion.
    return method === 'GET' || method === 'HEAD'
        || (method === 'POST' && /^\/repos\/[^/]+\/[^/]+\/issues\/\d+\/labels$/.test(url.pathname));
}

export function createReleaseFetch({ fetchFn = globalThis.fetch, sleep = delay, warn = console.warn, token = '' } = {}) {
    return async (input, init) => {
        const retryable = canRetry(input, init);
        for (let attempt = 1; ; attempt++) {
            let response;
            try {
                response = await fetchFn(input instanceof Request ? input.clone() : input, init);
            } catch (error) {
                const networkFailure = errorChain(error).some(item => networkCodes.has(item.code));
                if (!retryable || attempt >= 3 || !networkFailure) throw error;
                warn(`Release API transport failure; retry ${attempt}/2: ${describeError(error, token)}`);
                await sleep(attempt * 1000);
                continue;
            }
            if (!retryable || attempt >= 3 || !transientStatuses.has(response.status)) return response;
            const retryAfter = response.headers.get('retry-after');
            let wait = attempt * 1000;
            if (retryAfter != null) {
                const seconds = Number(retryAfter);
                wait = Number.isFinite(seconds) ? seconds * 1000 : Date.parse(retryAfter) - Date.now();
                // Do not retry earlier than GitHub asks, or hold a release job indefinitely.
                if (!Number.isFinite(wait) || wait > 30000) return response;
                wait = Math.max(0, wait);
            }
            warn(`Release API returned HTTP ${response.status}; retry ${attempt}/2 in ${wait}ms.`);
            await response.body?.cancel();
            await sleep(wait);
        }
    };
}

export async function runReleasePlease(main, options = {}) {
    try {
        await main(createReleaseFetch(options));
        return true;
    } catch (error) {
        // Upstream logs only err.message, which can be empty for nested transport/API errors.
        (options.report ?? console.error)(`release-please failed: ${describeError(error, options.token)}`);
        return false;
    }
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    const require = createRequire(import.meta.url);
    const { main } = require(resolve('.release-please-action/dist/index.js'));
    if (!await runReleasePlease(main, { token: process.env.INPUT_TOKEN })) process.exitCode = 1;
}
