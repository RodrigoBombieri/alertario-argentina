import { getOverview, getRanking, type Overview, type Ranking } from './api';
import type { Group } from './format';

const key = 'alertario.favorites';
// Each part keeps its own offline copy, so one failing does not spoil the other.
const overviewCopy = 'alertario.copy.overview';
const rankingCopy = 'alertario.copy.ranking';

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
  /** The heights could not be refreshed. */
  failed: false,
  rankingFailed: false,
  loading: false,
  favorites: saved(),
  // Kept here so they survive going into a station and back.
  filters: { query: '', river: '', group: '' as Group | '', order: 'severity' },
});

export function toggleFavorite(id: string) {
  app.favorites = app.favorites.includes(id)
    ? app.favorites.filter((item) => item !== id)
    : [id, ...app.favorites];
  localStorage.setItem(key, JSON.stringify(app.favorites));
}

// Returns the fresh data, or the saved copy when there is nothing on screen yet.
async function load<T>(request: () => Promise<T>, copyKey: string, current: T | null) {
  try {
    const value = await request();
    try {
      localStorage.setItem(copyKey, JSON.stringify(value));
    } catch {
      // Storage full or blocked: the page still works, without an offline copy.
    }
    return { value, failed: false };
  } catch {
    let value = current;
    if (!value) {
      try {
        value = JSON.parse(localStorage.getItem(copyKey) ?? 'null') as T | null;
      } catch {
        // An unreadable copy counts as no copy.
      }
    }
    return { value, failed: true };
  }
}

export async function refresh() {
  if (app.loading) return;
  app.loading = true;
  await Promise.all([
    load(getOverview, overviewCopy, app.overview).then((result) => {
      app.overview = result.value;
      app.failed = result.failed;
    }),
    load(getRanking, rankingCopy, app.ranking).then((result) => {
      app.ranking = result.value;
      app.rankingFailed = result.failed;
    }),
  ]);
  app.loading = false;
}
