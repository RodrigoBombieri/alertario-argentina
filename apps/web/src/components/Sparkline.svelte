<script lang="ts">
  import { meters } from '../lib/format';

  let { values }: { values: number[] } = $props();

  const width = 100;
  const height = 36;
  const points = $derived.by(() => {
    const low = Math.min(...values);
    // At least half a metre of scale, so centimetre noise does not look like a flood.
    const span = Math.max(Math.max(...values) - low, 0.5);
    return values
      .map((value, index) => `${(index / Math.max(values.length - 1, 1)) * width},${height - 3 - ((value - low) / span) * (height - 6)}`)
      .join(' ');
  });
</script>

{#if values.length > 1}
  <svg viewBox="0 0 {width} {height}" preserveAspectRatio="none" role="img" aria-label="Últimos {values.length} días: de {meters(values[0])} a {meters(values[values.length - 1])}">
    <polygon points="0,{height} {points} {width},{height}" />
    <polyline {points} />
  </svg>
{/if}

<style>
  svg { display: block; width: 100%; height: 44px; }
  polygon { fill: var(--accent); opacity: 0.12; }
  polyline { fill: none; stroke: var(--accent); stroke-width: 2; stroke-linejoin: round; vector-effect: non-scaling-stroke; }
</style>
