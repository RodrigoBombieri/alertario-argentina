<script lang="ts">
  import type { Reading } from '../lib/api';
  import { day, meters, moment } from '../lib/format';

  let { points, alert, evacuation }: { points: Reading[]; alert: number | null; evacuation: number | null } = $props();

  let width = $state(600);
  let hover = $state<number | null>(null);
  const height = 300;
  const left = 46;
  const bottom = 26;
  const top = 12;

  const times = $derived(points.map((p) => Date.parse(p.observedAt)));
  const domain = $derived.by(() => {
    let low = Math.min(...points.map((p) => p.value));
    let high = Math.max(...points.map((p) => p.value));
    // The published levels are always in view, however far the river is from them.
    for (const level of [alert, evacuation])
      if (level !== null) {
        low = Math.min(low, level);
        high = Math.max(high, level);
      }
    const pad = Math.max((high - low) * 0.08, 0.1);
    return [low - pad, high + pad];
  });
  const x = (time: number) =>
    left + ((time - times[0]) / Math.max(times[times.length - 1] - times[0], 1)) * (width - left - 8);
  const y = (value: number) =>
    top + (1 - (value - domain[0]) / (domain[1] - domain[0])) * (height - top - bottom);
  const line = $derived(points.map((p, i) => `${i ? 'L' : 'M'}${x(times[i])},${y(p.value)}`).join(''));
  const ticks = $derived([0, 1, 2, 3].map((i) => domain[0] + ((domain[1] - domain[0]) * i) / 3));
  const references = $derived(
    [
      { label: 'Alerta', level: alert, color: 'var(--warning)', offset: 13 },
      { label: 'Evacuación', level: evacuation, color: 'var(--critical)', offset: -5 },
    ].filter((r) => r.level !== null),
  );

  function move(event: PointerEvent) {
    const box = (event.currentTarget as SVGElement).getBoundingClientRect();
    const px = event.clientX - box.left;
    let best = 0;
    for (let i = 1; i < times.length; i++) if (Math.abs(x(times[i]) - px) < Math.abs(x(times[best]) - px)) best = i;
    hover = best;
  }
</script>

<div class="chart" bind:clientWidth={width}>
  <svg {width} {height} role="img" aria-label="Altura del río entre el {day(times[0])} y el {day(times[times.length - 1])}" onpointermove={move} onpointerleave={() => (hover = null)}>
    {#each ticks as tick}
      <line x1={left} x2={width - 8} y1={y(tick)} y2={y(tick)} stroke="var(--line)" />
      <text x={left - 6} y={y(tick) + 4} text-anchor="end">{tick.toFixed(2)}</text>
    {/each}
    <path d="{line}L{x(times[times.length - 1])},{height - bottom}L{left},{height - bottom}Z" fill="var(--accent)" fill-opacity="0.12" />
    <path d={line} fill="none" stroke="var(--accent)" stroke-width="2.5" stroke-linejoin="round" />
    {#each references as reference}
      <line x1={left} x2={width - 8} y1={y(reference.level!)} y2={y(reference.level!)} stroke={reference.color} stroke-dasharray="6 4" stroke-width="1.5" />
      <text x={width - 8} y={y(reference.level!) + reference.offset} text-anchor="end">{reference.label} {meters(reference.level!)}</text>
    {/each}
    <text x={left} y={height - 6}>{day(times[0])}</text>
    <text x={width - 8} y={height - 6} text-anchor="end">{day(times[times.length - 1])}</text>
    {#if hover !== null && points[hover]}
      <line x1={x(times[hover])} x2={x(times[hover])} y1={top} y2={height - bottom} stroke="var(--muted)" />
      <circle cx={x(times[hover])} cy={y(points[hover].value)} r="5" fill="var(--accent)" stroke="var(--surface)" stroke-width="2" />
    {/if}
  </svg>
  {#if hover !== null && points[hover]}
    <div class="tip" style:left="{Math.min(Math.max(x(times[hover]), 80), width - 70)}px">
      <strong>{meters(points[hover].value)}</strong> {moment(points[hover].observedAt)}
    </div>
  {/if}
</div>

<style>
  .chart { position: relative; }
  svg { display: block; touch-action: pan-y; }
  text { font-size: 11px; fill: var(--muted); paint-order: stroke; stroke: var(--surface); stroke-width: 4px; }
  .tip { position: absolute; top: 0; transform: translateX(-50%); background: var(--ink); color: var(--surface); border-radius: 8px; padding: 4px 10px; font-size: 0.75rem; white-space: nowrap; pointer-events: none; }
</style>
