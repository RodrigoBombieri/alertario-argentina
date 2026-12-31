<script lang="ts">
  import StationRow from '../components/StationRow.svelte';
  import Waves from '../components/Waves.svelte';
  import { app } from '../lib/store.svelte';

  const stations = $derived(
    app.favorites.flatMap((id) => app.overview?.stations.find((s) => s.stationId === id) ?? []),
  );
</script>

<div class="stack">
  <section class="hero">
    <Waves />
    <h1>Tus estaciones favoritas</h1>
    <p>Estaciones guardadas en este navegador, sin cuenta ni GPS.</p>
  </section>
  {#if stations.length}
    <section class="panel">
      <ul class="list">
        {#each stations as station (station.stationId)}<li><StationRow {station} /></li>{/each}
      </ul>
    </section>
  {:else}
    <p class="panel muted">Todavía no guardaste estaciones. <a href="#/"><strong>Elegí una</strong></a> y tocá la estrella.</p>
  {/if}
</div>
