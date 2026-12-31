<script lang="ts">
  import Icon from './Icon.svelte';
  import Trend from './Trend.svelte';
  import { stateIcon } from '../lib/icons';
  import type { Station } from '../lib/api';
  import { meters, moment, stateColor, stateLine } from '../lib/format';
  import { stationHref } from '../lib/links';

  let { station }: { station: Station } = $props();
</script>

<a href={stationHref(station)}>
  <span class="who">
    <strong>{station.name}</strong>
    <span class="muted meta"><span class="with-icon nowrap"><Icon name="river" />{station.river}</span><span class="with-icon nowrap"><Icon name="clock" />{moment(station.observedAt)}</span></span>
  </span>
  <span class="level">
    <strong>{meters(station.value)}</strong>
    <span class="muted"><Trend {station} /></span>
  </span>
  <span class="state" style:color={stateColor[station.state]}>
    <Icon name={stateIcon[station.state]} /><span>{stateLine(station)}</span>
  </span>
</a>

<style>
  a { display: grid; grid-template-columns: minmax(0, 1fr) auto; column-gap: 12px; row-gap: 2px; align-items: start; padding: 12px 6px; border-radius: 12px; }
  a:hover { background: var(--bg); }
  .who, .level { display: grid; min-width: 0; }
  .who strong { overflow-wrap: anywhere; }
  .level { justify-items: end; text-align: right; max-width: 12rem; }
  .level strong { font-size: 1.35rem; line-height: 1.2; }
  .meta { display: flex; flex-wrap: wrap; column-gap: 10px; }
  .state > :global(.i) { margin-top: calc((1lh - 1.15em) / 2); }
  .state { display: flex; align-items: flex-start; gap: 6px; grid-column: 1 / -1; font-size: 0.875rem; font-weight: 700; }
  /* Very narrow phones: the trend gets its own line, under the name. */
  @media (max-width: 359px) {
    .level { display: contents; }
    .level strong { grid-column: 2; grid-row: 1; }
    .level > span { grid-column: 1 / -1; font-size: 0.875rem; }
  }
</style>
