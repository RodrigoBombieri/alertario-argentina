<script lang="ts">
  import Icon from './Icon.svelte';
  import { getComparison, type Comparison, type Station } from '../lib/api';
  import { meters, seasonHeadline } from '../lib/format';

  let { station }: { station: Station } = $props();
  let data = $state<Comparison | null>(null);
  let failed = $state(false);
  const id = $derived(station.stationId);

  $effect(() => {
    let current = true;
    data = null;
    failed = false;
    getComparison(id).then(
      (result) => current && (data = result),
      () => current && (failed = true),
    );
    return () => (current = false);
  });

  // Dates come as calendar days, so they are not shifted by any time zone.
  const calendar = (value: string) => value.split('-').reverse().join('/');
  const rows = $derived(
    data ? [...data.sameDay.map((d) => ({ ...d, today: false })), { year: Number(data.date.slice(0, 4)), value: station.value, today: true }] : [],
  );
  const scale = $derived.by(() => {
    const values = rows.flatMap((r) => r.value ?? []);
    const low = Math.min(0, ...values);
    return { low, range: Math.max(...values, low + 1) - low };
  });
</script>

<section class="panel">
  <h2><Icon name="history" /> Comparado con otros años</h2>
  {#if failed}
    <p class="muted">No disponible.</p>
  {:else if !data}
    <p class="muted">Buscando el histórico… puede tardar unos segundos.</p>
    <span class="skeleton" style="height: 220px"></span>
  {:else}
    <p class="headline">{seasonHeadline(data.below, data.years)}</p>
    <dl>
      <div><dt class="with-icon"><Icon name="arrowUp" /> Máximo desde {data.since}</dt><dd>{meters(data.max.value)}</dd><dd class="muted">{calendar(data.max.date)}</dd></div>
      <div><dt class="with-icon"><Icon name="arrowDown" /> Mínimo desde {data.since}</dt><dd>{meters(data.min.value)}</dd><dd class="muted">{calendar(data.min.date)}</dd></div>
    </dl>
    <h3><Icon name="calendar" /> El {calendar(data.date).slice(0, 5)} en los últimos 10 años</h3>
    <ol>
      {#each rows as row (row.year)}
        <li class={{ today: row.today }}>
          <span>{row.today ? 'Hoy' : row.year}</span>
          <span class="track"><span style:width="{row.value === null ? 0 : Math.max(((row.value - scale.low) / scale.range) * 100, 1)}%"></span></span>
          <strong>{row.value === null ? 'sin dato' : meters(row.value)}</strong>
        </li>
      {/each}
    </ol>
    <p class="muted">Cálculo propio con las alturas medias diarias del INA (semana anterior y posterior a la fecha); hoy es la última medición. Los registros antiguos tienen huecos y no están validados.</p>
  {/if}
</section>

<style>
  .headline { font-size: 1.1rem; font-weight: 700; margin: 8px 0; }
  dl { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 8px; margin: 0 0 14px; }
  dl div { border: 1px solid var(--line); border-radius: 14px; padding: 8px 10px; }
  dt { font-size: 0.875rem; color: var(--muted); }
  dd { margin: 0; }
  dt + dd { font-size: 1.4rem; font-weight: 800; }
  h3 { font-size: 1rem; }
  ol { list-style: none; margin: 8px 0 12px; padding: 0; display: grid; gap: 6px; }
  li { display: grid; grid-template-columns: 44px minmax(0, 1fr) 72px; gap: 10px; align-items: center; font-variant-numeric: tabular-nums; font-size: 0.875rem; }
  li strong { text-align: right; }
  .track { height: 12px; border-radius: 8px; background: var(--line); }
  .track span { display: block; height: 100%; border-radius: 8px; background: var(--muted); }
  .today { font-weight: 700; }
  .today .track span { background: var(--accent); }
</style>
