export type State = 'evacuation' | 'alert' | 'normal' | 'low' | 'unrated' | 'outdated';

export interface Station {
  stationId: string;
  seriesId: string;
  name: string;
  river: string;
  /** Stretch of the river, when the source splits it. */
  reach: string | null;
  /** Public address of the station. */
  path: string;
  province: string;
  latitude: number;
  longitude: number;
  value: number;
  observedAt: string;
  change24h: number | null;
  alertLevel: number | null;
  evacuationLevel: number | null;
  state: State;
  trend: number[];
  source: string;
  secondary: { name: string; url: string; readings: { date: string; value: number }[] } | null;
  rate: Rate | null;
  /** INA publishes an official forecast for this port. */
  hasForecast?: boolean;
}

export interface Rate {
  cmPerHour: number;
  hours: number;
}

export interface Records {
  since: string;
  peaks: { year: number; value: number; at: string }[];
}

export interface Rain {
  name: string;
  distanceKm: number;
  lastDay: number;
  lastDayAt: string;
  week: number;
}

export interface Overview {
  fetchedAt: string;
  /** The server could not refresh its copy for more than three hours. */
  stale: boolean;
  stations: Station[];
}

export interface Rise {
  stationId: string;
  stationName: string;
  riverName: string;
  rise: number;
  fromValue: number;
  toValue: number;
  /** Highest daily level of the week, and when it happened. */
  peakValue: number;
  peakAt: string;
}

export interface Ranking {
  from: string;
  to: string;
  items: Rise[];
}

export interface Reading {
  observedAt: string;
  value: number;
}

async function get<T>(path: string): Promise<T> {
  const response = await fetch(path);
  if (!response.ok) throw new Error(`HTTP ${response.status}`);
  return response.json() as Promise<T>;
}

export interface Place {
  name: string;
  province: string;
  nearest: { stationId: string; path: string; name: string; river: string; distanceKm: number }[];
}

export const getPlaces = (query: string) =>
  get<{ attribution: string; places: Place[] }>(`/v1/places?${new URLSearchParams({ query })}`);
export const getOverview = () => get<Overview>('/v1/overview');
export const getRecords = (id: string) => get<Records>(`/v1/stations/${encodeURIComponent(id)}/records`);
export const getRain = (id: string) => get<Rain[]>(`/v1/stations/${encodeURIComponent(id)}/rain`);
export interface ForecastPoint {
  at: string;
  value: number;
  low: number | null;
  high: number | null;
}

export interface Forecast {
  issuedAt: string | null;
  points: ForecastPoint[];
  sourceUrl: string;
}

export const getForecast = (id: string) => get<Forecast>(`/v1/stations/${encodeURIComponent(id)}/forecast`);
export interface Comparison {
  since: number;
  years: number;
  below: number;
  max: { date: string; value: number };
  min: { date: string; value: number };
  date: string;
  sameDay: { year: number; value: number | null }[];
}

export const getComparison = (id: string) => get<Comparison>(`/v1/stations/${encodeURIComponent(id)}/comparison`);
export const getRanking = () => get<Ranking>('/v1/rankings/rises?limit=10');

export interface History {
  /** Oldest first. */
  points: Reading[];
  /** Usual time between two readings, to tell a gap from a normal interval. */
  cadenceSeconds: number | null;
}

/** Every reading of the last `days` days. */
export async function getHistory(seriesId: string, days: number): Promise<History> {
  const to = new Date();
  const from = new Date(to.getTime() - days * 86_400_000);
  const points: Reading[] = [];
  let cursor: string | null = null;
  let cadenceSeconds: number | null = null;
  do {
    const query = new URLSearchParams({ from: from.toISOString(), to: to.toISOString(), limit: '500' });
    if (cursor) query.set('cursor', cursor);
    const page: { points: Reading[]; nextCursor: string | null; cadenceSeconds: number | null } = await get(
      `/v1/series/${encodeURIComponent(seriesId)}/history?${query}`,
    );
    points.push(...page.points);
    cadenceSeconds = page.cadenceSeconds;
    cursor = page.nextCursor;
  } while (cursor);
  return { points: points.reverse(), cadenceSeconds };
}
