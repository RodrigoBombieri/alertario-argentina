<script lang="ts">
  import { getRecords, type Records, type Station } from '../lib/api';
  import { date, meters } from '../lib/format';

  let { station }: { station: Station } = $props();
  let records = $state<Records | null>(null);
  let failed = $state(false);
  const id = $derived(station.stationId);

  $effect(() => {
    let current = true;
    records = null;
    failed = false;
    getRecords(id).then(
      (result) => current && (records = result),
      () => current && (failed = true),
    );
    return () => (current = false);
  });

  const record = $derived(records?.peaks[0]);
</script>

<section class="panel">
  <h2>Comparado con sus mayores crecidas</h2>
  {#if failed}
    <p class="muted">No hay histórico disponible.</p>
  {:else if !records || !record}
    <p class="muted">Buscando el histórico… puede tardar unos segundos.</p>
  {:else}
    <p class="headline">
      {#if station.value < record.value}
        Hoy está <strong>{meters(record.value - station.value)} por debajo</strong> del máximo registrado.
      {:else}
        Hoy <strong>iguala o supera</strong> el máximo registrado.
      {/if}
    </p>
    <details>
    <summary>Ver las cinco mayores</summary>
    <ol>
      {#each records.peaks.slice(0, 5) as peak (peak.year)}
        <li>
          <span>{date(peak.at)}</span>
          <span class="track"><span style:width="{Math.max((peak.value / Math.max(record.value, station.value)) * 100, 0)}%"></span></span>
          <strong>{meters(peak.value)}</strong>
        </li>
      {/each}
      <li class="today">
        <span>Hoy</span>
        <span class="track"><span style:width="{Math.max((station.value / Math.max(record.value, station.value)) * 100, 0)}%"></span></span>
        <strong>{meters(station.value)}</strong>
      </li>
    </ol>
    <p class="muted">Máximo de cada año, los cinco más altos. Hay registros desde {new Date(records.since).getFullYear()}, pueden tener huecos y no están validados.</p>
    </details>
  {/if}
</section>

<style>
  .headline { margin: 6px 0; }
  ol { list-style: none; margin: 12px 0; padding: 0; display: grid; gap: 8px; }
  li { display: grid; grid-template-columns: 90px minmax(0, 1fr) 72px; gap: 12px; align-items: center; font-variant-numeric: tabular-nums; }
  li strong { text-align: right; }
  .track { height: 10px; border-radius: 8px; background: var(--line); }
  .track span { display: block; height: 100%; border-radius: 8px; background: var(--muted); }
  .today { border-top: 1px solid var(--line); padding-top: 8px; font-weight: 700; }
  .today .track span { background: var(--accent); }
</style>
