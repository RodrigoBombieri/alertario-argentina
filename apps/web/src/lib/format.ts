import type { Rate, State, Station } from './api';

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

/** How far the river is from the next published level, or how far over the last one. */
export function distance({ value, alertLevel: alert, evacuationLevel: evacuation }: Station): string | null {
  if (evacuation !== null && value >= evacuation) return `${meters(value - evacuation)} sobre evacuación`;
  if (alert !== null && value < alert) return `a ${meters(alert - value)} de alerta`;
  if (evacuation !== null) return `a ${meters(evacuation - value)} de evacuación`;
  return alert === null ? null : `${meters(value - alert)} sobre alerta`;
}

const centimetres = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 1 });

export function speed(rate: Rate | null): string {
  if (!rate) return 'Sin dato de velocidad';
  const value = Math.abs(rate.cmPerHour);
  if (value < 0.5) return 'Estable';
  return `${rate.cmPerHour > 0 ? '▲ Sube' : '▼ Baja'} ${centimetres.format(value)} cm/h`;
}
