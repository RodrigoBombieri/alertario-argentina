// Keeps the last copy of the page itself, so it opens without signal.
// Data copies are handled by the app, which shows their date.
const cache = 'alertario-v2';

self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches.keys().then((keys) => Promise.all(keys.filter((key) => key !== cache).map((key) => caches.delete(key)))),
  );
});

self.addEventListener('fetch', (event) => {
  const url = new URL(event.request.url);
  if (event.request.method !== 'GET' || url.origin !== location.origin || url.pathname.startsWith('/v1/')) return;
  // Any address can be opened from the copy of the home page: the app reads the route.
  const fallback = async () =>
    (await caches.match(event.request)) ?? (event.request.mode === 'navigate' ? await caches.match('/') : undefined);
  event.respondWith(
    fetch(event.request)
      .then(async (response) => {
        if (response.ok) {
          const copy = response.clone();
          caches.open(cache).then((store) => store.put(event.request, copy));
        }
        // When the server cannot build a page, the saved one is more useful than the error.
        return response.status >= 500 ? (await fallback()) ?? response : response;
      })
      .catch(async () => (await fallback()) ?? Response.error()),
  );
});
