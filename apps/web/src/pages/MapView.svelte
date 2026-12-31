<script lang="ts">
  import L from 'leaflet';
  import 'leaflet/dist/leaflet.css';
  import { onMount } from 'svelte';
  import type { State } from '../lib/api';
  import { meters, severity, stateColor, stateLabel } from '../lib/format';
  import { app } from '../lib/store.svelte';

  // The base map is always light, so markers use fixed colours.
  const marker: Record<State, string> = {
    evacuation: '#c42525', alert: '#a85705', normal: '#077a82', low: '#7a5c1e', unrated: '#4c6175', outdated: '#8b9ba1',
  };
  let element: HTMLDivElement;
  let layer = $state<L.LayerGroup | null>(null);

  onMount(() => {
    const map = L.map(element).setView([-30.5, -58.8], 6);
    L.tileLayer('https://wms.ign.gob.ar/geoserver/gwc/service/tms/1.0.0/capabaseargenmap@EPSG%3A3857@png/{z}/{x}/{-y}.png', {
      attribution: '© Instituto Geográfico Nacional · Argenmap',
      maxZoom: 16,
    }).addTo(map);
    layer = L.layerGroup().addTo(map);
    return () => map.remove();
  });

  $effect(() => {
    if (!layer) return;
    layer.clearLayers();
    // Critical stations are drawn last so they stay on top.
    const sorted = [...(app.overview?.stations ?? [])].sort((a, b) => severity.indexOf(b.state) - severity.indexOf(a.state));
    for (const station of sorted) {
      const popup = document.createElement('div');
      const title = document.createElement('a');
      title.href = `#/estacion/${station.stationId}`;
      title.textContent = station.name;
      title.style.fontWeight = '700';
      popup.append(title, document.createElement('br'), `${station.river} · ${meters(station.value)}`, document.createElement('br'), stateLabel[station.state].text);
      L.circleMarker([station.latitude, station.longitude], {
        radius: 8, color: '#fff', weight: 2, fillColor: marker[station.state], fillOpacity: 1,
      }).bindPopup(popup).addTo(layer);
    }
  });
</script>

<div class="stack">
  <div>
    <h2>Mapa de estaciones</h2>
    <ul class="legend">
      {#each Object.entries(stateLabel) as [state, label]}
        <li><span style:color={stateColor[state as State]} aria-hidden="true">●</span> {label.text}</li>
      {/each}
    </ul>
  </div>
  <div class="panel map"><div bind:this={element}></div></div>
</div>

<style>
  .legend { display: flex; flex-wrap: wrap; gap: 14px; list-style: none; padding: 0; margin: 8px 0 0; font-size: 0.85rem; }
  .map { padding: 6px; }
  .map > div { height: min(72vh, 760px); border-radius: 15px; color: #0f2f3a; isolation: isolate; }
</style>
