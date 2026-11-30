import type { WeatherProviderId, WeatherSnapshot } from "../types/weather";

const CACHE_KEY = "clearsky.cache.v1";
const CACHE_TTL_MS = 10 * 60 * 1000;

export interface CachedWeatherRecord {
  snapshot: WeatherSnapshot;
  expiresAt: number;
}

type CacheStore = Record<string, CachedWeatherRecord>;

function buildCacheKey(
  providerId: WeatherProviderId,
  locationId: string,
  pwsStationId?: string,
): string {
  return `${providerId}:${locationId}:${pwsStationId ?? ""}`;
}

function readStore(): CacheStore {
  try {
    const raw = localStorage.getItem(CACHE_KEY);
    if (!raw) return {};
    return JSON.parse(raw) as CacheStore;
  } catch {
    return {};
  }
}

function writeStore(store: CacheStore): void {
  try {
    localStorage.setItem(CACHE_KEY, JSON.stringify(store));
  } catch {
    // Ignore localStorage quota errors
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
  pwsStationId?: string,
): CachedWeatherRecord | null {
  const store = readStore();
  return store[buildCacheKey(providerId, locationId, pwsStationId)] ?? null;
}

export function saveCachedSnapshot(
  snapshot: WeatherSnapshot,
  nowMs = Date.now(),
): CachedWeatherRecord {
  const store = readStore();
  const key = buildCacheKey(
    snapshot.providerId,
    snapshot.location.id,
    snapshot.location.pwsStationId,
  );
  const record: CachedWeatherRecord = {
    snapshot,
    expiresAt: nowMs + CACHE_TTL_MS,
  };
  store[key] = record;
  writeStore(store);
  return record;
}
