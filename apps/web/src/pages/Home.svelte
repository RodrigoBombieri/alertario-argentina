<script lang="ts">
  import StationRow from '../components/StationRow.svelte';
  import Waves from '../components/Waves.svelte';
  import type { State } from '../lib/api';
  import { day, meters, moment, plain, severity, signed, stateColor, stateLabel } from '../lib/format';
  import { app } from '../lib/store.svelte';

  let query = $state('');
  let river = $state('');
  let status = $state<State | ''>('');
  let order = $state('severity');
  let shown = $state(12);

  const stations = $derived(app.overview?.stations ?? []);
  const rivers = $derived([...new Set(stations.map((s) => s.river))].sort());
  const filtered = $derived(
    stations
      .filter(
        (s) =>
          (!river || s.river === river) &&
          (!status || s.state === status) &&
          plain(`${s.name} ${s.river} ${s.province}`).includes(plain(query.trim())),
      )
      .sort((a, b) => {
        if (order === 'change') return (b.change24h ?? -Infinity) - (a.change24h ?? -Infinity);
        if (order === 'severity') return severity.indexOf(a.state) - severity.indexOf(b.state) || a.name.localeCompare(b.name, 'es');
        return a.name.localeCompare(b.name, 'es');
      }),
  );
  const count = (state: State) => stations.filter((s) => s.state === state).length;
  const items = $derived(app.ranking?.items ?? []);
  const largest = $derived(items[0]?.rise ?? 1);
  const tiles: State[] = ['evacuation', 'alert', 'normal'];

  function select(state: State) {
    status = status === state ? '' : state;
    shown = 12;
    document.getElementById('estaciones')?.scrollIntoView({ behavior: 'smooth' });
  }
</script>

<div class="stack">
  <section class="hero">
    <Waves />
    <h1>Altura de los ríos hoy</h1>
    <p>Alturas de los ríos argentinos medidas por Prefectura Naval y sensores de la Red Hidrológica Nacional.</p>
    {#if app.overview}
      <p class="updated">{stations.length} estaciones · datos consultados el {moment(app.overview.fetchedAt)}</p>
    {/if}
  </section>

  <section class="tiles" aria-label="Filtrar por estado">
    {#each tiles as state}
      <button class="panel tile" style:--state={stateColor[state]} aria-pressed={status === state} onclick={() => select(state)}>
        <strong>{app.overview ? count(state) : '—'}</strong>
        <span class="muted"><span class="icon" aria-hidden="true">{stateLabel[state].icon}</span> {stateLabel[state].text}</span>
      </button>
    {/each}
  </section>

  <div class="columns">
    <section class="panel">
      <h2>Crecidas de la semana</h2>
      {#if app.ranking}
        <p class="muted">Del {day(app.ranking.from)} al {day(app.ranking.to)} · mayor subida del nivel diario · se actualiza cada día</p>
      {/if}
      <ol class="list">
        {#each items as item, index (item.stationId)}
          <li>
            <a class="rise" href="#/estacion/{item.stationId}">
              <span class="place">{index + 1}</span>
              <span class="who">
                <strong>{item.stationName}</strong>
                <span class="muted">{item.riverName} · {meters(item.fromValue)} → {meters(item.toValue)}</span>
                <span class="bar" style:width="{(item.rise / largest) * 100}%"></span>
              </span>
              <strong>{signed(item.rise)}</strong>
            </a>
          </li>
        {:else}
          <li class="muted">{app.ranking ? 'No se registraron crecidas esta semana.' : 'Cargando…'}</li>
        {/each}
      </ol>
    </section>

    <section class="panel" id="estaciones">
      <h2>Estaciones</h2>
      <div class="filters">
        <input class="field" type="search" placeholder="Buscar estación, río o provincia" aria-label="Buscar" bind:value={query} oninput={() => (shown = 12)} />
        <select class="field" aria-label="Río" bind:value={river} onchange={() => (shown = 12)}>
          <option value="">Todos los ríos</option>
          {#each rivers as name}<option>{name}</option>{/each}
        </select>
        <select class="field" aria-label="Orden" bind:value={order}>
          <option value="severity">Más críticas primero</option>
          <option value="change">Mayor subida en 24 h</option>
          <option value="name">Por nombre</option>
        </select>
      </div>
      {#if status}
        <p class="muted">Solo «{stateLabel[status].text}» ({filtered.length}). <button class="link" onclick={() => (status = '')}>Quitar filtro</button></p>
      {/if}
      <ul class="list">
        {#each filtered.slice(0, shown) as station (station.stationId)}
          <li><StationRow {station} /></li>
        {:else}
          <li class="muted">{app.overview ? 'No hay estaciones con esos filtros.' : 'Cargando…'}</li>
        {/each}
      </ul>
      {#if filtered.length > shown}
        <button class="more" onclick={() => (shown += 20)}>Ver más ({filtered.length - shown})</button>
      {/if}
    </section>
  </div>
</div>

<style>
  ol { list-style: none; margin: 0; padding: 0; }
  .updated { font-size: 0.8rem; margin-top: 14px; opacity: 0.85; }
  .tiles { display: grid; gap: 14px; grid-template-columns: repeat(3, minmax(0, 1fr)); margin: -52px clamp(8px, 3vw, 36px) 0; position: relative; z-index: 2; }
  .tile { display: flex; align-items: center; gap: 12px; text-align: left; padding-block: 12px; border-bottom: 4px solid var(--state); }
  .tile strong { font-size: 2.1rem; line-height: 1.1; color: var(--state); letter-spacing: -0.03em; }
  .icon { color: var(--state); }
  .tile[aria-pressed='true'] { background: color-mix(in srgb, var(--state) 10%, var(--surface)); border-color: var(--state); }
  #estaciones { scroll-margin-top: 80px; }
  .columns { display: grid; gap: 18px; grid-template-columns: minmax(0, 2fr) minmax(0, 3fr); align-items: start; }
  .rise { display: grid; grid-template-columns: 34px minmax(0, 1fr) auto; gap: 12px; align-items: center; padding: 11px 4px; }
  .rise:hover strong { color: var(--accent); }
  .who { display: grid; min-width: 0; }
  .place { display: grid; place-items: center; width: 34px; height: 34px; border-radius: 50%; background: var(--soft); color: var(--accent); font-weight: 800; }
  .bar { height: 4px; border-radius: 4px; background: var(--accent); margin-top: 4px; }
  .filters { display: flex; flex-wrap: wrap; gap: 10px; margin: 12px 0; }
  .filters input { flex: 1 1 100%; }
  .filters select { flex: 1 1 170px; }
  .more { width: 100%; margin-top: 12px; border: 0; border-radius: 14px; background: var(--accent); color: var(--on-accent); font-weight: 700; padding: 12px; }
  .link { border: 0; background: none; color: var(--accent); text-decoration: underline; padding: 0; }
  @media (max-width: 900px) {
    .columns { grid-template-columns: minmax(0, 1fr); }
  }
  @media (max-width: 760px) {
    .tiles { margin-inline: 8px; gap: 8px; }
    .tile { display: grid; gap: 2px; align-content: start; padding: 10px; }
  }
</style>
