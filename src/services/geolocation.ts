import { invoke } from "@tauri-apps/api/core";
import type { WeatherLocation } from "../types/weather";
import { t } from "../i18n/strings";

function isTauriRuntime(): boolean {
  return typeof window !== "undefined" && "__TAURI_INTERNALS__" in window;
}

export function formatReverseGeocodedName(
  data: {
    city?: string;
    locality?: string;
    principalSubdivision?: string;
  },
  isZh: boolean,
): string | null {
  const city = data.city?.trim() ?? "";
  let locality = data.locality?.trim() ?? "";
  if (
    city &&
    locality.length > city.length &&
    locality.toLowerCase().startsWith(city.toLowerCase())
  ) {
    locality = locality.slice(city.length).trim();
  }

  const parts: string[] = [];

  if (city) {
    parts.push(city);
  }
  if (
    locality &&
    !parts.some((p) => p.toLowerCase() === locality.toLowerCase())
  ) {
    parts.push(locality);
  }

  if (parts.length > 0) {
    const bothCjk =
      isZh &&
      parts.length === 2 &&
      /[\u4e00-\u9fff]/.test(parts[0]) &&
      /[\u4e00-\u9fff]/.test(parts[1]);
    return parts.join(bothCjk ? " " : ", ");
  }

  const subdivision = data.principalSubdivision?.trim();
  return subdivision || null;
}

async function fetchWithTimeout(
  url: string,
  timeoutMs = 8000,
): Promise<Response> {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);
  try {
    return await fetch(url, { signal: controller.signal });
  } finally {
    clearTimeout(timer);
  }
}

function parseFiniteCoordinates(
  rawLat: unknown,
  rawLon: unknown,
): { latitude: number; longitude: number } | null {
  const latitude = Number(rawLat);
  const longitude = Number(rawLon);
  if (Number.isFinite(latitude) && Number.isFinite(longitude)) {
    return { latitude, longitude };
  }
  return null;
}

/**
 * Resolves approximate coordinates via public IP geolocation endpoints.
 */
export async function fetchIpCoordinates(): Promise<{
  latitude: number;
  longitude: number;
}> {
  try {
    const res = await fetchWithTimeout("https://get.geojs.io/v1/ip/geo.json");
    if (res.ok) {
      const data = (await res.json()) as {
        latitude?: string | number;
        longitude?: string | number;
      };
      const coords = parseFiniteCoordinates(data.latitude, data.longitude);
      if (coords) return coords;
    }
  } catch {
    // Fall through to secondary IP geolocation provider
  }

  try {
    const res = await fetchWithTimeout("https://ipwho.is/");
    if (res.ok) {
      const data = (await res.json()) as {
        success?: boolean;
        latitude?: string | number;
        longitude?: string | number;
      };
      if (data.success !== false) {
        const coords = parseFiniteCoordinates(data.latitude, data.longitude);
        if (coords) return coords;
      }
    }
  } catch {
    // Both providers failed
  }

  throw new Error("IP geolocation failed");
}

async function getRawCoordinates(
  _isZh: boolean,
): Promise<{ latitude: number; longitude: number }> {
  if (isTauriRuntime()) {
    try {
      return await invoke<{ latitude: number; longitude: number }>(
        "get_device_location",
      );
    } catch (err) {
      console.warn(
        "Native geolocation failed, falling back to IP geolocation:",
        err,
      );
      return fetchIpCoordinates();
    }
  }

  if (typeof navigator !== "undefined" && "geolocation" in navigator) {
    try {
      const position = await new Promise<GeolocationPosition>(
        (resolve, reject) => {
          navigator.geolocation.getCurrentPosition(resolve, reject, {
            enableHighAccuracy: false,
            timeout: 10000,
            maximumAge: 300000,
          });
        },
      );

      return {
        latitude: position.coords.latitude,
        longitude: position.coords.longitude,
      };
    } catch (err) {
      console.warn(
        "Browser geolocation failed, falling back to IP geolocation:",
        err,
      );
    }
  }

  return fetchIpCoordinates();
}

export async function locateCurrentCity(isZh: boolean): Promise<WeatherLocation> {
  const { latitude: lat, longitude: lon } = await getRawCoordinates(isZh);

  let displayName = t(isZh, "当前位置", "Current location");
  let administrativeArea: string | undefined;
  let country: string | undefined;

  try {
    const url = new URL(
      "https://api.bigdatacloud.net/data/reverse-geocode-client",
    );
    url.searchParams.set("latitude", String(lat));
    url.searchParams.set("longitude", String(lon));
    url.searchParams.set("localityLanguage", isZh ? "zh-Hans" : "en");

    const res = await fetch(url.toString());
    if (res.ok) {
      const data = (await res.json()) as {
        city?: string;
        locality?: string;
        principalSubdivision?: string;
        countryName?: string;
      };
      const resolvedName = formatReverseGeocodedName(data, isZh);
      if (resolvedName) displayName = resolvedName;
      administrativeArea = data.principalSubdivision;
      country = data.countryName;
    }
  } catch {
    // Fall back to generic "Current location" label if reverse geocoding fails
  }

  return {
    id: `${lat.toFixed(4)},${lon.toFixed(4)}`,
    displayName,
    latitude: lat,
    longitude: lon,
    timeZoneId: "auto",
    administrativeArea,
    country,
    isDeviceLocation: true,
  };
}
