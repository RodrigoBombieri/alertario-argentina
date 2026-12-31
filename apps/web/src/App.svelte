<script lang="ts">
  import { onMount } from 'svelte';
  import { heading, requestFocus } from './lib/focus';
  import { legacyPath, pageTitle, parseRoute } from './lib/route';
  import { moment, staleNotice } from './lib/format';
  import { favoritesHref, homeHref, mapHref, panoramaHref } from './lib/links';
  import { app, refresh } from './lib/store.svelte';
  import Icon from './components/Icon.svelte';
  import Panorama from './pages/Panorama.svelte';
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
    { href: homeHref, page: 'home', text: 'Inicio', icon: 'home' },
    { href: panoramaHref, page: 'panorama', text: 'Panorama', icon: 'panorama' },
    { href: mapHref, page: 'map', text: 'Mapa', icon: 'map' },
    { href: favoritesHref, page: 'favorites', text: 'Favoritos', icon: 'star' },
  ] as const;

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
          <Icon name={page.icon} />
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
        <Icon name="warning" />
        {#if app.overview}
          Sin conexión con los datos. Estás viendo la copia del <strong>{moment(app.overview.fetchedAt)}</strong>; el río puede haber cambiado.
        {:else}
          No se pudieron cargar las alturas. Revisá tu conexión y volvé a intentar.
        {/if}
      </p>
      <button class="btn" onclick={refresh} disabled={app.loading}><Icon name="refresh" /> Reintentar</button>
    </div>
  {/if}

  {#if stale}
    <p class="notice" role="alert"><span class="with-icon"><Icon name="clock" /> <strong>{stale}</strong></span></p>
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
  {:else if route.page === 'panorama'}
    <Panorama />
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
    <a href="/como-leer-los-datos"><Icon name="book" /> Cómo leer los datos</a>
    <a href="/fuentes"><Icon name="source" /> Fuentes</a>
    <a href="/privacidad"><Icon name="lock" /> Privacidad</a>
  </nav>
</footer>

<style>
  header { background: var(--surface); border-bottom: 1px solid var(--line); }
  .bar, main, footer { max-width: 1180px; margin: 0 auto; padding-inline: 16px; }
  .bar { display: flex; justify-content: space-between; align-items: center; gap: 12px; min-height: 56px; }
  .brand { display: flex; align-items: center; gap: 8px; min-height: 44px; font-size: 1.2rem; font-weight: 800; letter-spacing: -0.02em; }
  header nav { display: flex; gap: 4px; }
  .info-links { display: flex; flex-wrap: wrap; column-gap: 16px; }
  .info-links a { display: inline-flex; align-items: center; gap: 6px; min-height: 44px; }
  header nav a { display: flex; align-items: center; justify-content: center; gap: 6px; min-height: 44px; padding: 4px 16px; border-radius: 99px; font-weight: 600; color: var(--muted); }
  header nav :global(.i) { width: 20px; height: 20px; }
  header nav a[aria-current='page'] { background: var(--soft); color: var(--ink); }
  main { padding-block: 14px; }
  footer { padding-block: 24px 32px; color: var(--muted); font-size: 0.875rem; }
  footer a { text-decoration: underline; }
  .notice { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 10px; background: color-mix(in srgb, var(--warning) 14%, var(--surface)); border: 1px solid var(--warning); border-radius: 16px; padding: 12px 16px; }

  @media (max-width: 699px) {
    header nav { position: fixed; inset: auto 0 0 0; z-index: 20; justify-content: space-around; height: var(--navbar); padding: 6px 8px env(safe-area-inset-bottom); background: var(--surface); border-top: 1px solid var(--line); }
    header nav a { flex: 1; flex-direction: column; gap: 0; padding: 2px; border-radius: 14px; font-size: 0.875rem; }
    header nav :global(.i) { width: 22px; height: 22px; }
  }
</style>
