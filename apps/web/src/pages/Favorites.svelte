<script lang="ts">
  import Icon from '../components/Icon.svelte';
  import RowSkeleton from '../components/RowSkeleton.svelte';
  import StationRow from '../components/StationRow.svelte';
  import Waves from '../components/Waves.svelte';
  import { heading } from '../lib/focus';
  import { homeHref } from '../lib/links';
  import { app } from '../lib/store.svelte';

  const stations = $derived(
    app.favorites.flatMap((id) => app.overview?.stations.find((s) => s.stationId === id) ?? []),
  );
</script>

<div class="stack">
  <section class="hero">
    <Waves />
    <h1 {@attach heading}><Icon name="star" /> Tus estaciones favoritas</h1>
    <p class="small">Guardadas en este navegador, sin cuenta ni GPS.</p>
  </section>
  {#if app.favorites.length && !app.overview && !app.failed}
    <section class="panel"><RowSkeleton rows={app.favorites.length} /></section>
  {:else if stations.length}
    <section class="panel">
      <ul class="list">
        {#each stations as station (station.stationId)}<li><StationRow {station} /></li>{/each}
      </ul>
    </section>
  {:else}
    <p class="panel">
      {app.favorites.length ? 'Las alturas de tus favoritos no están disponibles ahora.' : 'Todavía no guardaste estaciones. Entrá a una y tocá la estrella.'}
      <a class="textlink" href={homeHref}><Icon name="search" /> Buscar una estación</a>
    </p>
  {/if}
</div>
