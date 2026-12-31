import type { Reading, Records, State, Station } from './api';

const zone = 'America/Argentina/Buenos_Aires';
const number = new Intl.NumberFormat('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const dayMonth = new Intl.DateTimeFormat('es-AR', { timeZone: zone, day: '2-digit', month: '2-digit' });
const full = new Intl.DateTimeFormat('es-AR', {
  timeZone: zone, day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
});

const dayMonthYear = new Intl.DateTimeFormat('es-AR', { timeZone: zone, day: '2-digit', month: '2-digit', year: 'numeric' });

export const date = (value: string | number | Date) => dayMonthYear.format(new Date(value));
export const meters = (value: number) => `${number.format(value)} m`;
export const signed = (value: number) => `${value > 0 ? '+' : ''}${number.format(value)} m`;
export const day = (value: string | number | Date) => dayMonth.format(new Date(value));
export const moment = (value: string | number | Date) => full.format(new Date(value));

export const stateLabel: Record<State, { text: string; icon: string }> = {
  evacuation: { text: 'Sobre evacuación', icon: '▲' },
  alert: { text: 'Sobre alerta', icon: '◆' },
  normal: { text: 'Normal', icon: '●' },
  low: { text: 'Aguas bajas', icon: '▼' },
  unrated: { text: 'Sin nivel de alerta publicado', icon: '◇' },
  outdated: { text: 'Sin datos recientes', icon: '○' },
};

export const stateColor: Record<State, string> = {
  evacuation: 'var(--critical)',
  alert: 'var(--warning)',
  normal: 'var(--accent)',
  low: 'var(--low)',
  unrated: 'var(--unrated)',
  outdated: 'var(--outdated)',
};

/** Most urgent first. */
export const severity: State[] = ['evacuation', 'alert', 'low', 'normal', 'unrated', 'outdated'];

/** Lower case without accents, for searching. */
export const plain = (value: string) => value.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();

/** A change smaller than this in 24 hours is called stable. */
export const STABLE_CM_PER_DAY = 3;

export interface Trend {
  direction: 'up' | 'down' | 'stable' | 'unknown';
  text: string;
}

/** Whether the river rises or falls, always with the measured number. */
export function trend({ change24h, rate }: Pick<Station, 'change24h' | 'rate'>): Trend {
  let change: number;
  let daily: number;
  let hours = 24;
  if (change24h !== null) {
    change = daily = Math.round(change24h * 100);
  } else if (rate) {
    hours = rate.hours;
    change = Math.round(rate.cmPerHour * hours);
    daily = rate.cmPerHour * 24;
  } else {
    return { direction: 'unknown', text: 'Tendencia no disponible' };
  }
  if (Math.abs(daily) < STABLE_CM_PER_DAY) {
    return { direction: 'stable', text: `● Estable (${change > 0 ? '+' : ''}${change} cm en ${hours} h)` };
  }
  const up = daily > 0;
  return { direction: up ? 'up' : 'down', text: `${up ? '▲ Sube' : '▼ Baja'} ${Math.abs(change)} cm en ${hours} h` };
}

const STALE_AFTER_HOURS = 3;

/** Warning for an old copy of the data; null when it is recent. */
export function staleNotice({ fetchedAt, stale }: { fetchedAt: string; stale: boolean }, now: number): string | null {
  const hours = Math.floor((now - Date.parse(fetchedAt)) / 3_600_000);
  if (!stale && hours < STALE_AFTER_HOURS) return null;
  const reason = stale ? 'El INA no responde; el río' : 'El río';
  return `Datos de hace ${hours} horas. ${reason} puede haber cambiado.`;
}

const year = new Intl.DateTimeFormat('es-AR', { timeZone: zone, year: 'numeric' });

/** How today compares with the highest level on record, naming since when. */
export function recordHeadline(value: number, { since, peaks }: Records): string {
  const first = year.format(new Date(since));
  return value < peaks[0].value
    ? `Hoy está ${meters(peaks[0].value - value)} por debajo del máximo desde ${first}.`
    : `Hoy iguala o supera el máximo desde ${first}.`;
}

/** Splits the readings where more than three usual intervals are missing. */
export function segments(points: Reading[], cadenceSeconds: number | null): Reading[][] {
  const limit = cadenceSeconds ? cadenceSeconds * 3_000 : Infinity;
  const parts: Reading[][] = [];
  let previous = -Infinity;
  for (const point of points) {
    const time = Date.parse(point.observedAt);
    if (!parts.length || time - previous > limit) parts.push([]);
    parts[parts.length - 1].push(point);
    previous = time;
  }
  return parts;
}

/** Whether a station answers a search by name, river or province. */
export const matches = (s: Pick<Station, 'name' | 'river' | 'reach' | 'province'>, query: string) =>
  plain(`${s.name} ${s.river} ${s.reach ?? ''} ${s.province}`).includes(plain(query.trim()));

// INA issues the Paraná forecast on Tuesdays and Fridays.
const FORECAST_VALID_DAYS = 4;

/** A forecast that should have been replaced, or whose dates have all passed. */
export function forecastExpired(issuedAt: string, points: { at: string }[], now: number): boolean {
  return now - Date.parse(issuedAt) > FORECAST_VALID_DAYS * 86_400_000 || points.every((p) => Date.parse(p.at) <= now);
}

// Fewer years than this say little about what is usual.
export const MIN_SEASON_YEARS = 10;

/** How many earlier years today's level beats for this time of year. */
export const seasonHeadline = (below: number, years: number) =>
  years < MIN_SEASON_YEARS
    ? `Hay ${years} años de datos: son pocos para comparar.`
    : `Hoy está más alto que en ${below} de ${years} años para esta época.`;

/** Axis labels: metres with a decimal comma. */
export const axis = (value: number) => number.format(value);

type Levels = Pick<Station, 'value' | 'alertLevel' | 'evacuationLevel' | 'state'>;

/** One line with the state and how far the river is from the next level. */
export function stateLine({ value, alertLevel: alert, evacuationLevel: evacuation, state }: Levels): string {
  const label = stateLabel[state].text;
  if (state === 'evacuation' && evacuation !== null) return `${label} · ${meters(value - evacuation)} por encima`;
  if (state === 'alert') {
    if (evacuation !== null) return `${label} · faltan ${meters(evacuation - value)} para evacuación`;
    if (alert !== null) return `${label} · ${meters(value - alert)} por encima`;
  }
  if (state === 'normal') {
    if (alert !== null) return `${label} · faltan ${meters(alert - value)} para alerta`;
    if (evacuation !== null) return `${label} · faltan ${meters(evacuation - value)} para evacuación`;
  }
  return label;
}

/** A plain sentence about the station, built only from its data. */
export function summary(station: Levels & Pick<Station, 'change24h' | 'rate' | 'observedAt'>): string {
  const { value, alertLevel: alert, evacuationLevel: evacuation, state } = station;
  if (state === 'outdated') {
    return `No hay datos recientes: la última medición, del ${moment(station.observedAt)}, fue de ${meters(value)}.`;
  }
  let text: string;
  if (evacuation !== null && value >= evacuation) {
    text = value === evacuation ? 'El río está en el nivel de evacuación'
      : `El río está ${meters(value - evacuation)} sobre el nivel de evacuación`;
  } else if (alert !== null && value >= alert) {
    text = value === alert ? 'El río está en el nivel de alerta'
      : `El río está ${meters(value - alert)} sobre el nivel de alerta`;
  } else if (alert !== null) {
    text = `El río está ${meters(alert - value)} por debajo del nivel de alerta`;
  } else if (evacuation !== null) {
    text = `El río está ${meters(evacuation - value)} por debajo del nivel de evacuación`;
  } else {
    text = `El río marca ${meters(value)} en esta escala, sin nivel de alerta publicado`;
  }

  const { direction } = trend(station);
  if (direction === 'unknown') return `${text}.`;
  const hours = station.change24h !== null ? 24 : station.rate!.hours;
  const change = Math.round(station.change24h !== null ? station.change24h * 100 : station.rate!.cmPerHour * hours);
  if (direction === 'stable') {
    return `${text} y se mantiene estable (${change > 0 ? '+' : ''}${change} cm en ${hours} horas).`;
  }
  return `${text} y ${direction === 'up' ? 'subió' : 'bajó'} ${Math.abs(change)} cm en ${hours} horas.`;
}

/** The four groups of the home summary and the map filters. */
export type Group = 'evacuation' | 'alert' | 'normal' | 'other';

export const group = (state: State): Group =>
  state === 'evacuation' || state === 'alert' || state === 'normal' ? state : 'other';

export const groupLabel: Record<Group, { text: string; icon: string; color: string }> = {
  evacuation: { ...stateLabel.evacuation, text: 'Evacuación', color: 'var(--critical)' },
  alert: { ...stateLabel.alert, text: 'Alerta', color: 'var(--warning)' },
  normal: { ...stateLabel.normal, color: 'var(--accent)' },
  other: { icon: '○', text: 'Otras', color: 'var(--muted)' },
};

// Different shapes from the state icons, which sit next to them on the map.
export const arrow = { up: '↑', down: '↓', stable: '=', unknown: '' } as const;
