import type { WeatherProviderId, WeatherSnapshot } from "../types/weather";

const CACHE_KEY = "clearsky.cache.v2";
const LEGACY_CACHE_KEY = "clearsky.cache.v1";
const CACHE_TTL_MS = 10 * 60 * 1000;

export interface CachedWeatherRecord {
  snapshot: WeatherSnapshot;
  expiresAt: number;
}

type CacheStore = Record<string, CachedWeatherRecord>;

export function buildCacheKey(
  providerId: WeatherProviderId,
  locationId: string,
  isZh: boolean,
  pwsStationId?: string,
): string {
  const langKey = isZh ? "zh" : "en";
  return `${providerId}:${locationId}:${langKey}:${pwsStationId ?? ""}`;
}

function readStore(): CacheStore {
  try {
    try {
      localStorage.removeItem(LEGACY_CACHE_KEY);
    } catch {
      // Ignore cleanup errors
    }
    const raw = localStorage.getItem(CACHE_KEY);
    if (!raw) return {};
    return JSON.parse(raw) as CacheStore;
  } catch {
    return {};
  }
}

function writeStore(store: CacheStore, nowMs = Date.now()): void {
  try {
    localStorage.setItem(CACHE_KEY, JSON.stringify(store));
    return;
  } catch {
    // Prune expired records first, then oldest records until quota fits
  }

  const pruned: CacheStore = {};
  for (const [k, v] of Object.entries(store)) {
    if (isSnapshotFresh(v, nowMs)) {
      pruned[k] = v;
    }
  }

  const entries = Object.entries(pruned).sort(
    (a, b) => a[1].expiresAt - b[1].expiresAt,
  );
  while (entries.length > 0) {
    try {
      localStorage.setItem(
        CACHE_KEY,
        JSON.stringify(Object.fromEntries(entries)),
      );
      return;
    } catch {
      entries.shift();
    }
  }
}

export function isSnapshotFresh(
  record: CachedWeatherRecord | null | undefined,
  nowMs = Date.now(),
): boolean {
  return Boolean(record && record.expiresAt > nowMs);
}

export function getCachedSnapshot(
  providerId: WeatherProviderId,
  locationId: string,
  isZh: boolean,
  pwsStationId?: string,
): CachedWeatherRecord | null {
  const store = readStore();
  return store[buildCacheKey(providerId, locationId, isZh, pwsStationId)] ?? null;
}

export function saveCachedSnapshot(
  snapshot: WeatherSnapshot,
  isZh: boolean,
  nowMs = Date.now(),
): CachedWeatherRecord {
  const store = readStore();
  const key = buildCacheKey(
    snapshot.providerId,
    snapshot.location.id,
    isZh,
    snapshot.location.pwsStationId,
  );
  const record: CachedWeatherRecord = {
    snapshot,
    expiresAt: nowMs + CACHE_TTL_MS,
  };
  store[key] = record;
  writeStore(store, nowMs);
  return record;
}
