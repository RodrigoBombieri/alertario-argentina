<script lang="ts">
  import type { Station } from '../lib/api';
  import { meters, stateColor } from '../lib/format';

  let { station, labels = false }: { station: Station; labels?: boolean } = $props();

  // Where the river stands against its published levels. Nothing is drawn without them.
  const marks = $derived(
    [
      { name: 'Alerta', level: station.alertLevel, color: 'var(--warning)' },
      { name: 'Evacuación', level: station.evacuationLevel, color: 'var(--critical)' },
    ].filter((mark): mark is { name: string; level: number; color: string } => mark.level !== null),
  );
  const low = $derived(Math.min(0, station.value));
  const high = $derived(Math.max(station.value, ...marks.map((mark) => mark.level)) * 1.12);
  const at = (value: number) => Math.min(Math.max(((value - low) / (high - low || 1)) * 100, 0), 100);
</script>

{#if marks.length}
  <div class="meter" role="img" aria-label="{meters(station.value)}; {marks.map((m) => `${m.name} ${meters(m.level)}`).join(', ')}">
    <div class="track">
      <div class="fill" style:width="{at(station.value)}%" style:background={stateColor[station.state]}></div>
      {#each marks as mark}
        <span class="mark" style:left="{at(mark.level)}%" style:background={mark.color}></span>
      {/each}
    </div>
    {#if labels}
      <ul>
        {#each marks as mark}
          <li><span style:background={mark.color}></span>{mark.name} {meters(mark.level)}</li>
        {/each}
      </ul>
    {/if}
  </div>
{/if}

<style>
  .track { position: relative; height: 8px; border-radius: 8px; background: var(--line); }
  .fill { height: 100%; border-radius: 8px; }
  .mark { position: absolute; top: -3px; width: 3px; height: 14px; border-radius: 3px; transform: translateX(-50%); box-shadow: 0 0 0 2px var(--surface); }
  ul { display: flex; flex-wrap: wrap; gap: 16px; list-style: none; padding: 0; margin: 10px 0 0; font-size: 0.8rem; color: var(--muted); }
  li span { display: inline-block; width: 10px; height: 10px; border-radius: 3px; margin-right: 6px; }
</style>
