import type { Station } from './api';
import { trend } from './format';

// INA station numbers from upstream to downstream. Latitude cannot give this order: the
// upper Paraná runs west. Reservoirs and Federación (unconfirmed scale) are left out.
const courses: [string, number[]][] = [
  ['Paraná', [9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 21, 22, 23, 25, 26, 27, 28, 29, 30, 31, 33, 34, 35, 36, 37, 38, 40, 41, 42]],
  ['Paraguay', [55, 57, 58, 59]],
  ['Uruguay', [60, 61, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75, 78, 79, 80, 81, 82, 99, 84]],
  ['Gualeguay', [6647, 2205, 2203, 2853, 46]],
];

export interface River {
  name: string;
  stations: Station[];
  up: number;
  down: number;
  /** Above the alert or evacuation level. */
  flooded: number;
}

export function riversAtAGlance(all: Station[]): River[] {
  const byId = new Map(all.map((s) => [s.stationId, s]));
  return courses.flatMap(([name, ids]) => {
    const stations = ids.flatMap((id) => byId.get(`ina-${id}`) ?? []);
    if (!stations.length) return [];
    const directions = stations.filter((s) => s.state !== 'outdated').map((s) => trend(s).direction);
    return [{
      name,
      stations,
      up: directions.filter((d) => d === 'up').length,
      down: directions.filter((d) => d === 'down').length,
      flooded: stations.filter((s) => s.state === 'alert' || s.state === 'evacuation').length,
    }];
  });
}
