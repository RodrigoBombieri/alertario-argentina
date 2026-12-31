<script lang="ts">
  import Icon from './Icon.svelte';
  import { getRain, type Rain } from '../lib/api';
  import { day } from '../lib/format';

  let { id }: { id: string } = $props();
  let gauges = $state<Rain[]>([]);

  $effect(() => {
    let current = true;
    gauges = [];
    getRain(id).then(
      (result) => current && (gauges = result),
      () => {},
    );
    return () => (current = false);
  });

  const amount = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 1 });
</script>

{#if gauges.length}
  <details class="panel">
    <summary><h2><Icon name="rain" /> Lluvia aguas arriba</h2></summary>
    <p>Hasta {amount.format(Math.max(...gauges.map((g) => g.week)))} mm en 7 días.</p>
    <p class="muted">Pluviómetros hasta 150 km al norte. Es contexto: no toda esa lluvia llega a este río.</p>
    <table>
      <thead><tr><th><Icon name="pin" /> Lugar</th><th><Icon name="calendar" /> Último día</th><th><Icon name="rain" /> 7 días</th></tr></thead>
      <tbody>
        {#each gauges as gauge (gauge.name)}
          <tr>
            <td>{gauge.name}<br /><span class="muted">a {gauge.distanceKm} km</span></td>
            <td>{amount.format(gauge.lastDay)} mm<br /><span class="muted">{day(gauge.lastDayAt)}</span></td>
            <td><strong>{amount.format(gauge.week)} mm</strong></td>
          </tr>
        {/each}
      </tbody>
    </table>
  </details>
{/if}

<style>
  table { width: 100%; border-collapse: collapse; margin-top: 8px; font-variant-numeric: tabular-nums; }
  th, td { text-align: left; padding: 8px 6px; border-bottom: 1px solid var(--line); vertical-align: top; }
  th:not(:first-child), td:not(:first-child) { text-align: right; white-space: nowrap; }
</style>
