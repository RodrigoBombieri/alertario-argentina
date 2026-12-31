<script lang="ts">
  import Icon from './Icon.svelte';
  import { getRecords, type Records, type Station } from '../lib/api';
  import { date, meters, recordHeadline } from '../lib/format';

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

<details class="panel">
  <summary><h2><Icon name="trophy" /> Crecidas anteriores</h2></summary>
  {#if failed}
    <p class="muted">No hay histórico disponible.</p>
  {:else if !records || !record}
    <p class="muted">Buscando el histórico… puede tardar unos segundos.</p>
  {:else}
    <p class="headline">{recordHeadline(station.value, records)}</p>
    <ol>
      {#each records.peaks.slice(0, 5) as peak (peak.year)}
        <li>
          <span class="with-icon"><Icon name="calendar" />{date(peak.at)}</span>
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
    <p class="muted">Máximo de cada año, los cinco más altos (cálculo propio). Los registros pueden tener huecos y no están validados.</p>
  {/if}
</details>

<style>
  .headline { margin: 6px 0; }
  ol { list-style: none; margin: 12px 0; padding: 0; display: grid; gap: 8px; }
  li { display: grid; grid-template-columns: 112px minmax(0, 1fr) 72px; gap: 12px; align-items: center; font-variant-numeric: tabular-nums; }
  li strong { text-align: right; }
  .track { height: 10px; border-radius: 8px; background: var(--line); }
  .track span { display: block; height: 100%; border-radius: 8px; background: var(--muted); }
  .today { border-top: 1px solid var(--line); padding-top: 8px; font-weight: 700; }
  .today .track span { background: var(--accent); }
</style>
