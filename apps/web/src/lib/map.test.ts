import { describe, expect, it } from 'vitest';
import { labelled, scale, spread, ticks } from './map';

describe('labelled', () => {
  const at = (x: number, y: number) => ({ x, y });

  it('labels the stations that have room and leaves the rest as dots', () => {
    expect(labelled([at(0, 0), at(20, 5), at(300, 0)])).toEqual([false, false, true]);
  });

  it('gives the label to the first one when only two labels would collide', () => {
    expect(labelled([at(0, 0), at(80, 0)])).toEqual([true, false]);
  });
});

describe('spread', () => {
  it('keeps labels apart without leaving the ruler', () => {
    expect(spread([10, 12], 20, 100)).toEqual([10, 30]);
    expect(spread([95, 98], 20, 100)).toEqual([80, 100]);
  });
});

describe('scale', () => {
  it('zooms the ruler around the flood levels instead of starting at zero', () => {
    const { low, high } = scale(8.19, [7.1, 7.9]);
    expect(low).toBeGreaterThan(4);
    expect(low).toBeLessThan(7.1);
    expect(high).toBeGreaterThan(8.19);
  });

  it('starts at zero when there are no levels', () => {
    expect(scale(3, []).low).toBe(0);
  });
});

describe('ticks', () => {
  it('uses round steps inside the range', () => {
    expect(ticks(1.14, 8.83)).toEqual([2, 4, 6, 8]);
    expect(ticks(7.89, 8.33)).toEqual([7.9, 8, 8.1, 8.2, 8.3]);
  });
});
