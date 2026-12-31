<script lang="ts">
  import Icon from './Icon.svelte';
  import type { Station } from '../lib/api';
  import { meters, stateColor } from '../lib/format';
  import { scale, spread } from '../lib/map';

  let { station }: { station: Station } = $props();
  const height = 180;

  const marks = $derived(
    [
      { name: 'Evacuación', level: station.evacuationLevel, color: 'var(--critical)' },
      { name: 'Alerta', level: station.alertLevel, color: 'var(--warning)' },
    ].filter((mark): mark is { name: string; level: number; color: string } => mark.level !== null)
      .sort((a, b) => b.level - a.level),
  );
  const missing = $derived(
    [station.evacuationLevel === null && 'evacuación', station.alertLevel === null && 'alerta'].filter(Boolean),
  );
  const range = $derived(scale(station.value, marks.map((mark) => mark.level)));
  const low = $derived(range.low);
  const high = $derived(range.high);
  const y = (value: number) => height * (1 - (value - low) / (high - low || 1));
  const labels = $derived(spread(marks.map((mark) => y(mark.level)), 40, height));
</script>

<section class="panel">
  <h2><Icon name="ruler" /> Cuánto falta</h2>
  <div class="ruler" style:height="{height}px" role="img"
    aria-label="Hoy {meters(station.value)}. {marks.map((m) => `${m.name}: ${meters(m.level)}`).join('. ')}">
    <span class="now" style:top="{y(station.value)}px">Hoy<br /><strong>{meters(station.value)}</strong></span>
    <span class="track">
      <span class="fill" style:height="{height - y(station.value)}px" style:background={stateColor[station.state]}></span>
      {#each marks as mark}
        <span class="mark" style:top="{y(mark.level)}px" style:background={mark.color}></span>
      {/each}
      <span class="today" style:top="{y(station.value)}px"></span>
    </span>
    {#each marks as mark, i}
      <span class="label" style:top="{labels[i]}px" style:border-color={mark.color}>{mark.name}<br /><strong>{meters(mark.level)}</strong></span>
    {/each}
  </div>
  {#if missing.length}
    <p class="muted">Nivel de {missing.join(' y de ')}: No disponible.</p>
  {/if}
  <p class="muted">Las alturas se miden desde el cero de esta escala; no son la profundidad del río.{low > 0 ? ` La regla empieza en ${meters(low)}.` : ''}</p>
</section>

<style>
  .ruler { position: relative; display: grid; grid-template-columns: 1fr 22px 1fr; column-gap: 14px; margin: 26px 0 26px; font-size: 0.875rem; line-height: 1.2; }
  .track { grid-column: 2; position: relative; border-radius: 99px; background: var(--line); }
  .fill { position: absolute; bottom: 0; left: 0; right: 0; border-radius: 99px; }
  .mark { position: absolute; left: -7px; right: -7px; height: 3px; margin-top: -1px; border-radius: 3px; box-shadow: 0 0 0 1px var(--surface); }
  .today { position: absolute; left: -12px; right: -2px; height: 3px; margin-top: -1px; background: var(--ink); box-shadow: 0 0 0 1px var(--surface); }
  .now, .label { position: absolute; transform: translateY(-50%); white-space: nowrap; }
  .now { right: calc(50% + 25px); text-align: right; }
  .label { left: calc(50% + 25px); border-left: 4px solid; padding-left: 8px; }
  strong { font-size: 1.05rem; }
</style>
