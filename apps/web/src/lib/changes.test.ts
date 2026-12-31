import { describe, expect, it } from 'vitest';
import { levelChanges } from './changes';

const station = (id: string, value: number, change24h: number | null, state = 'alert') => ({
  stationId: id, name: id, value, change24h, alertLevel: 5, evacuationLevel: 6, state,
}) as any;

describe('levelChanges', () => {
  it('reports who crossed a flood level compared with 24 hours before', () => {
    const changes = levelChanges([station('up', 6.1, 0.2), station('down', 4.9, -0.3), station('same', 5.5, 0.1)]);
    expect(changes.map((c) => [c.station.stationId, c.from, c.to])).toEqual([
      ['up', 'alert', 'evacuation'],
      ['down', 'alert', 'none'],
    ]);
  });

  it('does not guess without a measurement 24 hours before or with old data', () => {
    expect(levelChanges([station('a', 6.1, null), station('b', 6.1, 2, 'outdated')])).toEqual([]);
  });

  it('is not fooled by decimal rounding at the level itself', () => {
    // 6.1 - 0.1 is 5.999999999999999, which is still the evacuation level.
    expect(levelChanges([station('a', 6.1, 0.1), station('b', 5.3, 0.3)])).toEqual([]);
  });
});
