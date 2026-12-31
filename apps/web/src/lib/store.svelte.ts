import { getOverview, getRanking, type Overview, type Ranking } from './api';

const key = 'alertario.favorites';
const copyKey = 'alertario.copy';

function lastCopy(): { overview: Overview; ranking: Ranking } | null {
  try {
    return JSON.parse(localStorage.getItem(copyKey) ?? 'null');
  } catch {
    return null;
  }
}

function saved(): string[] {
  try {
    const value: unknown = JSON.parse(localStorage.getItem(key) ?? '[]');
    return Array.isArray(value) ? value.filter((id): id is string => typeof id === 'string') : [];
  } catch {
    return [];
  }
}

export const app = $state({
  overview: null as Overview | null,
  ranking: null as Ranking | null,
  failed: false,
  loading: false,
  favorites: saved(),
});

export function toggleFavorite(id: string) {
  app.favorites = app.favorites.includes(id)
    ? app.favorites.filter((item) => item !== id)
    : [id, ...app.favorites];
  localStorage.setItem(key, JSON.stringify(app.favorites));
}

export async function refresh() {
  if (app.loading) return;
  app.loading = true;
  try {
    [app.overview, app.ranking] = await Promise.all([getOverview(), getRanking()]);
    app.failed = false;
    try {
      localStorage.setItem(copyKey, JSON.stringify({ overview: app.overview, ranking: app.ranking }));
    } catch {
      // Storage full or blocked: the page still works, without an offline copy.
    }
  } catch {
    app.failed = true;
    const copy = app.overview ? null : lastCopy();
    if (copy) ({ overview: app.overview, ranking: app.ranking } = copy);
  } finally {
    app.loading = false;
  }
}
