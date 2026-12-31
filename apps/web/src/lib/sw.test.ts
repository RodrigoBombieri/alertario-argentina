import { describe, expect, it, vi } from 'vitest';
import source from '../../public/sw.js?raw';

type Handler = (event: any) => void;

/** Runs the service worker with stand-ins for the browser. */
function worker(network: () => Promise<Response>, saved: Record<string, string>) {
  const handlers: Record<string, Handler> = {};
  const match = async (request: any) => {
    const body = saved[typeof request === 'string' ? request : new URL(request.url).pathname];
    return body === undefined ? undefined : new Response(body);
  };
  new Function('self', 'caches', 'fetch', 'location', source)(
    { addEventListener: (name: string, handler: Handler) => (handlers[name] = handler) },
    { match, open: async () => ({ put: vi.fn() }), keys: async () => [], delete: vi.fn() },
    network,
    { origin: 'https://example.test' },
  );
  return async (path: string, mode = 'navigate') => {
    let answer!: Promise<Response>;
    handlers.fetch({
      request: { method: 'GET', url: `https://example.test${path}`, mode },
      respondWith: (response: Promise<Response>) => (answer = response),
    });
    return answer;
  };
}

const offline = () => Promise.reject(new TypeError('offline'));

describe('service worker', () => {
  it('opens any route offline from the saved home page', async () => {
    const get = worker(offline, { '/': 'home' });
    expect(await (await get('/rio/uruguay/colon')).text()).toBe('home');
  });

  it('prefers the saved copy of that same route', async () => {
    const get = worker(offline, { '/': 'home', '/mapa': 'map' });
    expect(await (await get('/mapa')).text()).toBe('map');
  });

  it('does not answer a missing file with the page', async () => {
    const get = worker(offline, { '/': 'home' });
    expect((await get('/assets/x.js', 'no-cors')).type).toBe('error');
  });

  it('uses the copy when the server cannot build the page', async () => {
    const get = worker(async () => new Response('down', { status: 503 }), { '/': 'home' });
    expect(await (await get('/rio/uruguay/colon')).text()).toBe('home');
  });

  it('leaves a real "not found" alone', async () => {
    const get = worker(async () => new Response('gone', { status: 404 }), { '/': 'home' });
    expect((await get('/rio/nada/nada')).status).toBe(404);
  });
});
