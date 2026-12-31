<script lang="ts">
  import type { Station } from '../lib/api';
  import { meters, moment, stateColor, stateLabel, stateLine, trend } from '../lib/format';
  import { stationHref } from '../lib/links';

  let { station }: { station: Station } = $props();
</script>

<a href={stationHref(station)}>
  <span class="who">
    <strong>{station.name}</strong>
    <span class="muted">{station.river} · {moment(station.observedAt)}</span>
  </span>
  <span class="level">
    <strong>{meters(station.value)}</strong>
    <span class="muted">{trend(station).text}</span>
  </span>
  <span class="state" style:color={stateColor[station.state]}>
    <span aria-hidden="true">{stateLabel[station.state].icon}</span> {stateLine(station)}
  </span>
</a>

<style>
  a { display: grid; grid-template-columns: minmax(0, 1fr) auto; column-gap: 12px; row-gap: 2px; align-items: start; padding: 12px 6px; border-radius: 12px; }
  a:hover { background: var(--bg); }
  .who, .level { display: grid; min-width: 0; }
  .who strong { overflow-wrap: anywhere; }
  .level { justify-items: end; text-align: right; max-width: 12rem; }
  .level strong { font-size: 1.35rem; line-height: 1.2; }
  .state { grid-column: 1 / -1; font-size: 0.875rem; font-weight: 700; }
</style>
