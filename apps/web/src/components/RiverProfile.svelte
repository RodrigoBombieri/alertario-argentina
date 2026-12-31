<script lang="ts">
  import Icon from './Icon.svelte';
  import Trend from './Trend.svelte';
  import { stateIcon } from '../lib/icons';
  import type { Station } from '../lib/api';
  import { meters, stateColor, stateLabel } from '../lib/format';
  import { stationHref } from '../lib/links';
  import { app } from '../lib/store.svelte';

  let { station }: { station: Station } = $props();

  // Only rivers flowing north to south here, where latitude gives the order.
  const southward = ['Gualeguay', 'Uruguay', 'Paraná Inferior', 'Paraguay'];
  const stretch = ({ river, reach }: Station) => (reach ? `${river} ${reach}` : river);
  const reach = $derived(
    southward.includes(stretch(station))
      ? (app.overview?.stations ?? [])
          .filter((s) => stretch(s) === stretch(station))
          .sort((a, b) => b.latitude - a.latitude)
      : [],
  );
</script>

{#if reach.length > 1}
  <details class="panel">
    <summary><h2><Icon name="river" /> El río aguas arriba y abajo</h2></summary>
    <p class="muted">Aguas arriba primero. Cada escala tiene su propio cero: las alturas no se comparan entre sí.</p>
    <ol>
      {#each reach as item (item.stationId)}
        <li style:--state={stateColor[item.state]}>
          <a href={stationHref(item)} aria-current={item.stationId === station.stationId ? 'true' : undefined} title={stateLabel[item.state].text}>
            <span><span class="icon"><Icon name={stateIcon[item.state]} /></span> {item.name}<span class="sr">, {stateLabel[item.state].text}</span></span>
            <span class="muted"><Trend station={item} /></span>
            <strong>{meters(item.value)}</strong>
          </a>
        </li>
      {/each}
    </ol>
  </details>
{/if}

<style>
  ol { list-style: none; margin: 12px 0 0; padding: 0; }
  a { min-height: 44px; }
  li { position: relative; border-left: 3px solid var(--accent); padding-left: 14px; margin-left: 6px; }
  li::before { content: ''; position: absolute; left: -8px; top: 50%; width: 13px; height: 13px; border-radius: 50%; background: var(--state); transform: translateY(-50%); }
  a { display: grid; grid-template-columns: minmax(0, 1fr) auto 72px; gap: 12px; align-items: center; padding: 8px 10px; border-radius: 10px; }
  a:hover, a[aria-current] { background: var(--soft); }
  a[aria-current] { font-weight: 700; }
  strong { text-align: right; }
  .icon { color: var(--state); }
  @media (max-width: 560px) {
    a { grid-template-columns: minmax(0, 1fr) auto; row-gap: 0; }
    a > .muted { grid-row: 2; }
    strong { grid-column: 2; grid-row: 1; }
  }
  .sr { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); }
</style>
