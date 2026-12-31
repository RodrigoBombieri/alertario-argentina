<script lang="ts">
  import { onMount } from 'svelte';
  import { heading, requestFocus } from './lib/focus';
  import { legacyPath, pageTitle, parseRoute } from './lib/route';
  import { moment, staleNotice } from './lib/format';
  import { favoritesHref, homeHref, mapHref } from './lib/links';
  import { app, refresh } from './lib/store.svelte';
  import Favorites from './pages/Favorites.svelte';
  import Home from './pages/Home.svelte';
  import Info from './pages/Info.svelte';
  import Station from './pages/Station.svelte';

  const read = () => parseRoute(location.pathname, location.hash);
  let route = $state(read());
  // Changes with the address, so each page starts fresh.
  let key = $state(location.pathname + location.hash);
  let now = $state(Date.now());
  const stale = $derived(app.overview ? staleNotice(app.overview, now) : null);
  const station = $derived.by(() => {
    if (route.page !== 'station') return undefined;
    const { path, id } = route;
    return app.overview?.stations.find((s) => (path ? s.path === path : s.stationId === id));
  });

  const pages = [
    { href: homeHref, page: 'home', text: 'Inicio', icon: 'M3 11 12 3l9 8v10h-6v-6H9v6H3z' },
    { href: mapHref, page: 'map', text: 'Mapa', icon: 'M12 2a7 7 0 0 0-7 7c0 5 7 13 7 13s7-8 7-13a7 7 0 0 0-7-7zm0 9.5A2.5 2.5 0 1 1 12 6.500a2.500 2.500 0 0 1 0 5z' },
    { href: favoritesHref, page: 'favorites', text: 'Favoritos', icon: 'm12 3 2.800 5.700 6.200.9-4.500 4.400 1.100 6.200L12 17.300l-5.600 2.900 1.100-6.200L3 9.600l6.200-.9z' },
  ];

  onMount(() => {
    refresh();
    // Keeps an open tab current, including the daily ranking.
    const timer = setInterval(refresh, 15 * 60_000);
    const clock = setInterval(() => (now = Date.now()), 60_000);
    const visible = () => document.visibilityState === 'visible' && refresh();
    document.addEventListener('visibilitychange', visible);
    return () => {
      clearInterval(timer);
      clearInterval(clock);
      document.removeEventListener('visibilitychange', visible);
    };
  });

  // Old "#/…" links move to their current address once it is known.
  $effect(() => {
    const target = legacyPath(location.hash, app.overview?.stations ?? []);
    if (!target) return;
    history.replaceState(null, '', target);
    route = read();
    key = target;
  });

  $effect(() => {
    document.title = pageTitle(route, station);
  });

  function navigate() {
    requestFocus();
    route = read();
    key = location.pathname + location.hash;
    scrollTo(0, 0);
  }

  // Links inside the site change the page without loading it again.
  function follow(event: MouseEvent) {
    if (event.defaultPrevented || event.button || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    const link = (event.target as Element).closest('a');
    const href = link?.getAttribute('href');
    if (!link || link.target || !href?.startsWith('/')) return;
    event.preventDefault();
    if (href === location.pathname + location.hash) return;
    history.pushState(null, '', href);
    navigate();
  }
</script>

<svelte:window onpopstate={navigate} onhashchange={navigate} onclick={follow} />

<header>
  <div class="bar">
    <a class="brand" href={homeHref}><img src="/icon.svg" alt="" width="32" height="32" /> AlertaRío</a>
    <nav aria-label="Principal">
      {#each pages as page}
        <a href={page.href} aria-current={route.page === page.page ? 'page' : undefined}>
          <svg viewBox="0 0 24 24" width="22" height="22" aria-hidden="true"><path d={page.icon} /></svg>
          <span>{page.text}</span>
        </a>
      {/each}
    </nav>
  </div>
</header>

<main class="stack">
  {#if app.failed}
    <div class="notice" role="alert">
      <p>
        {#if app.overview}
          Sin conexión con los datos. Estás viendo la copia del <strong>{moment(app.overview.fetchedAt)}</strong>; el río puede haber cambiado.
        {:else}
          No se pudieron cargar las alturas. Revisá tu conexión y volvé a intentar.
        {/if}
      </p>
      <button class="btn" onclick={refresh} disabled={app.loading}>Reintentar</button>
    </div>
  {/if}

  {#if stale}
    <p class="notice" role="alert"><strong>{stale}</strong></p>
  {/if}

  {#if route.page === 'station'}
    {#key key}<Station path={route.path} id={route.id} />{/key}
  {:else if route.page === 'map'}
    {#await import('./pages/MapView.svelte')}
      <span class="skeleton" style="height: 70vh"></span>
    {:then { default: MapView }}
      <MapView />
    {:catch}
      <p class="panel">No se pudo cargar el mapa. <a class="textlink" href={homeHref}>Ver la lista de estaciones</a></p>
    {/await}
  {:else if route.page === 'favorites'}
    <Favorites />
  {:else if route.page === 'info'}
    {#key route.slug}<Info slug={route.slug} />{/key}
  {:else if route.page === 'home'}
    <Home />
  {:else}
    <div class="panel">
      <h1 {@attach heading}>No encontramos esa página</h1>
      <a class="textlink" href={homeHref}>Ver todas las estaciones</a>
    </div>
  {/if}
</main>

<footer>
  Fuentes: Instituto Nacional del Agua (API A5: Prefectura Naval), <a href="https://snih.hidricosargentina.gob.ar" target="_blank" rel="noreferrer">Red Hidrológica Nacional (SNIH)</a> y Dirección de Hidráulica de Entre Ríos.
  Datos en tiempo real sin validar. No es un aviso oficial ni reemplaza a los organismos de emergencia.
  <nav class="info-links" aria-label="Información">
    <a href="/como-leer-los-datos">Cómo leer los datos</a>
    <a href="/fuentes">Fuentes</a>
    <a href="/privacidad">Privacidad</a>
  </nav>
</footer>

<style>
  header { background: var(--surface); border-bottom: 1px solid var(--line); }
  .bar, main, footer { max-width: 1180px; margin: 0 auto; padding-inline: 16px; }
  .bar { display: flex; justify-content: space-between; align-items: center; gap: 12px; min-height: 56px; }
  .brand { display: flex; align-items: center; gap: 8px; min-height: 44px; font-size: 1.2rem; font-weight: 800; letter-spacing: -0.02em; }
  header nav { display: flex; gap: 4px; }
  .info-links { display: flex; flex-wrap: wrap; column-gap: 16px; }
  .info-links a { display: inline-flex; align-items: center; min-height: 44px; }
  header nav a { display: flex; align-items: center; justify-content: center; gap: 6px; min-height: 44px; padding: 4px 16px; border-radius: 99px; font-weight: 600; color: var(--muted); }
  header nav svg { fill: currentColor; display: none; }
  header nav a[aria-current='page'] { background: var(--soft); color: var(--ink); }
  main { padding-block: 14px; }
  footer { padding-block: 24px 32px; color: var(--muted); font-size: 0.875rem; }
  footer a { text-decoration: underline; }
  .notice { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 10px; background: color-mix(in srgb, var(--warning) 14%, var(--surface)); border: 1px solid var(--warning); border-radius: 16px; padding: 12px 16px; }

  @media (max-width: 699px) {
    header nav { position: fixed; inset: auto 0 0 0; z-index: 20; justify-content: space-around; height: var(--navbar); padding: 6px 8px env(safe-area-inset-bottom); background: var(--surface); border-top: 1px solid var(--line); }
    header nav a { flex: 1; flex-direction: column; gap: 0; padding: 2px; border-radius: 14px; font-size: 0.875rem; }
    header nav svg { display: block; }
  }
</style>
