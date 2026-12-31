<script lang="ts">
  import Badge from '../components/Badge.svelte';
  import Emergency from '../components/Emergency.svelte';
  import Meter from '../components/Meter.svelte';
  import Rain from '../components/Rain.svelte';
  import Records from '../components/Records.svelte';
  import RiverProfile from '../components/RiverProfile.svelte';
  import Share from '../components/Share.svelte';
  import Waves from '../components/Waves.svelte';
  import LevelChart from '../components/LevelChart.svelte';
  import { getHistory, type Reading } from '../lib/api';
  import { distance, meters, moment, signed, speed } from '../lib/format';
  import { app, toggleFavorite } from '../lib/store.svelte';

  let { id }: { id: string } = $props();

  let days = $state(7);
  let points = $state<Reading[] | null>(null);
  let failed = $state(false);

  const station = $derived(app.overview?.stations.find((s) => s.stationId === id));
  const series = $derived(station?.seriesId);
  const favorite = $derived(app.favorites.includes(id));

  $effect(() => {
    if (!series) return;
    let current = true;
    points = null;
    failed = false;
    getHistory(series, days).then(
      (result) => current && (points = result),
      () => current && (failed = true),
    );
    return () => (current = false);
  });
</script>

{#if station}
  <div class="stack">
    <a class="back" href="#/">← Volver</a>
    <section class="hero">
      <Waves />
      <p class="eyebrow">{station.river} · {station.province}</p>
      <h1>{station.name}</h1>
      <p class="big">{meters(station.value)}</p>
      <p>Medido el {moment(station.observedAt)} (hora argentina)</p>
      <p>{station.source}</p>
    </section>

    <div class="actions">
      <span><Badge state={station.state} /> {#if distance(station)}<strong>{distance(station)}</strong>{/if}</span>
      <span class="buttons">
        <button class="field" aria-pressed={favorite} onclick={() => toggleFavorite(id)}>
          {favorite ? '★ En favoritos' : '☆ Favorito'}
        </button>
        <Share {station} />
      </span>
    </div>

    {#if station.state === 'alert' || station.state === 'evacuation'}<Emergency />{/if}

    <section class="facts">
      <div class="panel"><span class="muted">Velocidad{station.rate ? ` (últimas ${station.rate.hours} h)` : ''}</span><strong>{speed(station.rate)}</strong></div>
      <div class="panel"><span class="muted">Cambio en 24 h</span><strong>{station.change24h === null ? 'No disponible' : signed(station.change24h)}</strong></div>
      <div class="panel"><span class="muted">Nivel de alerta</span><strong>{station.alertLevel === null ? 'No informado' : meters(station.alertLevel)}</strong></div>
      <div class="panel"><span class="muted">Nivel de evacuación</span><strong>{station.evacuationLevel === null ? 'No informado' : meters(station.evacuationLevel)}</strong></div>
    </section>

    {#if station.alertLevel !== null || station.evacuationLevel !== null}
      <section class="panel"><Meter {station} labels /></section>
    {/if}

    <section class="panel">
      <div class="head">
        <h2>Evolución del nivel</h2>
        <div role="group" aria-label="Período">
          {#each [[2, '48 h'], [7, '7 días'], [30, '30 días']] as [value, label]}
            <button class="range" aria-pressed={days === value} onclick={() => (days = value as number)}>{label}</button>
          {/each}
        </div>
      </div>
      {#if failed}
        <p class="muted">No se pudo cargar el historial.</p>
      {:else if !points}
        <p class="muted">Cargando…</p>
      {:else if points.length === 0}
        <p class="muted">No hay lecturas en este período.</p>
      {:else}
        <LevelChart {points} alert={station.alertLevel} evacuation={station.evacuationLevel} />
        {#if station.alertLevel === null && station.evacuationLevel === null}
          <p class="muted">Esta estación no tiene niveles de alerta ni de evacuación publicados, por eso el gráfico no los marca.</p>
        {/if}
        <details>
          <summary>Lecturas en tabla</summary>
          <div class="scroll">
            <table>
              <thead><tr><th>Fecha y hora</th><th>Altura</th></tr></thead>
              <tbody>
                {#each points.slice(-200).reverse() as point}
                  <tr><td>{moment(point.observedAt)}</td><td>{meters(point.value)}</td></tr>
                {/each}
              </tbody>
            </table>
          </div>
        </details>
      {/if}
    </section>

    <RiverProfile {station} />
    <Records {station} />
    <Rain {id} />

    {#if station.secondary}
      <details class="panel">
        <summary><strong>Otra fuente: {station.secondary.name}</strong> <span class="muted">{meters(station.secondary.readings[station.secondary.readings.length - 1].value)}</span></summary>
        <p class="muted">Lectura diaria tal como se publica; puede tener errores de carga. No se usa en el ranking.</p>
        <div class="scroll">
          <table>
            <thead><tr><th>Fecha</th><th>Altura</th></tr></thead>
            <tbody>
              {#each station.secondary.readings.slice(-7).reverse() as reading}
                <tr><td>{reading.date.split('-').reverse().join('/')}</td><td>{meters(reading.value)}</td></tr>
              {/each}
            </tbody>
          </table>
        </div>
        <p><a class="back" href={station.secondary.url} target="_blank" rel="noreferrer">Ver en el sitio original ↗</a></p>
      </details>
    {/if}
  </div>
{:else}
  <p class="panel">{app.overview ? 'Estación no encontrada.' : 'Cargando…'} <a href="#/">Volver al inicio</a></p>
{/if}

<style>
  .buttons { display: flex; flex-wrap: wrap; gap: 8px; }
  .back { color: var(--accent); font-weight: 700; }
  .big { font-size: clamp(3rem, 9vw, 5rem); font-weight: 800; letter-spacing: -0.045em; line-height: 1; margin-bottom: 14px; }
  .hero p.big { color: #fff; }
  .actions { display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; }
  .facts { display: grid; gap: 12px; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); }
  .facts .panel { display: grid; }
  .facts strong { font-size: 1.6rem; letter-spacing: -0.02em; }
  .head { display: flex; justify-content: space-between; flex-wrap: wrap; gap: 10px; margin-bottom: 16px; }
  .range { border: 1px solid var(--line); background: var(--surface); border-radius: 99px; padding: 4px 14px; margin-left: 6px; }
  .range[aria-pressed='true'] { background: var(--accent); border-color: var(--accent); color: var(--on-accent); }
  section details { margin-top: 12px; }
  @media (max-width: 560px) {
    .facts { grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 8px; }
    .facts .panel { padding: 12px; }
    .facts strong { font-size: 1.15rem; }
  }
  .scroll { max-height: 300px; overflow: auto; }
  table { width: 100%; border-collapse: collapse; font-variant-numeric: tabular-nums; }
  th, td { text-align: left; padding: 6px 4px; border-bottom: 1px solid var(--line); }
</style>
