import type { AppPreferences, WeatherLocation } from "../types/weather";

const PREFS_KEY = "clearsky.preferences.v1";
const CITIES_KEY = "clearsky.cities.v1";
const ACTIVE_CITY_KEY = "clearsky.activeCityId.v1";

export const DEFAULT_PREFERENCES: AppPreferences = {
  temperatureUnit: "celsius",
  pressureUnit: "hpa",
  dailyView: "list",
  language: "system",
  theme: "system",
  refreshOnStartup: true,
  minimizeToTray: true,
  weatherAnimationsEnabled: true,
  providerId: "open-meteo",
  qweatherHost: "",
  qweatherApiKey: "",
  wuPwsApiKey: "",
};

export const DEFAULT_LOCATIONS: WeatherLocation[] = [
  {
    id: "39.9042,116.4074",
    displayName: "北京",
    latitude: 39.9042,
    longitude: 116.4074,
    timeZoneId: "Asia/Shanghai",
    administrativeArea: "Beijing",
    country: "China",
  },
];

export function loadPreferences(): AppPreferences {
  try {
    const raw = localStorage.getItem(PREFS_KEY);
    if (!raw) return DEFAULT_PREFERENCES;
    return { ...DEFAULT_PREFERENCES, ...JSON.parse(raw) };
  } catch {
    return DEFAULT_PREFERENCES;
  }
}

export function savePreferences(prefs: AppPreferences): void {
  localStorage.setItem(PREFS_KEY, JSON.stringify(prefs));
}

export function loadSavedLocations(): WeatherLocation[] {
  try {
    const raw = localStorage.getItem(CITIES_KEY);
    if (!raw) return DEFAULT_LOCATIONS;
    const parsed = JSON.parse(raw) as WeatherLocation[];
    return parsed.length > 0 ? parsed : DEFAULT_LOCATIONS;
  } catch {
    return DEFAULT_LOCATIONS;
  }
}

export function saveSavedLocations(locations: WeatherLocation[]): void {
  localStorage.setItem(CITIES_KEY, JSON.stringify(locations));
}

export function loadActiveLocationId(): string {
  return localStorage.getItem(ACTIVE_CITY_KEY) ?? DEFAULT_LOCATIONS[0].id;
}

export function saveActiveLocationId(id: string): void {
  localStorage.setItem(ACTIVE_CITY_KEY, id);
}
