/**
 * Which points (screen pixels, most important first) have room for a label without
 * covering another point or another label. The rest are drawn as dots; none is grouped.
 */
export function labelled(points: { x: number; y: number }[]): boolean[] {
  const taken: { x: number; y: number }[] = [];
  return points.map((point) => {
    const near = (other: { x: number; y: number }, width: number, height: number) =>
      Math.abs(other.x - point.x) < width && Math.abs(other.y - point.y) < height;
    const fits = !points.some((other) => other !== point && near(other, 58, 24)) && !taken.some((other) => near(other, 100, 32));
    if (fits) taken.push(point);
    return fits;
  });
}

/** Moves labels apart (positions sorted from the top) so they do not overlap. */
export function spread(positions: number[], gap: number, max: number): number[] {
  const result: number[] = [];
  for (const [i, position] of positions.entries()) result.push(i ? Math.max(position, result[i - 1] + gap) : position);
  // Push back up whatever fell below the end.
  for (let i = result.length - 1; i >= 0; i--) {
    result[i] = Math.min(result[i], i === result.length - 1 ? max : result[i + 1] - gap);
  }
  return result;
}

/** Range of a ruler: centred on the levels that matter, never below the zero of the gauge. */
export function scale(value: number, levels: number[]): { low: number; high: number } {
  const min = Math.min(value, ...levels);
  const max = Math.max(value, ...levels);
  const range = Math.max(max - min, 1);
  const low = levels.length ? Math.max(Math.min(0, value), min - range) : Math.min(0, value);
  const rounded = levels.length ? Math.floor(low * 2) / 2 : low;
  return { low: rounded, high: max + (max - rounded || 1) * 0.1 };
}

/** Axis values at a round step, four or five of them. */
export function ticks(low: number, high: number): number[] {
  const raw = (high - low) / 5;
  const unit = 10 ** Math.floor(Math.log10(raw));
  const step = unit * ([1, 2, 5, 10].find((m) => m * unit >= raw) ?? 10);
  const result: number[] = [];
  for (let n = Math.ceil(low / step - 1e-9); n * step <= high + 1e-9; n++) result.push(Math.round(n * step * 100) / 100);
  return result;
}
