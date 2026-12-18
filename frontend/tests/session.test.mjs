import test from 'node:test';
import assert from 'node:assert/strict';
import { ApiClient, ApiError } from '../src/api/session.ts';

const user = {
    id: 1,
    name: 'Test',
    email: 'test@example.test',
    role: 'caregiver',
    shelterId: null,
    twoFactorEnabled: false,
};
const start = Date.parse('2030-01-01T00:00:00Z');
test('default native fetch retains the global receiver required by browsers', async (context) => {
    context.mock.method(globalThis, 'fetch', async function (url) {
        assert.equal(this, globalThis);
        return Response.json(String(url).endsWith('/login') ? tokens() : user);
    });
    const api = new ApiClient('http://api.test');
    await login(api);
    assert.deepEqual(api.getUser(), user);
});
function tokens(index = 1) {
    return {
        accessToken: `access-${index}`,
        refreshToken: `refresh-${index}`,
        expiresAt: new Date(start + index * 900000).toISOString(),
        refreshTokenExpiresAt: new Date(start + 604800000).toISOString(),
    };
}
function deferred() {
    let resolve;
    const promise = new Promise((done) => {
        resolve = done;
    });
    return { promise, resolve };
}
function harness(handler = () => Response.json({ ok: true })) {
    let time = start;
    let refreshes = 0;
    const calls = [];
    const api = new ApiClient(
        'http://api.test',
        async (url, init) => {
            const path = new URL(url).pathname;
            calls.push({ path, init });
            if (path === '/api/auth/login') return Response.json(tokens());
            if (path === '/api/auth/me') return Response.json(user);
            if (path === '/api/auth/refresh') refreshes++;
            return handler(path, init, refreshes);
        },
        () => time,
    );
    return {
        api,
        calls,
        advance: (delta) => {
            time += delta;
        },
        count: () => refreshes,
    };
}
async function login(api) {
    await api.login({ email: user.email, password: 'local-test-password' });
}

test('eight concurrent expired requests share one refresh and all use the rotated access', async () => {
    const gate = deferred();
    const h = harness(async (path, init) => {
        if (path === '/api/auth/refresh') {
            await gate.promise;
            return Response.json(tokens(2));
        }
        assert.equal(init.headers.get('Authorization'), 'Bearer access-2');
        return Response.json({ ok: true });
    });
    await login(h.api);
    h.advance(900000);
    const pending = Array.from({ length: 8 }, () =>
        h.api.request('/api/items'),
    );
    gate.resolve();
    assert.equal((await Promise.all(pending)).length, 8);
    assert.equal(h.count(), 1);
    const sent = h.calls.find((call) => call.path === '/api/auth/refresh');
    assert.deepEqual(JSON.parse(sent.init.body), { refreshToken: 'refresh-1' });
});

test('a late 401 from an old access token retries using the existing rotation', async () => {
    const gate = deferred();
    let oldRequests = 0;
    const h = harness(async (path, init) => {
        if (path === '/api/auth/refresh') return Response.json(tokens(2));
        if (init.headers.get('Authorization') === 'Bearer access-1') {
            oldRequests++;
            if (oldRequests === 2) await gate.promise;
            return Response.json({}, { status: 401 });
        }
        gate.resolve();
        return Response.json({ ok: true });
    });
    await login(h.api);
    await Promise.all([
        h.api.request('/api/items'),
        h.api.request('/api/items'),
    ]);
    assert.equal(h.count(), 1);
});

test('a failed refresh clears memory and never retries a protected request in a loop', async () => {
    const h = harness(() =>
        Response.json({ detail: 'Sesija atšaukta.' }, { status: 401 }),
    );
    await login(h.api);
    h.advance(900000);
    await assert.rejects(h.api.request('/api/items'), ApiError);
    assert.equal(h.api.getUser(), null);
    assert.equal(h.count(), 1);
    assert.equal(
        h.calls.filter((call) => call.path === '/api/items').length,
        0,
    );
});

test('a second 401 stops after one refresh and one retry', async () => {
    const h = harness((path) =>
        path === '/api/auth/refresh'
            ? Response.json(tokens(2))
            : Response.json({}, { status: 401 }),
    );
    await login(h.api);
    await assert.rejects(h.api.request('/api/items'), ApiError);
    assert.equal(h.count(), 1);
    assert.equal(
        h.calls.filter((call) => call.path === '/api/items').length,
        2,
    );
    assert.equal(h.api.getUser(), null);
});

test('clearing a session during refresh cannot resurrect it when the response arrives', async () => {
    const gate = deferred();
    const h = harness(async () => {
        await gate.promise;
        return Response.json(tokens(2));
    });
    await login(h.api);
    const refresh = h.api.refresh();
    h.api.clear();
    gate.resolve();
    await assert.rejects(refresh, ApiError);
    assert.equal(h.api.getUser(), null);
    await assert.rejects(h.api.request('/api/items'), ApiError);
});

test('logout calls the server and a new client after reload has no session', async () => {
    const h = harness((path) =>
        path === '/api/auth/logout'
            ? new Response(null, { status: 204 })
            : Response.json({}),
    );
    await login(h.api);
    await h.api.logout();
    assert.equal(
        h.calls
            .find((call) => call.path === '/api/auth/logout')
            .init.headers.get('Authorization'),
        'Bearer access-1',
    );
    assert.equal(h.api.getUser(), null);
    const fresh = new ApiClient('http://api.test');
    assert.equal(fresh.getUser(), null);
    await assert.rejects(fresh.request('/api/items'), ApiError);
});

test('public failures and 2FA login challenges do not trigger refresh', async () => {
    let refreshes = 0;
    const api = new ApiClient('http://api.test', async (url) => {
        if (String(url).endsWith('/refresh')) refreshes++;
        return Response.json(
            { twoFactorRequired: true, detail: 'Reikalingas 2FA kodas.' },
            { status: 401 },
        );
    });
    await assert.rejects(
        api.login({ email: user.email, password: 'local-test-password' }),
        (error) => error.twoFactorRequired === true,
    );
    await assert.rejects(api.request('/api/animals', {}, false), ApiError);
    assert.equal(refreshes, 0);
});

test('failed logout keeps the session available so server revocation can be retried', async () => {
    const h = harness(() => {
        throw new Error('offline');
    });
    await login(h.api);
    await assert.rejects(h.api.logout(), ApiError);
    assert.deepEqual(h.api.getUser(), user);
});
