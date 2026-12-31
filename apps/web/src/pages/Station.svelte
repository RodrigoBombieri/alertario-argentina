<script lang="ts">
  import Icon from '../components/Icon.svelte';
  import Trend from '../components/Trend.svelte';
  import Comparison from '../components/Comparison.svelte';
  import Badge from '../components/Badge.svelte';
  import ForecastPanel from '../components/Forecast.svelte';
  import Emergency from '../components/Emergency.svelte';
  import Gauge from '../components/Gauge.svelte';
  import LevelChart from '../components/LevelChart.svelte';
  import Rain from '../components/Rain.svelte';
  import Records from '../components/Records.svelte';
  import RiverProfile from '../components/RiverProfile.svelte';
  import Share from '../components/Share.svelte';
  import Waves from '../components/Waves.svelte';
  import { getForecast, getHistory, type Forecast, type History } from '../lib/api';
  import { meters, moment, stateLine, summary } from '../lib/format';
  import { heading } from '../lib/focus';
  import { homeHref } from '../lib/links';
  import { app, toggleFavorite } from '../lib/store.svelte';

  let { path, id }: { path?: string; id?: string } = $props();

  let days = $state(7);
  let history = $state<History | null>(null);
  let failed = $state(false);
  let attempt = $state(0);
  const points = $derived(history?.points);

  const station = $derived(app.overview?.stations.find((s) => (path ? s.path === path : s.stationId === id)));
  const series = $derived(station?.seriesId);
  const favorite = $derived(station ? app.favorites.includes(station.stationId) : false);

  let forecast = $state<Forecast | null>(null);
  let forecastFailed = $state(false);
  const forecastId = $derived(station?.hasForecast ? station.stationId : null);

  $effect(() => {
    const wanted = forecastId;
    forecast = null;
    forecastFailed = false;
    if (!wanted) return;
    let current = true;
    getForecast(wanted).then(
      (result) => current && (forecast = result),
      () => current && (forecastFailed = true),
    );
    return () => (current = false);
  });

  $effect(() => {
    void attempt;
    if (!series) return;
    let current = true;
    history = null;
    failed = false;
    getHistory(series, days).then(
      (result) => current && (history = result),
      () => current && (failed = true),
    );
    return () => (current = false);
  });
</script>

