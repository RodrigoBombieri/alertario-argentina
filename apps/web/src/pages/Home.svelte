<script lang="ts">
  import Icon from '../components/Icon.svelte';
  import Trend from '../components/Trend.svelte';
  import { stateIcon } from '../lib/icons';
  import PlaceSuggestions from '../components/PlaceSuggestions.svelte';
  import RowSkeleton from '../components/RowSkeleton.svelte';
  import StationRow from '../components/StationRow.svelte';
  import Waves from '../components/Waves.svelte';
  import { day, group, groupLabel, matches, meters, moment, severity, signed, type Group } from '../lib/format';
  import { heading } from '../lib/focus';
  import { panoramaHref, stationHref } from '../lib/links';
  import { app, refresh } from '../lib/store.svelte';

  const orders: Record<string, string> = {
    severity: 'Más críticas primero',
    change: 'Mayor subida en 24 h',
    name: 'Por nombre',
  };
  const tiles: Group[] = ['evacuation', 'alert', 'normal'];
  const filters = app.filters;

  let shown = $state(12);
  let panel = $state(false);
  let allRises = $state(false);

  const stations = $derived(app.overview?.stations ?? []);
  const byId = $derived(new Map(stations.map((s) => [s.stationId, s])));
  const rivers = $derived([...new Set(stations.map((s) => s.river))].sort((a, b) => a.localeCompare(b, 'es')));
  const filtered = $derived(
    stations
      .filter(
        (s) =>
          (!filters.river || s.river === filters.river) &&
          (!filters.group || group(s.state) === filters.group) &&
          matches(s, filters.query),
      )
      .sort((a, b) => {
        if (filters.order === 'change') return (b.change24h ?? -Infinity) - (a.change24h ?? -Infinity);
        if (filters.order === 'severity') return severity.indexOf(a.state) - severity.indexOf(b.state) || a.name.localeCompare(b.name, 'es');
        return a.name.localeCompare(b.name, 'es');
      }),
  );
  const favorites = $derived(app.favorites.flatMap((id) => byId.get(id) ?? []));
  const filtering = $derived(Boolean(filters.query.trim() || filters.river || filters.group));
  const count = (wanted: Group) => stations.filter((s) => group(s.state) === wanted).length;

  const items = $derived(app.ranking?.items ?? []);
  const rises = $derived(allRises ? items : items.slice(0, 3));

  const toList = () => document.getElementById('estaciones')?.scrollIntoView({ behavior: 'smooth' });

  function select(wanted: Group) {
    filters.group = filters.group === wanted ? '' : wanted;
    shown = 12;
    if (filters.group) toList();
  }

  function clear() {
    Object.assign(filters, { query: '', river: '', group: '' });
    shown = 12;
  }
</script>

