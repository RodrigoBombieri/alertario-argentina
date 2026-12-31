import { describe, expect, it } from 'vitest';
import { axis, recordHeadline, segments, staleNotice, stateLine, summary, trend, forecastExpired, matches, seasonHeadline } from './format';

describe('matches', () => {
  it('searches name, river and province without accents', () => {
    const station = { name: 'Concepción del Uruguay', river: 'Uruguay', reach: null, province: 'Entre Ríos' };
    expect(matches(station, 'concepcion')).toBe(true);
    expect(matches(station, ' entre rios ')).toBe(true);
    expect(matches(station, 'paraná')).toBe(false);
  });
});

describe('seasonHeadline', () => {
  it('counts the years it beats, and says so when there are too few', () => {
    expect(seasonHeadline(137, 142)).toBe('Hoy está más alto que en 137 de 142 años para esta época.');
    expect(seasonHeadline(3, 7)).toBe('Hay 7 años de datos: son pocos para comparar.');
  });
});

describe('forecastExpired', () => {
  const points = [{ at: '2027-01-05T03:00:00Z' }];
  const now = Date.parse('2026-12-31T12:00:00Z');

  it('expires four days after it was issued, or when every date has passed', () => {
    expect(forecastExpired('2026-12-29T03:00:00Z', points, now)).toBe(false);
    expect(forecastExpired('2026-12-26T03:00:00Z', points, now)).toBe(true);
    expect(forecastExpired('2026-12-29T03:00:00Z', [{ at: '2026-12-30T03:00:00Z' }], now)).toBe(true);
  });
});

describe('trend', () => {
  it('never calls stable a river that rose 11 cm in 24 h', () => {
    expect(trend({ change24h: 0.11, rate: { cmPerHour: 0.4, hours: 24 } })).toEqual({
      direction: 'up', text: '▲ Sube 11 cm en 24 h',
    });
  });

  it('says how much it fell', () => {
    expect(trend({ change24h: -0.06, rate: null }).text).toBe('▼ Baja 6 cm en 24 h');
  });

  it('is stable only under 3 cm in 24 h, and always shows the number', () => {
    expect(trend({ change24h: 0.01, rate: null }).text).toBe('● Estable (+1 cm en 24 h)');
    expect(trend({ change24h: -0.02, rate: null }).text).toBe('● Estable (-2 cm en 24 h)');
    expect(trend({ change24h: 0, rate: null }).text).toBe('● Estable (0 cm en 24 h)');
    expect(trend({ change24h: 0.03, rate: null }).direction).toBe('up');
  });

  it('falls back to the measured rate and says over how many hours', () => {
    expect(trend({ change24h: null, rate: { cmPerHour: 1.5, hours: 6 } }).text).toBe('▲ Sube 9 cm en 6 h');
    // 2 cm in 6 h is 8 cm a day: not stable.
    expect(trend({ change24h: null, rate: { cmPerHour: 0.3, hours: 6 } }).direction).toBe('up');
    expect(trend({ change24h: null, rate: { cmPerHour: 0, hours: 6 } }).text).toBe('● Estable (0 cm en 6 h)');
  });

  it('admits when there is nothing to say', () => {
    expect(trend({ change24h: null, rate: null })).toEqual({
      direction: 'unknown', text: 'Tendencia no disponible',
    });
  });
});

describe('staleNotice', () => {
  const now = Date.parse('2026-12-30T15:00:00Z');

  it('is silent for a recent copy', () => {
    expect(staleNotice({ fetchedAt: '2026-12-30T12:30:00Z', stale: false }, now)).toBeNull();
  });

  it('says how old the copy is when the provider does not answer', () => {
    expect(staleNotice({ fetchedAt: '2026-12-30T10:00:00Z', stale: true }, now))
      .toBe('Datos de hace 5 horas. El INA no responde; el río puede haber cambiado.');
  });

  it('also warns about an old copy kept by the browser', () => {
    expect(staleNotice({ fetchedAt: '2026-12-29T10:00:00Z', stale: false }, now))
      .toBe('Datos de hace 29 horas. El río puede haber cambiado.');
  });
});

describe('recordHeadline', () => {
  const records = { since: '1980-01-02T03:00:00Z', peaks: [{ year: 1983, value: 8, at: '1983-07-01T03:00:00Z' }] };

  it('names the first year of the data', () => {
    expect(recordHeadline(6, records)).toBe('Hoy está 2,00 m por debajo del máximo desde 1980.');
    expect(recordHeadline(8.5, records)).toBe('Hoy iguala o supera el máximo desde 1980.');
  });
});

describe('segments', () => {
  const at = (hour: number) => ({ observedAt: `2026-12-30T${String(hour).padStart(2, '0')}:00:00Z`, value: 1 });

  it('cuts the line where readings are missing for more than three intervals', () => {
    const points = [at(0), at(1), at(4), at(8), at(9)];
    expect(segments(points, 3600).map((part) => part.length)).toEqual([3, 2]);
  });

  it('keeps one line when the interval is unknown', () => {
    expect(segments([at(0), at(20)], null)).toHaveLength(1);
  });
});

describe('axis', () => {
  it('uses a decimal comma', () => {
    expect(axis(4.5)).toBe('4,50');
  });
});

const base = {
  value: 5.42, alertLevel: 4.7, evacuationLevel: 5, state: 'evacuation' as const,
  change24h: 0.11, rate: null, observedAt: '2026-12-30T03:00:00Z',
};

describe('stateLine', () => {
  it('says the state once, followed by the distance', () => {
    expect(stateLine(base)).toBe('Sobre evacuación · 0,42 m por encima');
    expect(stateLine({ ...base, value: 4.8, state: 'alert' })).toBe('Sobre alerta · faltan 0,20 m para evacuación');
    expect(stateLine({ ...base, value: 4, state: 'normal' })).toBe('Normal · faltan 0,70 m para alerta');
    expect(stateLine({ ...base, alertLevel: null, evacuationLevel: null, state: 'unrated' }))
      .toBe('Sin nivel de alerta publicado');
  });
});

describe('summary', () => {
  it('builds a sentence from the data', () => {
    expect(summary(base)).toBe('El río está 0,42 m sobre el nivel de evacuación y subió 11 cm en 24 horas.');
    expect(summary({ ...base, value: 4, state: 'normal', change24h: -0.06 }))
      .toBe('El río está 0,70 m por debajo del nivel de alerta y bajó 6 cm en 24 horas.');
    expect(summary({ ...base, value: 4, state: 'normal', change24h: null }))
      .toBe('El río está 0,70 m por debajo del nivel de alerta.');
  });

  it('does not describe an old reading as the present', () => {
    expect(summary({ ...base, state: 'outdated' })).toContain('No hay datos recientes');
  });
});
