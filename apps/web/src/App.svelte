<script lang="ts">
  import { onMount } from 'svelte';
  import { moment } from './lib/format';
  import { app, refresh } from './lib/store.svelte';
  import Favorites from './pages/Favorites.svelte';
  import Home from './pages/Home.svelte';
  import Station from './pages/Station.svelte';

  let route = $state(location.hash.slice(1) || '/');
  const stationId = $derived(route.startsWith('/estacion/') ? route.slice('/estacion/'.length) : null);

  onMount(() => {
    refresh();
    // Keeps an open tab current, including the daily ranking.
    const timer = setInterval(refresh, 15 * 60_000);
    const visible = () => document.visibilityState === 'visible' && refresh();
    document.addEventListener('visibilitychange', visible);
    return () => {
      clearInterval(timer);
      document.removeEventListener('visibilitychange', visible);
    };
  });

  function navigate() {
    route = location.hash.slice(1) || '/';
    scrollTo(0, 0);
  }
</script>

<svelte:window onhashchange={navigate} />

<header>
  <div class="bar">
    <a class="brand" href="#/"><img src="/icon.svg" alt="" width="38" height="38" /> AlertaRío</a>
    <nav>
      <a href="#/" aria-current={route === '/' ? 'page' : undefined}>Inicio</a>
      <a href="#/mapa" aria-current={route === '/mapa' ? 'page' : undefined}>Mapa</a>
      <a href="#/favoritos" aria-current={route === '/favoritos' ? 'page' : undefined}>Favoritos</a>
    </nav>
  </div>
</header>

<main class="stack">
  {#if app.failed}
    <p class="notice" role="alert">
      {#if app.overview}
        Sin conexión con los datos. Estás viendo la copia del <strong>{moment(app.overview.fetchedAt)}</strong>; el río puede haber cambiado.
      {:else}
        No se pudieron cargar los datos.
      {/if}
      <button onclick={refresh}>Reintentar</button>
    </p>
  {/if}

  {#if stationId}
    {#key stationId}<Station id={stationId} />{/key}
  {:else if route === '/mapa'}
    {#await import('./pages/MapView.svelte') then { default: MapView }}<MapView />{/await}
  {:else if route === '/favoritos'}
    <Favorites />
  {:else}
    <Home />
  {/if}
</main>

<footer>
  Fuentes: Instituto Nacional del Agua (API A5: Prefectura Naval), <a href="https://snih.hidricosargentina.gob.ar" target="_blank" rel="noreferrer">Red Hidrológica Nacional (SNIH)</a> y Dirección de Hidráulica de Entre Ríos.
  Datos en tiempo real sin validar. No es un aviso oficial ni reemplaza a los organismos de emergencia.
</footer>

<style>
  header { background: color-mix(in srgb, var(--surface) 85%, transparent); backdrop-filter: blur(12px); border-bottom: 1px solid var(--line); position: sticky; top: 0; z-index: 10; }
  .bar, main, footer { max-width: 1180px; margin: 0 auto; padding-inline: 20px; }
  .bar { display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; padding-block: 10px; }
  .brand { display: flex; align-items: center; gap: 10px; font-size: 1.25rem; font-weight: 800; letter-spacing: -0.02em; }
  nav { display: flex; gap: 4px; }
  nav a { padding: 7px 16px; border-radius: 99px; font-weight: 600; color: var(--muted); }
  nav a:hover { color: var(--ink); }
  nav a[aria-current='page'] { background: var(--soft); color: var(--ink); }
  main { padding-block: 22px; }
  footer { padding-block: 28px 36px; color: var(--muted); font-size: 0.8rem; }
  .notice { background: color-mix(in srgb, var(--warning) 14%, var(--surface)); border: 1px solid var(--warning); border-radius: 16px; padding: 12px 16px; }
</style>
