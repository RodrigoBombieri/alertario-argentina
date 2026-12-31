import { describe, expect, it } from 'vitest';
import { riversAtAGlance } from './rivers';

const station = (id: number, state: string, change24h: number) =>
  ({ stationId: `ina-${id}`, state, change24h, rate: null }) as any;

describe('riversAtAGlance', () => {
  it('orders each river from upstream to downstream and counts what it does', () => {
    // Posadas (14) is upstream of Ituzaingó (15) although it is further north by little and east.
    const [river] = riversAtAGlance([station(19, 'evacuation', 0.1), station(15, 'normal', -0.1), station(14, 'alert', 0)]);
    expect(river.name).toBe('Paraná');
    expect(river.stations.map((s) => s.stationId)).toEqual(['ina-14', 'ina-15', 'ina-19']);
    expect([river.up, river.down, river.flooded]).toEqual([1, 1, 2]);
  });

  it('leaves out rivers with no station listed', () => {
    expect(riversAtAGlance([station(9999, 'normal', 0)])).toEqual([]);
  });
});
