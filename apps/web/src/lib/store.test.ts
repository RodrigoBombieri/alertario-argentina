import { beforeEach, describe, expect, it, vi } from 'vitest';

const overview = { fetchedAt: '2026-12-30T12:00:00Z', stale: false, stations: [{ stationId: 'ina-29' }] };
const ranking = { from: '2026-12-23T03:00:00Z', to: '2026-12-30T03:00:00Z', items: [] };

let stored: Map<string, string>;
let down: Set<string>;

beforeEach(() => {
  vi.resetModules();
  stored = new Map();
  down = new Set();
  vi.stubGlobal('localStorage', {
    getItem: (key: string) => stored.get(key) ?? null,
    setItem: (key: string, value: string) => stored.set(key, value),
    removeItem: (key: string) => stored.delete(key),
  });
  vi.stubGlobal('fetch', async (path: string) => {
    const name = path.startsWith('/v1/overview') ? 'overview' : 'ranking';
    if (down.has(name)) return new Response('', { status: 503 });
    return Response.json(name === 'overview' ? overview : ranking);
  });
});

describe('refresh', () => {
  it('shows the heights even if the ranking fails', async () => {
    down.add('ranking');
    const { app, refresh } = await import('./store.svelte');

    await refresh();

    expect(app.overview?.stations).toHaveLength(1);
    expect(app.failed).toBe(false);
    expect(app.rankingFailed).toBe(true);
  });

  it('keeps an offline copy of each part on its own', async () => {
    const first = await import('./store.svelte');
    await first.refresh();
    vi.resetModules();
    down.add('overview');
    down.add('ranking');
    const second = await import('./store.svelte');

    await second.refresh();

    expect(second.app.failed).toBe(true);
    expect(second.app.overview?.fetchedAt).toBe(overview.fetchedAt);
    expect(second.app.ranking?.from).toBe(ranking.from);
  });

  it('does not lose the saved ranking when only the ranking fails', async () => {
    const first = await import('./store.svelte');
    await first.refresh();
    vi.resetModules();
    down.add('ranking');
    const second = await import('./store.svelte');

    await second.refresh();

    expect(second.app.ranking?.from).toBe(ranking.from);
  });
});
