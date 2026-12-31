<script lang="ts">
  import type { Forecast } from '../lib/api';
  import { day, forecastExpired, meters } from '../lib/format';

  let { forecast, failed }: { forecast: Forecast | null; failed: boolean } = $props();

  const expired = $derived(forecast?.issuedAt ? forecastExpired(forecast.issuedAt, forecast.points, Date.now()) : false);
</script>

<section class="panel">
  <h2>Qué viene</h2>
  <p class="tag">Pronóstico oficial del INA</p>
  {#if failed || (forecast && !forecast.issuedAt)}
    <p>No disponible.</p>
  {:else if !forecast}
    <span class="skeleton" style="height: 90px" aria-label="Cargando pronóstico"></span>
  {:else}
    {#if expired}<p class="expired" role="status">Pronóstico vencido: el INA no publicó uno nuevo.</p>{/if}
    <ul>
      {#each forecast.points as point}
        <li>
          <span>Para el {day(point.at)}</span>
          <strong>{meters(point.value)}</strong>
          <span class="muted">{point.low !== null && point.high !== null ? `rango ${meters(point.low)} a ${meters(point.high)}` : 'rango no disponible'}</span>
        </li>
      {/each}
    </ul>
    <p class="muted">Emitido el {day(forecast.issuedAt!)}. El rango es el que publica el INA, sin probabilidad declarada.</p>
  {/if}
  {#if forecast}<a class="textlink" href={forecast.sourceUrl} target="_blank" rel="noreferrer">Ver en el INA ↗</a>{/if}
</section>

<style>
  .tag { justify-self: start; display: inline-block; margin: 6px 0; padding: 2px 10px; border: 1px dashed var(--ink); border-radius: 99px; font-size: 0.875rem; font-weight: 700; }
  ul { list-style: none; margin: 6px 0 10px; padding: 0; display: grid; gap: 8px; }
  li { display: grid; grid-template-columns: minmax(0, 1fr) auto; column-gap: 12px; border-bottom: 1px solid var(--line); padding-bottom: 8px; }
  li strong { font-size: 1.3rem; }
  li .muted { grid-column: 1 / -1; }
  .expired { font-weight: 700; color: var(--warning); }
</style>
