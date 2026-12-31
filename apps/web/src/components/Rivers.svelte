<script lang="ts">
  import Icon from './Icon.svelte';
  import { arrowIcon, stateIcon } from '../lib/icons';
  import type { State, Station } from '../lib/api';
  import { stateColor, stateLabel, trend } from '../lib/format';
  import { riversAtAGlance } from '../lib/rivers';

  let { stations, pick }: { stations: Station[]; pick: (river: string) => void } = $props();

  const rivers = $derived(riversAtAGlance(stations));
  const legend: State[] = ['evacuation', 'alert', 'normal', 'unrated', 'outdated'];
</script>

<section class="panel">
  <h2><Icon name="river" /> Ríos de un vistazo</h2>
  <p class="muted">Cada cuadro es una estación, de aguas arriba (izquierda) a aguas abajo.</p>
  <ul class="rivers">
    {#each rivers as river (river.name)}
      <li>
        <button onclick={() => pick(river.name)}>
          <strong class="with-icon"><Icon name="river" /> {river.name} <Icon name="next" /></strong>
          <span class="muted">{river.up} suben · {river.down} bajan · {river.flooded} sobre alerta o evacuación</span>
          <span class="cells" aria-hidden="true">
            {#each river.stations as s (s.stationId)}
              <span style:background={stateColor[s.state]} title="{s.name}: {stateLabel[s.state].text}">{#if trend(s).direction !== 'unknown'}<Icon name={arrowIcon[trend(s).direction as keyof typeof arrowIcon]} />{/if}</span>
            {/each}
          </span>
        </button>
      </li>
    {/each}
  </ul>
  <ul class="legend">
    {#each legend as state}<li class="with-icon" style:--color={stateColor[state]}><span class="key"><Icon name={stateIcon[state]} /></span>{stateLabel[state].text}</li>{/each}
    <li class="with-icon"><Icon name="arrowUp" /> sube <Icon name="arrowDown" /> baja <Icon name="equal" /> estable</li>
  </ul>
</section>

<style>
  ul { list-style: none; margin: 0; padding: 0; }
  .rivers { display: grid; gap: 8px; margin: 10px 0; }
  button { width: 100%; display: grid; gap: 2px; text-align: left; border: 1px solid var(--line); border-radius: 14px; background: none; color: inherit; padding: 10px; }
  .cells { display: flex; flex-wrap: wrap; gap: 3px; margin-top: 6px; }
  .cells :global(.i) { width: 13px; height: 13px; stroke-width: 3.5; }
  .cells > span { display: grid; place-items: center; width: 18px; height: 22px; border-radius: 4px; color: var(--surface); font-size: 0.875rem; font-weight: 800; }
  .legend { display: flex; flex-wrap: wrap; gap: 4px 14px; font-size: 0.875rem; color: var(--muted); }
  .key { display: inline-flex; color: var(--color); }
</style>
