<script lang="ts">
  import Icon from '../components/Icon.svelte';
  import Trend from '../components/Trend.svelte';
  import { arrowIcon, iconElement, stateIcon, type IconName } from '../lib/icons';
  import L from 'leaflet';
  import 'leaflet/dist/leaflet.css';
  import { onMount } from 'svelte';
  import Badge from '../components/Badge.svelte';
  import type { State, Station } from '../lib/api';
  import { day, group, groupLabel, matches, meters, moment, severity, stateLabel, stateLine, trend, type Group } from '../lib/format';
  import { heading } from '../lib/focus';
  import { stationHref } from '../lib/links';
  import { labelled } from '../lib/map';
  import { app, refresh } from '../lib/store.svelte';

  // The base map is always light, so markers use fixed colours.
  const colors: Record<State, string> = {
    evacuation: '#b81f1f', alert: '#9a4f04', normal: '#066d74', low: '#725618', unrated: '#4c6175', outdated: '#596a70',
  };
  const groups = Object.keys(groupLabel) as Group[];
  // From this zoom on every station shows its height.
  const detailZoom = 11;

  let element: HTMLDivElement;
  let map = $state<L.Map | null>(null);
  let layer: L.LayerGroup;
  let zoom = $state(6);
  let hidden = $state<Group[]>([]);
  let selectedId = $state<string | null>(null);
  let query = $state('');

  const stations = $derived((app.overview?.stations ?? []).filter((s) => !hidden.includes(group(s.state))));
  const found = $derived(query.trim() ? (app.overview?.stations ?? []).filter((s) => matches(s, query)).slice(0, 6) : []);
  const selected = $derived(app.overview?.stations.find((s) => s.stationId === selectedId));

  onMount(() => {
    const view = L.map(element, { zoomSnap: 0.5 }).setView([-30.5, -58.8], 6);
    L.tileLayer('https://wms.ign.gob.ar/geoserver/gwc/service/tms/1.0.0/capabaseargenmap@EPSG%3A3857@png/{z}/{x}/{-y}.png', {
      attribution: '© Instituto Geográfico Nacional · Argenmap',
      maxZoom: 16,
    }).addTo(view);
    layer = L.layerGroup().addTo(view);
    view.on('zoomend', () => (zoom = view.getZoom()));
    view.on('click', () => (selectedId = null));
    map = view;
    return () => view.remove();
  });

  // Leaflet markers are focusable but only a popup reacts to Enter, so it is wired here.
  function activate(marker: L.Marker, action: () => void) {
    marker.on('click', action).on('keypress', (event) => {
      if ((event as L.LeafletKeyboardEvent).originalEvent.key === 'Enter') action();
    });
    return marker;
  }

  function icon(className: string, color: string, first: IconName, text: string, last: IconName | null, size: [number, number]) {
    const pin = document.createElement('span');
    pin.className = className;
    pin.style.setProperty('--pin', color);
    pin.append(iconElement(first), ...(text ? [text] : []), ...(last ? [iconElement(last)] : []));
    return L.divIcon({ html: pin, className: 'pin-box', iconSize: size });
  }

  // Frame every station once, when the first data arrives.
  let framed = false;
  $effect(() => {
    const all = app.overview?.stations;
    if (!map || framed || !all?.length) return;
    framed = true;
    map.fitBounds(L.latLngBounds(all.map((s) => [s.latitude, s.longitude])), { padding: [24, 24] });
  });

  $effect(() => {
    if (!map) return;
    const view = map;
    layer.clearLayers();
    // The most critical come first, so they get the labels and are drawn on top.
    const sorted = [...stations].sort((a, b) => severity.indexOf(a.state) - severity.indexOf(b.state));
    const room = labelled(sorted.map((station) => view.project([station.latitude, station.longitude], zoom)));
    for (const [i, station] of sorted.entries()) {
      const label = room[i] || zoom >= detailZoom;
      const old = station.state === 'outdated';
      const shape = stateIcon[station.state];
      const { direction } = trend(station);
      const name = `${station.name}, río ${station.river}: ${meters(station.value)}, ${trend(station).text}, ${stateLabel[station.state].text}`;
      const marker = L.marker([station.latitude, station.longitude], {
        icon: label
          ? icon(old ? 'map-pin map-old' : 'map-pin', colors[station.state],
              shape, `${meters(station.value)}${old ? ` · ${day(station.observedAt)}` : ''}`,
              old || direction === 'unknown' ? null : arrowIcon[direction], [old ? 140 : 104, 44])
          : icon(old ? 'map-dot map-old' : 'map-dot', colors[station.state], shape, '', null, [28, 28]),
        title: name,
        zIndexOffset: (sorted.length - i) * 1000,
      });
      activate(marker, () => (selectedId = station.stationId)).addTo(layer);
    }
  });

  function goTo(station: Station) {
    hidden = hidden.filter((g) => g !== group(station.state));
    selectedId = station.stationId;
    query = '';
    map?.setView([station.latitude, station.longitude], detailZoom);
  }

  const toggle = (wanted: Group) =>
    (hidden = hidden.includes(wanted) ? hidden.filter((g) => g !== wanted) : [...hidden, wanted]);