<div class="stack">
  <section class="hero">
    <Waves />
    <form role="search" onsubmit={(event) => { event.preventDefault(); toList(); }}>
      <h1 {@attach heading}><label for="buscar">¿Qué río o ciudad querés ver?</label></h1>
      <span class="search"><Icon name="search" />
      <input id="buscar" type="search" placeholder="Ej.: Colón, Gualeguay, Santa Fe" autocomplete="off" bind:value={filters.query} oninput={() => (shown = 12)} /></span>
    </form>
    <p class="small">
      <Icon name="info" /> Datos sin validar. No es un aviso oficial.
      {#if app.overview}<br /><Icon name="clock" /> Consultados el {moment(app.overview.fetchedAt)}.{/if}
    </p>
  </section>

  <section aria-label="Estaciones por estado">
    <div class="tiles">
      {#each tiles as tile}
        <button class="panel tile" style:--state={groupLabel[tile].color} aria-pressed={filters.group === tile} onclick={() => select(tile)}>
          <strong>{app.overview ? count(tile) : '—'}</strong>
          <span><span class="icon"><Icon name={tile === 'other' ? 'outdated' : stateIcon[tile]} /></span> {groupLabel[tile].text}</span>
        </button>
      {/each}
    </div>
    {#if app.overview}
      <p class="now">Ahora hay <strong>{count('evacuation')}</strong> estaciones sobre evacuación y <strong>{count('alert')}</strong> sobre alerta.</p>
      <p class="more-link"><a class="textlink" href={panoramaHref}><Icon name="panorama" /> Ver el panorama <Icon name="next" /></a></p>
    {/if}
    <div class="other">
      <button class="link" aria-pressed={filters.group === 'other'} onclick={() => select('other')}>
        <Icon name="outdated" /><span>Otras: {app.overview ? count('other') : '—'} <span class="muted">(aguas bajas, sin nivel o sin datos)</span></span>
      </button>
    </div>
  </section>

  <div class="columns">
    <div class="stack">
      {#if favorites.length && !filtering}
        <section class="panel">
          <h2><Icon name="star" /> Tus favoritos</h2>
          <ul class="list">
            {#each favorites as station (station.stationId)}<li><StationRow {station} /></li>{/each}
          </ul>
        </section>
      {/if}

      <section class="panel" id="estaciones">
        <div class="head">
          <h2><Icon name="list" /> Estaciones</h2>
          <button class="btn toggle" aria-expanded={panel} onclick={() => (panel = !panel)}><Icon name="filter" /> Filtrar</button>
        </div>
        <div class={["filters", { open: panel }]}>
          <select class="field" aria-label="Río" bind:value={filters.river} onchange={() => (shown = 12)}>
            <option value="">Todos los ríos</option>
            {#each rivers as name}<option>{name}</option>{/each}
          </select>
          <select class="field" aria-label="Orden" bind:value={filters.order}>
            {#each Object.entries(orders) as [value, text]}<option {value}>{text}</option>{/each}
          </select>
        </div>
        {#if filtering || filters.order !== 'severity'}
          <ul class="chips" aria-label="Filtros activos">
            {#if filters.query.trim()}<li><button class="btn" onclick={() => (filters.query = '')}>«{filters.query.trim()}» ✕<span class="sr"> quitar búsqueda</span></button></li>{/if}
            {#if filters.group}<li><button class="btn" onclick={() => (filters.group = '')}>{groupLabel[filters.group].text} ✕<span class="sr"> quitar filtro</span></button></li>{/if}
            {#if filters.river}<li><button class="btn" onclick={() => (filters.river = '')}>{filters.river} ✕<span class="sr"> quitar río</span></button></li>{/if}
            {#if filters.order !== 'severity'}<li><button class="btn" onclick={() => (filters.order = 'severity')}>{orders[filters.order]} ✕<span class="sr"> quitar orden</span></button></li>{/if}
          </ul>
          <p class="muted" role="status">{filtered.length} {filtered.length === 1 ? 'estación' : 'estaciones'}</p>
        {/if}

        {#if app.overview}
          <ul class="list">
            {#each filtered.slice(0, shown) as station (station.stationId)}
              <li><StationRow {station} /></li>
            {/each}
          </ul>
          {#if !filtered.length}
            <p class="empty">No encontramos estaciones con eso. Probá con otro nombre o <button class="link" onclick={clear}>quitá los filtros</button>.</p>
            {#if !filters.river && !filters.group}<PlaceSuggestions query={filters.query} />{/if}
          {/if}
          {#if filtered.length > shown}
            <button class="btn primary more" onclick={() => (shown += 20)}><Icon name="down" /> Ver más ({filtered.length - shown})</button>
          {/if}
        {:else if app.failed}
          <p class="empty">Alturas no disponibles. <button class="link" onclick={refresh}>Reintentar</button></p>
        {:else}
          <RowSkeleton />
        {/if}
      </section>
    </div>

    <section class="panel">
      <h2><Icon name="trophy" /> Crecidas de la semana</h2>
      {#if app.ranking}
        <p class="muted">Del {day(app.ranking.from)} al {day(app.ranking.to)}. Mayor subida del nivel diario (cálculo propio).</p>
      {/if}
      {#if app.rankingFailed}
        <p class="muted" role="status">
          {app.ranking ? 'No se pudo actualizar; se muestra el último recibido.' : 'El ranking no está disponible ahora. Las alturas no se ven afectadas.'}
        </p>
      {/if}
      {#if app.ranking}
        <ol class="list">
          {#each rises as item, index (item.stationId)}
            {const now = $derived(byId.get(item.stationId))}
            <li>
              <a class="rise" href={stationHref(now ?? item)}>
                <span class="place">{index + 1}</span>
                <span class="who">
                  <strong>{item.stationName}</strong>
                  <span class="muted"><Icon name="river" /> {item.riverName} · máximo {meters(item.peakValue)} el {day(item.peakAt)}</span>
                  <span class="muted">{#if now}<Trend station={now} />{:else}Tendencia no disponible{/if}</span>
                </span>
                <strong>{signed(item.rise)}</strong>
              </a>
            </li>
          {:else}
            <li class="empty">No se registraron crecidas esta semana.</li>
          {/each}
        </ol>
        {#if items.length > 3}
          <button class="btn more" aria-expanded={allRises} onclick={() => (allRises = !allRises)}>
            <Icon name={allRises ? 'up' : 'down'} /> {allRises ? 'Ver menos' : `Ver las ${items.length}`}
          </button>
        {/if}
      {:else if !app.rankingFailed}
        <RowSkeleton rows={3} />
      {/if}
    </section>
  </div>
</div>

<style>
  ol { list-style: none; margin: 0; padding: 0; }
  form { display: grid; gap: 12px; margin-bottom: 10px; }
  input { width: 100%; min-height: 52px; border: 0; border-radius: 16px; padding: 12px 16px; font-size: 1.05rem; background: #fff; color: #0f2f3a; }
  input::placeholder { color: #54707b; }
  .hero input:focus-visible { outline: 3px solid #a5ebe6; }
  .tiles { display: grid; gap: 8px; grid-template-columns: repeat(3, minmax(0, 1fr)); }
  .tile { display: grid; justify-items: center; gap: 0; padding: 8px 4px; border-bottom: 4px solid var(--state); font-weight: 600; font-size: 0.875rem; }
  .tile strong { font-size: 1.75rem; line-height: 1.15; color: var(--state); }
  .icon { color: var(--state); }
  .tile[aria-pressed='true'] { background: color-mix(in srgb, var(--state) 12%, var(--surface)); border-color: var(--state); }
  .now { text-align: center; margin-top: 8px; }
  .more-link { display: flex; justify-content: center; text-align: center; }
  .more-link a { gap: 6px; }
  .search { position: relative; display: block; }
  .search :global(.i) { position: absolute; left: 16px; top: 50%; transform: translateY(-50%); width: 22px; height: 22px; color: #54707b; z-index: 1; pointer-events: none; }
  .search input { padding-left: 48px; }
  /* Very narrow phones: every tile stacks its icon, so the three look the same. */
  @media (max-width: 359px) {
    .tile > span { display: grid; justify-items: center; }
  }
  .other { display: flex; justify-content: center; }
  .link :global(.i) { margin-right: 6px; }
  .link { display: inline-block; border: 0; background: none; color: var(--accent); text-decoration: underline; padding: 0 4px; min-height: 44px; }
  .link[aria-pressed='true'] { font-weight: 800; }
  .columns { display: grid; gap: 16px; grid-template-columns: minmax(0, 1fr); align-items: start; }
  #estaciones { scroll-margin-top: 12px; }
  .head { display: flex; justify-content: space-between; align-items: center; gap: 12px; }
  .filters { display: none; flex-wrap: wrap; gap: 8px; margin-top: 10px; }
  .filters.open { display: flex; }
  .filters select { flex: 1 1 170px; }
  .chips { display: flex; flex-wrap: wrap; gap: 8px; list-style: none; margin: 10px 0 6px; padding: 0; }
  .empty { padding: 16px 0; }
  .more { width: 100%; margin-top: 12px; }
  .rise { display: grid; grid-template-columns: 30px minmax(0, 1fr) auto; gap: 10px; align-items: center; padding: 10px 2px; }
  .who { display: grid; min-width: 0; }
  .place { display: grid; place-items: center; width: 30px; height: 30px; border-radius: 50%; background: var(--soft); font-weight: 800; }
  .sr { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); }

  @media (min-width: 700px) {
    .toggle { display: none; }
    .filters { display: flex; }
    form { max-width: 640px; }
  }
  @media (min-width: 960px) {
    .columns { grid-template-columns: minmax(0, 3fr) minmax(0, 2fr); }
  }
</style>
