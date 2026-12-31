<script lang="ts">
  import type { ForecastPoint, Reading } from '../lib/api';
  import { axis, day, meters, moment, segments } from '../lib/format';
  import { ticks } from '../lib/map';

  let { points, cadence, alert, evacuation, forecast = [] }: {
    points: Reading[]; cadence: number | null; alert: number | null; evacuation: number | null; forecast?: ForecastPoint[];
  } = $props();

  let width = $state(600);
  let hover = $state<number | null>(null);
  const height = 300;
  const left = 52;
  const bottom = 26;
  const top = 12;

  const times = $derived(points.map((p) => Date.parse(p.observedAt)));
  // Official forecast dates after the last reading shown.
  const ahead = $derived(forecast.filter((p) => Date.parse(p.at) > times[times.length - 1]));
  const end = $derived(ahead.length ? Date.parse(ahead[ahead.length - 1].at) : times[times.length - 1]);
  const domain = $derived.by(() => {
    let low = Math.min(...points.map((p) => p.value), ...ahead.map((p) => p.low ?? p.value));
    let high = Math.max(...points.map((p) => p.value), ...ahead.map((p) => p.high ?? p.value));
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
    left + ((time - times[0]) / Math.max(end - times[0], 1)) * (width - left - 8);
  const y = (value: number) =>
    top + (1 - (value - domain[0]) / (domain[1] - domain[0])) * (height - top - bottom);
  // One path per run of readings, so missing data is not drawn as a measurement.
  const paths = $derived(
    segments(points, cadence).map((part) => {
      const xy = part.map((p) => [x(Date.parse(p.observedAt)), y(p.value)]);
      return { xy, line: xy.map(([px, py], i) => `${i ? 'L' : 'M'}${px},${py}`).join('') };
    }),
  );
  // The band INA publishes around its forecast, only between its own dates.
  const ranged = $derived(ahead.filter((p) => p.low !== null && p.high !== null));
  const band = $derived(
    [...ranged.map((p) => `${x(Date.parse(p.at))},${y(p.high!)}`), ...[...ranged].reverse().map((p) => `${x(Date.parse(p.at))},${y(p.low!)}`)].join(' '),
  );
  const steps = $derived(ticks(domain[0], domain[1]));
  const references = $derived(
    [
      { label: 'Alerta', level: alert, color: 'var(--warning)' },
      { label: 'Evacuación', level: evacuation, color: 'var(--critical)' },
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
    {#each steps as tick}
      <line x1={left} x2={width - 8} y1={y(tick)} y2={y(tick)} stroke="var(--line)" />
      <text x={left - 6} y={y(tick) + 4} text-anchor="end">{axis(tick)}</text>
    {/each}
    {#each paths as { xy, line }}
      {#if xy.length > 1}
        <path d="{line}L{xy[xy.length - 1][0]},{height - bottom}L{xy[0][0]},{height - bottom}Z" fill="var(--accent)" fill-opacity="0.12" />
        <path d={line} fill="none" stroke="var(--accent)" stroke-width="2.5" stroke-linejoin="round" />
      {:else}
        <circle cx={xy[0][0]} cy={xy[0][1]} r="2.5" fill="var(--accent)" />
      {/if}
    {/each}
    {#if ahead.length}
      <polygon points={band} fill="var(--ink)" fill-opacity="0.12" />
      <path d={ahead.map((p, i) => `${i ? 'L' : 'M'}${x(Date.parse(p.at))},${y(p.value)}`).join('')} fill="none" stroke="var(--ink)" stroke-width="2" stroke-dasharray="2 5" stroke-linecap="round" />
      {#each ahead as p}<circle cx={x(Date.parse(p.at))} cy={y(p.value)} r="3.5" fill="var(--surface)" stroke="var(--ink)" stroke-width="2" />{/each}
    {/if}
    {#each references as reference}
      <line x1={left} x2={width - 8} y1={y(reference.level!)} y2={y(reference.level!)} stroke={reference.color} stroke-dasharray="6 4" stroke-width="1.5" />
    {/each}
    <text x={left} y={height - 6}>{day(times[0])}</text>
    <text x={width - 8} y={height - 6} text-anchor="end">{day(end)}</text>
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
  {#if references.length || ahead.length}
    <ul>
      {#each references as reference}
        <li><span style:border-color={reference.color}></span>{reference.label} {meters(reference.level!)}</li>
      {/each}
      {#if ahead.length}<li><span class="dotted"></span>Pronóstico oficial del INA y su rango</li>{/if}
    </ul>
  {/if}
</div>

<style>
  .chart { position: relative; }
  svg { display: block; touch-action: pan-y; }
  ul { display: flex; flex-wrap: wrap; gap: 4px 16px; list-style: none; margin: 6px 0 0; padding: 0; font-size: 0.875rem; color: var(--muted); }
  li span { display: inline-block; width: 18px; margin-right: 6px; vertical-align: middle; border-top: 2px dashed; }
  li .dotted { border-top: 2px dotted var(--ink); }
  text { font-size: 14px; fill: var(--muted); paint-order: stroke; stroke: var(--surface); stroke-width: 4px; }
  .tip { position: absolute; top: 0; transform: translateX(-50%); background: var(--ink); color: var(--surface); border-radius: 8px; padding: 4px 10px; font-size: 0.875rem; white-space: nowrap; pointer-events: none; }
</style>