</script>

<div class="stack">
  <h1 {@attach heading}><Icon name="map" /> Mapa de estaciones</h1>
  <form class="search" role="search" onsubmit={(event) => { event.preventDefault(); if (found[0]) goTo(found[0]); }}>
    <input class="field" type="search" aria-label="Buscar en el mapa" placeholder="Buscar ciudad o río" autocomplete="off" bind:value={query} />
    {#if query.trim()}
      <ul class="panel results">
        {#each found as station (station.stationId)}
          <li><button type="button" onclick={() => goTo(station)}><Icon name="pin" /> {station.name} <span class="muted">· {station.river}</span></button></li>
        {:else}
          <li class="muted">No encontramos esa estación.</li>
        {/each}
      </ul>
    {/if}
  </form>
  <div class="filters" role="group" aria-label="Estados que se muestran">
    {#each groups as name}
      <button class="btn" aria-pressed={!hidden.includes(name)} onclick={() => toggle(name)}>
        <Icon name={name === 'other' ? 'outdated' : stateIcon[name]} /> {groupLabel[name].text}
      </button>
    {/each}
  </div>
  {#if !app.overview}
    <p class="panel">{app.failed ? 'Las alturas no están disponibles.' : 'Cargando alturas…'}
      {#if app.failed}<button class="btn" onclick={refresh}>Reintentar</button>{/if}</p>
  {/if}
  <div class="panel map">
    <div bind:this={element}></div>
    {#if selected}
      <section class="card panel" aria-label="Estación {selected.name}" tabindex="-1" {@attach (node: HTMLElement) => node.focus()}>
        <button class="close btn" aria-label="Cerrar" onclick={() => (selectedId = null)}><Icon name="close" /></button>
        <h2><Icon name="pin" /> {selected.name}</h2>
        <p class="muted with-icon"><Icon name="river" /> Río {selected.river}</p>
        <p><strong class="value">{meters(selected.value)}</strong> <Trend station={selected} /></p>
        <p><Badge state={selected.state} text={stateLine(selected)} /></p>
        <p class="muted"><Icon name="clock" /> Medido el {moment(selected.observedAt)}. {selected.source}. No es un aviso oficial.</p>
        <a class="btn primary" href={stationHref(selected)}>Ver detalle <Icon name="next" /></a>
      </section>
    {/if}
  </div>
  <details class="panel">
    <summary><h2><Icon name="info" /> Leyenda</h2></summary>
    <ul>
      {#each Object.entries(stateLabel) as [state, label]}
        <li class="with-icon"><span style:color={colors[state as State]} class="key"><Icon name={stateIcon[state as State]} /></span> {label.text}</li>
      {/each}
      <li class="with-icon"><Icon name="arrowUp" /> sube <Icon name="arrowDown" /> baja <Icon name="equal" /> estable (en 24 h)</li>
      <li>Borde punteado: sin datos recientes, con la fecha de la última medición.</li>
      <li>Un punto es una estación sin lugar para la altura: tocalo o acercá el mapa.</li>
    </ul>
  </details>
</div>

<style>
  h1 { font-size: 1.4rem; }
  .search { position: relative; max-width: 560px; }
  .search input { width: 100%; }
  .results { position: absolute; z-index: 2; left: 0; right: 0; top: calc(100% + 4px); padding: 6px; }
  .results li button { width: 100%; min-height: 44px; text-align: left; border: 0; background: none; color: inherit; }
  .results li.muted { padding: 10px; }
  .filters { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 6px; max-width: 560px; }
  .filters button { flex-direction: column; gap: 0; padding: 4px 2px; border-radius: 14px; font-size: 0.875rem; line-height: 1.2; }
  ul { list-style: none; margin: 0; padding: 0; display: grid; gap: 4px; }
  .key { display: inline-flex; }
  .map { position: relative; padding: 6px; }
  .map > div { height: max(360px, calc(100dvh - 275px - var(--navbar))); border-radius: 15px; color: #0f2f3a; isolation: isolate; }
  .card { position: absolute; left: 12px; right: 12px; bottom: 12px; max-width: 440px; margin-inline: auto; display: grid; gap: 4px; z-index: 1; }
  .close { position: absolute; top: 8px; right: 8px; padding: 0; width: 44px; }
  .card h2 { padding-right: 48px; }
  .value { font-size: 1.8rem; margin-right: 8px; }
  :global(.pin-box) { background: none; border: 0; display: grid; place-items: center; }
  :global(.map-pin) { display: inline-flex; align-items: center; gap: 4px; background: var(--pin); color: #fff; border: 2px solid #fff; border-radius: 99px; padding: 3px 8px; font: 700 0.875rem/1.3 system-ui, sans-serif; white-space: nowrap; box-shadow: 0 2px 6px rgb(0 0 0 / 0.3); }
  :global(.map-old) { border-style: dashed; }
  :global(.map-dot) { display: grid; place-items: center; width: 22px; height: 22px; border-radius: 50%; background: var(--pin); color: #fff; border: 2px solid #fff; font: 700 0.625rem/1 system-ui, sans-serif; box-shadow: 0 1px 4px rgb(0 0 0 / 0.35); }
</style>
