import { ApiClient } from './session';
import type { Page } from './types';

export const api = new ApiClient(
    import.meta.env.VITE_API_URL ||
        (import.meta.env.DEV
            ? 'http://localhost:5123'
            : window.location.origin),
);
export const json = (method: string, body: unknown): RequestInit => ({
    method,
    body: JSON.stringify(body),
});
export const errorMessage = (error: unknown) =>
    error instanceof Error ? error.message : 'Veiksmo atlikti nepavyko.';
export async function allPages<T>(
    path: string,
    signal: AbortSignal,
): Promise<T[]> {
    const items: T[] = [];
    for (let page = 1; ; page++) {
        const result = await api.request<Page<T>>(
            `${path}?pageSize=100&page=${page}`,
            { signal },
            false,
        );
        items.push(...result.items);
        if (page >= result.totalPages) return items;
    }
}
