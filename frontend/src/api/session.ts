import type { Tokens, User } from './types.ts';

export class ApiError extends Error {
    status: number;
    twoFactorRequired: boolean;
    constructor(status: number, message: string, twoFactorRequired = false) {
        super(message);
        this.status = status;
        this.twoFactorRequired = twoFactorRequired;
    }
}

// Memory only. Reloading the document intentionally starts a signed-out client.
export class ApiClient {
    private base: string;
    private send: typeof fetch;
    private now: () => number;
    private tokens: Tokens | null = null;
    private profile: User | null = null;
    private epoch = 0;
    private refreshFlight: Promise<void> | null = null;
    private listeners = new Set<() => void>();

    constructor(
        base: string,
        send: typeof fetch = globalThis.fetch.bind(globalThis),
        now = Date.now,
    ) {
        this.base = base.replace(/\/$/, '');
        this.send = send;
        this.now = now;
    }
    getUser = () => this.profile;
    subscribe = (listener: () => void) => {
        this.listeners.add(listener);
        return () => {
            this.listeners.delete(listener);
        };
    };
    private notify() {
        this.listeners.forEach((listener) => listener());
    }
    clear() {
        this.epoch++;
        this.tokens = null;
        this.profile = null;
        this.refreshFlight = null;
        this.notify();
    }
    private async raw(path: string, init: RequestInit = {}, access?: string) {
        if (!path.startsWith('/api/')) throw new Error('Unsupported API path');
        const headers = new Headers(init.headers);
        headers.set('Accept', 'application/json');
        if (init.body) headers.set('Content-Type', 'application/json');
        if (access) headers.set('Authorization', `Bearer ${access}`);
        try {
            return await this.send(this.base + path, {
                ...init,
                headers,
                cache: 'no-store',
                credentials: 'omit',
                signal: init.signal
                    ? AbortSignal.any([init.signal, AbortSignal.timeout(20000)])
                    : AbortSignal.timeout(20000),
            });
        } catch (error) {
            if (init.signal?.aborted) throw error;
            throw new ApiError(
                0,
                'Nepavyko pasiekti serverio. Patikrinkite ryšį ir bandykite dar kartą.',
            );
        }
    }
    private async read<T>(response: Response): Promise<T> {
        if (!response.ok) {
            const problem = (await response.json().catch(() => ({}))) as {
                detail?: string;
                title?: string;
                errors?: Record<string, string[]>;
                twoFactorRequired?: boolean;
            };
            throw new ApiError(
                response.status,
                problem.detail ??
                    (problem.errors
                        ? 'Patikrinkite formos laukus: formatą, ilgius ir privalomas reikšmes.'
                        : problem.title) ??
                    `Užklausa neįvykdyta (${response.status}).`,
                problem.twoFactorRequired,
            );
        }
        if (response.status === 204) return undefined as T;
        return response.json() as Promise<T>;
    }
    async login(body: {
        email: string;
        password: string;
        twoFactorCode?: string;
        recoveryCode?: string;
    }) {
        this.clear();
        const epoch = this.epoch;
        const tokens = await this.read<Tokens>(
            await this.raw('/api/auth/login', {
                method: 'POST',
                body: JSON.stringify(body),
            }),
        );
        if (epoch !== this.epoch)
            throw new ApiError(
                401,
                'Prisijungimo užklausa nebeaktuali. Bandykite dar kartą.',
            );
        this.tokens = tokens;
        try {
            await this.loadProfile();
        } catch (error) {
            if (epoch === this.epoch) this.clear();
            throw error;
        }
    }
    async loadProfile() {
        const epoch = this.epoch;
        const profile = await this.request<User>('/api/auth/me');
        if (epoch === this.epoch) {
            this.profile = profile;
            this.notify();
        }
    }
    refresh(): Promise<void> {
        if (this.refreshFlight) return this.refreshFlight;
        const epoch = this.epoch;
        const token = this.tokens?.refreshToken;
        if (!token)
            return Promise.reject(
                new ApiError(401, 'Prisijunkite, kad galėtumėte tęsti.'),
            );
        const flight = (async () => {
            try {
                const renewed = await this.read<Tokens>(
                    await this.raw('/api/auth/refresh', {
                        method: 'POST',
                        body: JSON.stringify({ refreshToken: token }),
                    }),
                );
                if (epoch !== this.epoch)
                    throw new ApiError(
                        401,
                        'Sesija jau baigta. Prisijunkite iš naujo.',
                    );
                this.tokens = renewed;
            } catch (error) {
                if (epoch === this.epoch) this.clear();
                throw error;
            } finally {
                if (epoch === this.epoch) this.refreshFlight = null;
            }
        })();
        this.refreshFlight = flight;
        return flight;
    }
    async request<T>(
        path: string,
        init: RequestInit = {},
        authenticated = true,
    ): Promise<T> {
        const epoch = this.epoch;
        if (authenticated && !this.tokens)
            throw new ApiError(401, 'Prisijunkite, kad galėtumėte tęsti.');
        if (
            authenticated &&
            this.tokens &&
            Date.parse(this.tokens.expiresAt) <= this.now() + 30000
        )
            await this.refresh();
        const access = authenticated ? this.tokens?.accessToken : undefined;
        let response = await this.raw(path, init, access);
        if (authenticated && response.status === 401 && epoch === this.epoch) {
            // Another request may already have rotated while this request was in transit.
            if (this.tokens?.accessToken === access) await this.refresh();
            if (epoch !== this.epoch || !this.tokens)
                throw new ApiError(
                    401,
                    'Sesija baigėsi. Prisijunkite iš naujo.',
                );
            response = await this.raw(path, init, this.tokens.accessToken); // exactly one retry
            if (response.status === 401) this.clear();
        }
        if (authenticated && epoch !== this.epoch)
            throw new ApiError(401, 'Sesija baigėsi. Prisijunkite iš naujo.');
        return this.read<T>(response);
    }
    async logout() {
        await this.request<void>('/api/auth/logout', { method: 'POST' });
        this.clear();
    }
}
