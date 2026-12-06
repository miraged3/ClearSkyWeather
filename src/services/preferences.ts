import { resolveIsZh } from "../i18n/strings";
import type { AppPreferences, WeatherLocation } from "../types/weather";

const PREFS_KEY = "clearsky.preferences.v1";
const CITIES_KEY = "clearsky.cities.v1";
const ACTIVE_CITY_KEY = "clearsky.activeCityId.v1";

export const DEFAULT_PREFERENCES: AppPreferences = {
  temperatureUnit: "celsius",
  pressureUnit: "hpa",
  windSpeedUnit: "kmh",
  precipitationUnit: "mm",
  aqiStandard: "auto",
  dailyView: "list",
  language: "system",
  theme: "system",
  refreshOnStartup: true,
  minimizeToTray: true,
  alertNotificationsEnabled: false,
  weatherAnimationsEnabled: true,
  providerId: "open-meteo",
  qweatherHost: "",
  qweatherApiKey: "",
  wuPwsApiKey: "",
};

export function getDefaultLocations(isZh = resolveIsZh("system")): WeatherLocation[] {
  return [
    {
      id: "39.9042,116.4074",
      displayName: isZh ? "北京" : "Beijing",
      latitude: 39.9042,
      longitude: 116.4074,
      timeZoneId: "Asia/Shanghai",
      administrativeArea: isZh ? "北京市" : "Beijing",
      country: isZh ? "中国" : "China",
    },
  ];
}

export const DEFAULT_LOCATIONS: WeatherLocation[] = getDefaultLocations(true);

export interface LegacyStoredData {
  qweatherApiKey?: string;
  wuPwsApiKey?: string;
  customBackgroundDataUrl?: string;
}

export function extractLegacyStoredData(): LegacyStoredData {
  try {
    const raw = localStorage.getItem(PREFS_KEY);
    if (!raw) return {};
    const parsed = JSON.parse(raw) as Partial<AppPreferences>;
    return {
      qweatherApiKey:
        typeof parsed.qweatherApiKey === "string" && parsed.qweatherApiKey.trim()
          ? parsed.qweatherApiKey.trim()
          : undefined,
      wuPwsApiKey:
        typeof parsed.wuPwsApiKey === "string" && parsed.wuPwsApiKey.trim()
          ? parsed.wuPwsApiKey.trim()
          : undefined,
      customBackgroundDataUrl:
        typeof parsed.customBackgroundDataUrl === "string" &&
        parsed.customBackgroundDataUrl.length > 0
          ? parsed.customBackgroundDataUrl
          : undefined,
    };
  } catch {
    return {};
  }
}

export function loadPreferences(): AppPreferences {
  try {
    const raw = localStorage.getItem(PREFS_KEY);
    if (!raw) return DEFAULT_PREFERENCES;
    const parsed = JSON.parse(raw) as Partial<AppPreferences>;
    return {
      ...DEFAULT_PREFERENCES,
      ...parsed,
      qweatherApiKey: "",
      wuPwsApiKey: "",
      customBackgroundDataUrl: undefined,
    };
  } catch {
    return DEFAULT_PREFERENCES;
  }
}

export function savePreferences(prefs: AppPreferences): boolean {
  try {
    const sanitized: AppPreferences = {
      ...prefs,
      qweatherApiKey: "",
      wuPwsApiKey: "",
      customBackgroundDataUrl: undefined,
    };
    localStorage.setItem(PREFS_KEY, JSON.stringify(sanitized));
    return true;
  } catch {
    return false;
  }
}

export function loadSavedLocations(isZh?: boolean): WeatherLocation[] {
  try {
    const raw = localStorage.getItem(CITIES_KEY);
    if (!raw) return getDefaultLocations(isZh);
    const parsed = JSON.parse(raw) as WeatherLocation[];
    return parsed.length > 0 ? parsed : getDefaultLocations(isZh);
  } catch {
    return getDefaultLocations(isZh);
  }
}

export function saveSavedLocations(locations: WeatherLocation[]): boolean {
  try {
    localStorage.setItem(CITIES_KEY, JSON.stringify(locations));
    return true;
  } catch {
    return false;
  }
}

export function loadActiveLocationId(isZh?: boolean): string {
  try {
    return (
      localStorage.getItem(ACTIVE_CITY_KEY) ?? getDefaultLocations(isZh)[0].id
    );
  } catch {
    return getDefaultLocations(isZh)[0].id;
  }
}

export function saveActiveLocationId(id: string): boolean {
  try {
    localStorage.setItem(ACTIVE_CITY_KEY, id);
    return true;
  } catch {
    return false;
  }
}
