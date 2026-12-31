<script lang="ts">
  import type { Station } from '../lib/api';
  import { levelChanges, levelLabel } from '../lib/changes';
  import { meters, stateColor, trend } from '../lib/format';
  import { stationHref } from '../lib/links';

  let { stations }: { stations: Station[] } = $props();

  let all = $state(false);
  const changes = $derived(levelChanges(stations));
  const directions = $derived(stations.filter((s) => s.state !== 'outdated').map((s) => trend(s).direction));
  const count = (wanted: string) => directions.filter((d) => d === wanted).length;
</script>

<section class="panel">
  <h2>Qué cambió en las últimas 24 h</h2>
  <p>▲ {count('up')} suben · ▼ {count('down')} bajan · ● {count('stable')} estables</p>
  <p class="muted">Cruces de niveles de alerta o evacuación (cálculo propio).</p>
  <ul>
    {#each all ? changes : changes.slice(0, 3) as { station, from, to } (station.stationId)}
      <li>
        <a href={stationHref(station)}>
          <span class="levels">{levelLabel[from]} → <strong style:color={to === 'none' ? 'var(--accent)' : stateColor[to]}>{levelLabel[to]}</strong></span>
          <span><strong>{station.name}</strong> <span class="muted">· {station.river}</span></span>
          <span class="muted">{meters(station.value)} · {trend(station).text}</span>
        </a>
      </li>
    {:else}
      <li class="muted">Ninguna estación cruzó un nivel.</li>
    {/each}
  </ul>
  {#if changes.length > 3}
    <button class="btn more" aria-expanded={all} onclick={() => (all = !all)}>{all ? 'Ver menos' : `Ver los ${changes.length} cambios`}</button>
  {/if}
</section>

<style>
  ul { list-style: none; margin: 8px 0 0; padding: 0; }
  li { border-top: 1px solid var(--line); }
  li.muted { padding: 10px 0; }
  a { display: grid; padding: 10px 2px; min-height: 44px; }
  .levels { font-size: 0.875rem; }
  .more { width: 100%; margin-top: 8px; }
</style>
