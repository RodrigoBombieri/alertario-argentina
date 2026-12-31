<script lang="ts">
  import type { Station } from '../lib/api';
  import { distance, meters, speed } from '../lib/format';
  import Badge from './Badge.svelte';
  import Sparkline from './Sparkline.svelte';

  let { station }: { station: Station } = $props();
  const left = $derived(distance(station));
</script>

<a href="#/estacion/{station.stationId}">
  <span class="who">
    <strong>{station.name}</strong>
    <span class="muted">{station.river} · {station.province}</span>
    <span class="state"><Badge state={station.state} />{#if left}<span class="muted">{left}</span>{/if}</span>
  </span>
  <span class="spark"><Sparkline values={station.trend} /></span>
  <span class="level">
    <strong>{meters(station.value)}</strong>
    <span class="muted">{speed(station.rate)}</span>
  </span>
</a>

<style>
  a { display: grid; grid-template-columns: minmax(0, 1fr) 96px 112px; gap: 14px; align-items: center; padding: 12px 8px; border-radius: 12px; }
  a:hover { background: var(--bg); }
  .who, .level { display: grid; justify-items: start; gap: 2px; }
  .state { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; }
  .level { justify-items: end; text-align: right; }
  .level strong { font-size: 1.15rem; }
  @media (max-width: 560px) {
    a { grid-template-columns: minmax(0, 1fr) auto; }
    .spark { display: none; }
  }
</style>
