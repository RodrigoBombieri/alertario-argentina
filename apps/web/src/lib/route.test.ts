import { describe, expect, it } from 'vitest';
import { legacyPath, pageTitle, parseRoute } from './route';

const stations = [{ stationId: 'ina-80', path: '/rio/uruguay/colon', name: 'Colón', river: 'Uruguay' }];

describe('parseRoute', () => {
  it('reads the real addresses', () => {
    expect(parseRoute('/', '')).toEqual({ page: 'home' });
    expect(parseRoute('/mapa', '')).toEqual({ page: 'map' });
    expect(parseRoute('/panorama', '')).toEqual({ page: 'panorama' });
    expect(parseRoute('/rio/uruguay/colon', '')).toEqual({ page: 'station', path: '/rio/uruguay/colon' });
    expect(parseRoute('/privacidad', '')).toEqual({ page: 'info', slug: 'privacidad' });
    expect(parseRoute('/nada', '')).toEqual({ page: 'notfound' });
  });

  it('still understands a shared link from before', () => {
    expect(parseRoute('/', '#/estacion/ina-80')).toEqual({ page: 'station', id: 'ina-80' });
    expect(parseRoute('/', '#/mapa')).toEqual({ page: 'map' });
  });
});

describe('legacyPath', () => {
  it('gives the new address for an old # link', () => {
    expect(legacyPath('#/estacion/ina-80', stations)).toBe('/rio/uruguay/colon');
    expect(legacyPath('#/favoritos', [])).toBe('/favoritos');
    expect(legacyPath('#/', [])).toBe('/');
  });

  it('waits for the station list before redirecting a station', () => {
    expect(legacyPath('#/estacion/ina-80', [])).toBeNull();
    expect(legacyPath('', stations)).toBeNull();
  });
});

describe('pageTitle', () => {
  it('matches the title the server sends', () => {
    expect(pageTitle({ page: 'station', id: 'ina-80' }, stations[0])).toBe('Altura del río Uruguay en Colón hoy | AlertaRío');
    expect(pageTitle({ page: 'station' }, { name: 'Olivos', river: 'Río de la Plata' })).toBe('Altura del Río de la Plata en Olivos hoy | AlertaRío');
    expect(pageTitle({ page: 'home' })).toBe('Altura de los ríos hoy | AlertaRío');
    expect(pageTitle({ page: 'map' })).toBe('Mapa de estaciones | AlertaRío');
    expect(pageTitle({ page: 'panorama' })).toBe('Panorama de los ríos | AlertaRío');
  });
});
