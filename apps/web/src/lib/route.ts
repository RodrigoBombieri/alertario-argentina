import type { Station } from './api';

export type InfoSlug = 'como-leer-los-datos' | 'fuentes' | 'privacidad';

export type Route =
  | { page: 'home' | 'panorama' | 'map' | 'favorites' | 'notfound' }
  | { page: 'info'; slug: InfoSlug }
  // Old links name the station by identifier; current ones by address.
  | { page: 'station'; path?: string; id?: string };

export const infoPages: Record<InfoSlug, string> = {
  'como-leer-los-datos': 'Cómo leer los datos',
  fuentes: 'Fuentes',
  privacidad: 'Privacidad',
};

export function parseRoute(pathname: string, hash: string): Route {
  const path = hash.startsWith('#/') ? hash.slice(1) : pathname;
  if (path === '/') return { page: 'home' };
  if (path === '/panorama') return { page: 'panorama' };
  if (path === '/mapa') return { page: 'map' };
  if (path === '/favoritos') return { page: 'favorites' };
  if (path.startsWith('/estacion/')) return { page: 'station', id: path.slice('/estacion/'.length) };
  if (path.startsWith('/rio/')) return { page: 'station', path };
  const slug = path.slice(1) as InfoSlug;
  return Object.hasOwn(infoPages, slug) ? { page: 'info', slug } : { page: 'notfound' };
}

/** The current address of an old "#/…" link; null if there is none or it cannot be known yet. */
export function legacyPath(hash: string, stations: Pick<Station, 'stationId' | 'path'>[]): string | null {
  if (!hash.startsWith('#/')) return null;
  const route = parseRoute('/', hash);
  if (route.page !== 'station') return hash.slice(1);
  return stations.find((s) => s.stationId === route.id)?.path ?? null;
}

/** "del río Uruguay", "del Río de la Plata". */
export const ofRiver = (river: string) =>
  river.startsWith('Río ') || river.startsWith('Canal ') ? `del ${river}` : `del río ${river}`;

/** "sobre el río Uruguay", "sobre el Río de la Plata". */
export const onRiver = (river: string) =>
  river.startsWith('Río ') || river.startsWith('Canal ') ? `sobre el ${river}` : `sobre el río ${river}`;

/** Same titles as the pages the server sends. */
export function pageTitle(route: Route, station?: Pick<Station, 'name' | 'river'>): string {
  const title =
    route.page === 'home' ? 'Altura de los ríos hoy'
    : route.page === 'panorama' ? 'Panorama de los ríos'
    : route.page === 'map' ? 'Mapa de estaciones'
    : route.page === 'favorites' ? 'Favoritos'
    : route.page === 'info' ? infoPages[route.slug]
    : route.page === 'notfound' ? 'Página no encontrada'
    : station ? `Altura ${ofRiver(station.river)} en ${station.name.replace(' (sensor)', '')} hoy`
    : 'Estación';
  return `${title} | AlertaRío`;
}