<div class="stack">
  <a class="textlink back" href={homeHref}><Icon name="back" /> Todas las estaciones</a>
  {#if station}
    <section class="hero">
      <Waves />
      <div class="title">
        <h1 {@attach heading}>{station.name}</h1>
        <button class="star" aria-pressed={favorite} aria-label={favorite ? 'Quitar de favoritos' : 'Guardar en favoritos'} onclick={() => toggleFavorite(station.stationId)}>
          <Icon name="star" />
        </button>
      </div>
      <p class="small with-icon"><Icon name="pin" /> Río {station.river.replace(/^Río /, '')}{station.reach ? ` · tramo ${station.reach}` : ''} · {station.province}</p>
      <p class="big">{meters(station.value)}</p>
      <p class="trend"><Trend {station} /></p>
      <p><Badge state={station.state} text={stateLine(station)} /></p>
      <p class="small with-icon"><Icon name="clock" /> Medido el {moment(station.observedAt)} (hora argentina)</p>
      <p class="small with-icon"><Icon name="source" /> Fuente: {station.source}. No es un aviso oficial.</p>
    </section>

    <p class="sentence">{summary(station)}</p>

    {#if station.state === 'alert' || station.state === 'evacuation'}<Emergency />{/if}

    {#if station.hasForecast}<ForecastPanel {forecast} failed={forecastFailed} />{/if}

    <div class="columns">
      <Gauge {station} />

      <section class="panel">
        <div class="head">
          <h2><Icon name="chart" /> Evolución del nivel</h2>
          <div role="group" aria-label="Período" class="ranges">
            {#each [[2, '48 h'], [7, '7 días'], [30, '30 días']] as [value, label]}
              <button class="btn" aria-pressed={days === value} onclick={() => (days = value as number)}>{label}</button>
            {/each}
          </div>
        </div>
        <div class="plot">
          {#if failed}
            <p>No se pudo cargar el historial. <button class="btn" onclick={() => attempt++}>Reintentar</button></p>
          {:else if !points}
            <span class="skeleton" style="height: 300px" aria-label="Cargando gráfico"></span>
          {:else if points.length === 0}
            <p class="muted">No hay lecturas en este período. Probá con uno más largo.</p>
          {:else}
            <LevelChart {points} cadence={history!.cadenceSeconds} alert={station.alertLevel} evacuation={station.evacuationLevel}
              forecast={days > 2 ? forecast?.points : undefined} />
          {/if}
        </div>
        {#if points?.length}
          <details class="table">
            <summary><Icon name="table" /> Lecturas en tabla</summary>
            <div class="scroll">
              <table>
                <thead><tr><th><Icon name="clock" /> Fecha y hora</th><th><Icon name="ruler" /> Altura</th></tr></thead>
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
    </div>

    <Share {station} />

    {#if station.state !== 'outdated'}<Comparison {station} />{/if}
    <RiverProfile {station} />
    <Records {station} />
    <Rain id={station.stationId} />

    {#if station.secondary}
      <details class="panel">
        <summary><h2><Icon name="source" /> Otra fuente</h2></summary>
        <p class="muted">{station.secondary.name}. Lectura diaria tal como se publica; puede tener errores de carga. No se usa en el ranking.</p>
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
        <a class="textlink" href={station.secondary.url} target="_blank" rel="noreferrer">Ver en el sitio original <Icon name="external" /></a>
      </details>
    {/if}
  {:else if app.overview}
    <p class="panel">No encontramos esa estación. <a class="textlink" href={homeHref}>Buscar otra</a></p>
  {:else if app.failed}
    <p class="panel">La estación no está disponible sin conexión. Volvé a intentar cuando tengas señal.</p>
  {:else}
    <span class="skeleton" style="height: 320px" aria-label="Cargando estación"></span>
    <span class="skeleton" style="height: 260px"></span>
  {/if}
</div>

<style>
  .back { gap: 6px; justify-self: start; margin: -8px 0 -12px; }
  .hero { display: grid; gap: 4px; justify-items: start; }
  .title { width: 100%; }
  .title { display: flex; align-items: start; justify-content: space-between; gap: 8px; }
  .star[aria-pressed='true'] :global(.i) { fill: currentColor; }
  .star :global(.i) { width: 22px; height: 22px; }
  .star { display: grid; place-items: center; padding: 0; flex: none; width: 44px; height: 44px; border: 1px solid rgb(255 255 255 / 0.4); border-radius: 50%; background: transparent; color: #fff; font-size: 1.4rem; line-height: 1; }
  .big { font-size: clamp(3.4rem, 16vw, 5rem); font-weight: 800; letter-spacing: -0.045em; line-height: 1.05; }
  .trend { font-size: 1.2rem; font-weight: 700; margin-bottom: 6px; }
  .hero .small { margin-top: 4px; }
  .sentence { font-size: 1.1rem; }
  .columns { display: grid; gap: 16px; grid-template-columns: minmax(0, 1fr); align-items: start; }
  .head { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 10px; margin-bottom: 12px; }
  .ranges { display: flex; gap: 6px; }
  .plot { min-height: 300px; }
  .table summary { min-height: 44px; display: list-item; padding-top: 10px; cursor: pointer; }
  .scroll { max-height: 300px; overflow: auto; }
  table { width: 100%; border-collapse: collapse; }
  th, td { text-align: left; padding: 8px 4px; border-bottom: 1px solid var(--line); }
  @media (min-width: 900px) {
    .columns { grid-template-columns: 300px minmax(0, 1fr); }
  }
</style>
