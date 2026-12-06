import type {
  AppPreferences,
  WeatherLocation,
  WeatherProviderId,
  WeatherSnapshot,
} from "../types/weather";
import { fetchWeatherSnapshot, searchLocations } from "./openMeteo";
import { logError, logInfo } from "./logger";
import { fetchPwsCurrentObservation, mergePwsObservation } from "./pws";
import {
  fetchQWeatherSnapshot,
  normalizeQWeatherHost,
  searchQWeatherLocations,
} from "./qweather";
import {
  getCachedSnapshot,
  isSnapshotFresh,
  saveCachedSnapshot,
} from "./weatherCache";

export interface WeatherResult {
  snapshot: WeatherSnapshot;
  isFromCache: boolean;
  isStale: boolean;
}

export interface CachedWeatherEntry {
  snapshot: WeatherSnapshot;
  isFresh: boolean;
}

export function getEffectiveProviderId(prefs: AppPreferences): WeatherProviderId {
  if (
    prefs.providerId === "qweather" &&
    normalizeQWeatherHost(prefs.qweatherHost) &&
    prefs.qweatherApiKey.trim().length > 0
  ) {
    return "qweather";
  }
  return "open-meteo";
}

export function getCachedWeatherEntry(
  location: WeatherLocation,
  prefs: AppPreferences,
  isZh: boolean,
): CachedWeatherEntry | null {
  const providerId = getEffectiveProviderId(prefs);
  const record = getCachedSnapshot(
    providerId,
    location.id,
    isZh,
    location.pwsStationId,
  );
  if (!record) return null;
  return {
    snapshot: record.snapshot,
    isFresh: isSnapshotFresh(record),
  };
}

export function getCachedWeather(
  location: WeatherLocation,
  prefs: AppPreferences,
  isZh: boolean,
): WeatherSnapshot | null {
  const entry = getCachedWeatherEntry(location, prefs, isZh);
  return entry?.isFresh ? entry.snapshot : null;
}

export async function getWeather(
  location: WeatherLocation,
  prefs: AppPreferences,
  isZh: boolean,
  options?: { forceRefresh?: boolean; signal?: AbortSignal },
): Promise<WeatherResult> {
  const providerId = getEffectiveProviderId(prefs);
  const cached = getCachedSnapshot(
    providerId,
    location.id,
    isZh,
    location.pwsStationId,
  );

  if (!options?.forceRefresh && cached && isSnapshotFresh(cached)) {
    return {
      snapshot: cached.snapshot,
      isFromCache: true,
      isStale: false,
    };
  }

  try {
    logInfo(
      "weather",
      `Requesting ${providerId} for ${location.displayName} (${location.id})`,
    );
    let snapshot =
      providerId === "qweather"
        ? await fetchQWeatherSnapshot(
            location,
            normalizeQWeatherHost(prefs.qweatherHost)!,
            prefs.qweatherApiKey.trim(),
            isZh,
            options?.signal,
          )
        : await fetchWeatherSnapshot(location, isZh, options?.signal);

    if (location.pwsStationId && prefs.wuPwsApiKey.trim().length > 0) {
      try {
        const obs = await fetchPwsCurrentObservation(
          location.pwsStationId,
          prefs.wuPwsApiKey,
          options?.signal,
        );
        if (obs) {
          snapshot = mergePwsObservation(snapshot, obs);
        }
      } catch (pwsErr) {
        if ((pwsErr as Error).name === "AbortError") throw pwsErr;
        // Fall back gracefully to primary provider current observation
      }
    }

    saveCachedSnapshot(snapshot, isZh);
    return {
      snapshot,
      isFromCache: false,
      isStale: false,
    };
  } catch (err) {
    if ((err as Error).name !== "AbortError") {
      logError("weather", `Provider ${providerId} failed for ${location.id}`, err);
      if (cached) {
        return {
          snapshot: cached.snapshot,
          isFromCache: true,
          isStale: true,
        };
      }
    }
    throw err;
  }
}

export async function searchCities(
  keyword: string,
  prefs: AppPreferences,
  isZh: boolean,
  signal?: AbortSignal,
): Promise<WeatherLocation[]> {
  if (getEffectiveProviderId(prefs) === "qweather") {
    return searchQWeatherLocations(
      keyword,
      normalizeQWeatherHost(prefs.qweatherHost)!,
      prefs.qweatherApiKey.trim(),
      isZh,
      signal,
    );
  }
  return searchLocations(keyword, isZh, signal);
}
