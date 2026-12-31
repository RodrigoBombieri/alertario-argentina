<script lang="ts">
  import { tick } from 'svelte';
  import Changes from '../components/Changes.svelte';
  import Icon from '../components/Icon.svelte';
  import Rivers from '../components/Rivers.svelte';
  import RowSkeleton from '../components/RowSkeleton.svelte';
  import Waves from '../components/Waves.svelte';
  import { heading } from '../lib/focus';
  import { moment } from '../lib/format';
  import { homeHref } from '../lib/links';
  import { app, refresh } from '../lib/store.svelte';

  // Shows the stations of one river in the home list.
  async function pick(river: string) {
    Object.assign(app.filters, { query: '', group: '', river });
    history.pushState(null, '', homeHref);
    dispatchEvent(new PopStateEvent('popstate'));
    await tick();
    document.getElementById('estaciones')?.scrollIntoView({ behavior: 'smooth' });
  }
</script>

<div class="stack">
  <section class="hero">
    <Waves />
    <h1 {@attach heading}><Icon name="panorama" /> Panorama de los ríos</h1>
    <p class="small with-icon">
      <Icon name="info" />
      <span>Datos sin validar. No es un aviso oficial.{#if app.overview}<br />Consultados el {moment(app.overview.fetchedAt)}.{/if}</span>
    </p>
  </section>
  {#if app.overview}
    <div class="columns">
      <Changes stations={app.overview.stations} />
      <Rivers stations={app.overview.stations} {pick} />
    </div>
  {:else if app.failed}
    <p class="panel">Las alturas no están disponibles. <button class="btn" onclick={refresh}><Icon name="refresh" /> Reintentar</button></p>
  {:else}
    <section class="panel"><RowSkeleton /></section>
  {/if}
</div>

<style>
  .hero { display: grid; gap: 10px; }
  .columns { display: grid; gap: 16px; grid-template-columns: minmax(0, 1fr); align-items: start; }
  @media (min-width: 960px) {
    .columns { grid-template-columns: minmax(0, 2fr) minmax(0, 3fr); }
  }
</style>
