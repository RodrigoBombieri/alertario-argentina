import type { Station } from './api';

export type Level = 'none' | 'alert' | 'evacuation';

export interface Change {
  station: Station;
  from: Level;
  to: Level;
}

export const levelLabel: Record<Level, string> = { none: 'Sin superar niveles', alert: 'Alerta', evacuation: 'Evacuación' };

const rank: Record<Level, number> = { evacuation: 0, alert: 1, none: 2 };

function level(value: number, { alertLevel, evacuationLevel }: Station): Level {
  if (evacuationLevel !== null && value >= evacuationLevel) return 'evacuation';
  return alertLevel !== null && value >= alertLevel ? 'alert' : 'none';
}

/** Stations that are on another side of a flood level than 24 hours before; rises first. */
export function levelChanges(stations: Station[]): Change[] {
  return stations
    .flatMap((station) => {
      if (station.state === 'outdated' || station.change24h === null) return [];
      const before = Math.round((station.value - station.change24h) * 100) / 100;
      const from = level(before, station);
      const to = level(station.value, station);
      return from === to ? [] : [{ station, from, to }];
    })
    .sort((a, b) => Number(rank[a.to] > rank[a.from]) - Number(rank[b.to] > rank[b.from]) || rank[a.to] - rank[b.to]);
}
