import type { State } from './api';

// Drawn for this web, on a 24 × 24 grid. Lines unless listed as solid.
export const icons = {
  home: 'M3 11 12 3l9 8M5 9.5V21h5v-6h4v6h5V9.5',
  panorama: 'M3 12h4l3-8 4 16 3-8h4',
  map: 'M12 21s7-6.5 7-12a7 7 0 0 0-14 0c0 5.500 7 12 7 12zM12 11.500a2.500 2.500 0 1 0 0-5 2.500 2.500 0 0 0 0 5z',
  star: 'm12 3 2.800 5.700 6.200.9-4.500 4.400 1.100 6.200L12 17.300l-5.600 2.900 1.100-6.200L3 9.600l6.200-.9z',
  search: 'M10.500 18a7.500 7.500 0 1 0 0-15 7.500 7.500 0 0 0 0 15zM16 16l5 5',
  filter: 'M3 5h18l-7 8v6l-4-2v-4z',
  share: 'M12 15V3M7.500 7.500 12 3l4.500 4.500M5 12v8h14v-8',
  back: 'M20 12H4M10 6l-6 6 6 6',
  next: 'M4 12h16M14 6l6 6-6 6',
  down: 'M6 9l6 6 6-6',
  up: 'M6 15l6-6 6 6',
  close: 'M6 6l12 12M18 6 6 18',
  external: 'M14 4h6v6M20 4l-9 9M18 14v6H4V6h6',
  clock: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM12 7v5l3.500 2',
  calendar: 'M4 6h16v15H4zM4 10h16M8 3v5M16 3v5',
  source: 'M3 21h18M5 21V10M10 21V10M14 21V10M19 21V10M3 10l9-7 9 7z',
  phone: 'M5 3h4l2 5-2.500 1.500a11 11 0 0 0 6 6L16 13l5 2v4a2 2 0 0 1-2 2A16 16 0 0 1 3 5a2 2 0 0 1 2-2z',
  shield: 'M12 3 4 6v6c0 5 3.500 7.500 8 9 4.500-1.500 8-4 8-9V6z',
  boat: 'M3 15h18l-3 5H6zM12 15V3l6 9h-6M9 7l-3 5h3',
  medical: 'M9 3h6v6h6v6h-6v6H9v-6H3V9h6z',
  river: 'M3 8c3-3 6 3 9 0s6 3 9 0M3 16c3-3 6 3 9 0s6 3 9 0',
  rain: 'M12 3s6 7 6 11a6 6 0 0 1-12 0c0-4 6-11 6-11z',
  chart: 'M4 4v16h16M7 15l4-5 3 3 5-7',
  forecast: 'M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8zM12 2v2M12 20v2M2 12h2M20 12h2M5 5l1.500 1.500M17.500 17.500 19 19M19 5l-1.500 1.500M6.500 17.500 5 19',
  ruler: 'M8 3h8v18H8zM8 7h4M8 11h3M8 15h4',
  history: 'M4 12a8 8 0 1 0 2.500-5.800L4 8.500M4 4v4.500h4.500M12 8v4l3 2',
  trophy: 'M7 4h10v5a5 5 0 0 1-10 0zM7 6H4c0 3 1.500 4 3.500 4M17 6h3c0 3-1.500 4-3.500 4M12 14v4M8 21h8',
  list: 'M9 6h11M9 12h11M9 18h11M4 6h.01M4 12h.01M4 18h.01',
  table: 'M3 5h18v14H3zM3 10h18M10 10v9',
  info: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM12 11v6M12 7.500h.01',
  book: 'M12 6c-2-2-6-2-8-1v14c2-1 6-1 8 1 2-2 6-2 8-1V5c-2-1-6-1-8 1zM12 6v14',
  lock: 'M5 11h14v10H5zM8 11V7a4 4 0 0 1 8 0v4',
  chat: 'M4 20l1.500-4.500A8 8 0 1 1 8.500 18.500z',
  copy: 'M9 9h11v11H9zM5 15H4V4h11v1',
  refresh: 'M20 12a8 8 0 1 1-2.500-5.800L20 8.500M20 4v4.500h-4.500',
  warning: 'M12 4 2 20h20zM12 10v4M12 17h.01',
  changes: 'M7 4 3 8l4 4M3 8h14M17 12l4 4-4 4M21 16H7',
  pin: 'M12 21s7-6.500 7-12a7 7 0 0 0-14 0c0 5.500 7 12 7 12z',
  // States: the same shapes as the text symbols, drawn so they sit straight.
  evacuation: 'M12 4 22 20H2z',
  alert: 'M12 3l9 9-9 9-9-9z',
  normal: 'M12 5a7 7 0 1 0 0 14 7 7 0 0 0 0-14z',
  low: 'M2 5h20L12 21z',
  unrated: 'M12 3l9 9-9 9-9-9z',
  outdated: 'M12 5a7 7 0 1 0 0 14 7 7 0 0 0 0-14z',
  rise: 'M12 5l8 13H4z',
  fall: 'M4 6h16l-8 13z',
  stable: 'M12 7a5 5 0 1 0 0 10 5 5 0 0 0 0-10z',
  arrowUp: 'M12 20V5M6 11l6-6 6 6',
  arrowDown: 'M12 4v15M6 13l6 6 6-6',
  equal: 'M5 9h14M5 15h14',
} as const;

export type IconName = keyof typeof icons;

const solid: IconName[] = ['evacuation', 'alert', 'normal', 'low', 'rise', 'fall', 'stable'];
export const iconClass = (name: IconName) => (solid.includes(name) ? 'i solid' : 'i');

export const stateIcon: Record<State, IconName> = {
  evacuation: 'evacuation', alert: 'alert', normal: 'normal', low: 'low', unrated: 'unrated', outdated: 'outdated',
};

export const arrowIcon = { up: 'arrowUp', down: 'arrowDown', stable: 'equal' } as const;

/** The same icon as a plain element, for markers Leaflet builds outside Svelte. */
export function iconElement(name: IconName): SVGSVGElement {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  svg.setAttribute('viewBox', '0 0 24 24');
  svg.setAttribute('class', iconClass(name));
  svg.setAttribute('aria-hidden', 'true');
  const path = document.createElementNS(svg.namespaceURI, 'path');
  path.setAttribute('d', icons[name]);
  svg.append(path);
  return svg;
}
