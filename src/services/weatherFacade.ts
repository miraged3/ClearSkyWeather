import type {
  AppPreferences,
  WeatherLocation,
  WeatherProviderId,
  WeatherSnapshot,
} from "../types/weather";
import { fetchWeatherSnapshot, searchLocations } from "./openMeteo";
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

export function getCachedWeather(
  location: WeatherLocation,
  prefs: AppPreferences,
): WeatherSnapshot | null {
  const providerId = getEffectiveProviderId(prefs);
  return getCachedSnapshot(providerId, location.id, location.pwsStationId)?.snapshot ?? null;
}

export async function getWeather(
  location: WeatherLocation,
  prefs: AppPreferences,
  isZh: boolean,
  options?: { forceRefresh?: boolean; signal?: AbortSignal },
): Promise<WeatherResult> {
  const providerId = getEffectiveProviderId(prefs);
  const cached = getCachedSnapshot(providerId, location.id, location.pwsStationId);

  if (!options?.forceRefresh && cached && isSnapshotFresh(cached)) {
    return {
      snapshot: cached.snapshot,
      isFromCache: true,
      isStale: false,
    };
  }

  try {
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

    saveCachedSnapshot(snapshot);
    return {
      snapshot,
      isFromCache: false,
      isStale: false,
    };
  } catch (err) {
    if ((err as Error).name !== "AbortError" && cached) {
      return {
        snapshot: cached.snapshot,
        isFromCache: true,
        isStale: true,
      };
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
