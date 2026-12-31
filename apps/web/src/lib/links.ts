import type { Station } from './api';

/** The address of each page, in one place. */
export const stationHref = ({ stationId, path }: { stationId: string; path?: string }) =>
  // Without the address (a copy saved by an older version) the old link still works.
  path ?? `/#/estacion/${stationId}`;
export const homeHref = '/';
export const panoramaHref = '/panorama';
export const mapHref = '/mapa';
export const favoritesHref = '/favoritos';
export type StationLink = Pick<Station, 'stationId' | 'path'>;
