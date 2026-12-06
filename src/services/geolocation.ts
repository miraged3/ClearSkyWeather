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
  signal?: AbortSignal,
): Promise<Response> {
  const controller = new AbortController();
  const onAbort = () => controller.abort();
  if (signal?.aborted) {
    controller.abort();
  } else {
    signal?.addEventListener("abort", onAbort, { once: true });
  }
  const timer = setTimeout(() => controller.abort(), timeoutMs);
  try {
    return await fetch(url, { signal: controller.signal });
  } finally {
    clearTimeout(timer);
    signal?.removeEventListener("abort", onAbort);
  }
}

export interface ReverseGeocodedPlace {
  displayName: string;
  administrativeArea?: string;
  country?: string;
}

export function isPlaceholderLocationName(name: string): boolean {
  const normalized = name.trim().toLowerCase();
  return (
    normalized.length === 0 ||
    normalized === "当前位置" ||
    normalized === "current location"
  );
}

async function reverseGeocodeWithBigDataCloud(
  lat: number,
  lon: number,
  isZh: boolean,
  signal?: AbortSignal,
): Promise<ReverseGeocodedPlace | null> {
  const url = new URL(
    "https://api.bigdatacloud.net/data/reverse-geocode-client",
  );
  url.searchParams.set("latitude", String(lat));
  url.searchParams.set("longitude", String(lon));
  url.searchParams.set("localityLanguage", isZh ? "zh-Hans" : "en");

  const res = await fetchWithTimeout(url.toString(), 8000, signal);
  if (!res.ok) return null;

  const data = (await res.json()) as {
    city?: string;
    locality?: string;
    principalSubdivision?: string;
    countryName?: string;
  };
  const displayName = formatReverseGeocodedName(data, isZh);
  if (!displayName || isPlaceholderLocationName(displayName)) return null;

  return {
    displayName,
    administrativeArea: data.principalSubdivision?.trim() || undefined,
    country: data.countryName?.trim() || undefined,
  };
}

async function reverseGeocodeWithNominatim(
  lat: number,
  lon: number,
  isZh: boolean,
  signal?: AbortSignal,
): Promise<ReverseGeocodedPlace | null> {
  const url = new URL("https://nominatim.openstreetmap.org/reverse");
  url.searchParams.set("format", "jsonv2");
  url.searchParams.set("lat", String(lat));
  url.searchParams.set("lon", String(lon));
  url.searchParams.set("zoom", "10");
  url.searchParams.set("accept-language", isZh ? "zh-CN" : "en");

  const res = await fetchWithTimeout(url.toString(), 8000, signal);
  if (!res.ok) return null;

  const data = (await res.json()) as {
    name?: string;
    address?: {
      city?: string;
      municipality?: string;
      town?: string;
      village?: string;
      county?: string;
      city_district?: string;
      district?: string;
      suburb?: string;
      state?: string;
      region?: string;
      country?: string;
    };
  };

  const addr = data.address ?? {};
  const state = addr.state?.trim() || addr.region?.trim() || "";
  const rawCity =
    addr.city?.trim() ||
    addr.municipality?.trim() ||
    addr.town?.trim() ||
    addr.village?.trim() ||
    addr.county?.trim() ||
    "";
  const rawLocality =
    addr.city_district?.trim() ||
    addr.district?.trim() ||
    addr.suburb?.trim() ||
    "";

  const isChineseMunicipalityDistrict =
    isZh &&
    state.endsWith("市") &&
    rawCity.length > 0 &&
    rawCity !== state &&
    rawLocality.length === 0;

  const city = isChineseMunicipalityDistrict
    ? state
    : rawCity || data.name?.trim() || "";
  const locality = isChineseMunicipalityDistrict ? rawCity : rawLocality;

  const displayName = formatReverseGeocodedName(
    { city, locality, principalSubdivision: state },
    isZh,
  );
  if (!displayName || isPlaceholderLocationName(displayName)) return null;

  return {
    displayName,
    administrativeArea: state || undefined,
    country: addr.country?.trim() || undefined,
  };
}

/**
 * Resolves a human-readable place name from coordinates using BigDataCloud
 * with an OpenStreetMap Nominatim fallback.
 */
export async function reverseGeocodeCoordinates(
  lat: number,
  lon: number,
  isZh: boolean,
  signal?: AbortSignal,
): Promise<ReverseGeocodedPlace | null> {
  const providers = [reverseGeocodeWithBigDataCloud, reverseGeocodeWithNominatim];
  for (const provider of providers) {
    if (signal?.aborted) return null;
    try {
      const resolved = await provider(lat, lon, isZh, signal);
      if (resolved) return resolved;
    } catch {
      // Try next reverse geocoding provider
    }
  }
  return null;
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

  const resolved = await reverseGeocodeCoordinates(lat, lon, isZh);

  return {
    id: `${lat.toFixed(4)},${lon.toFixed(4)}`,
    displayName: resolved?.displayName ?? t(isZh, "当前位置", "Current location"),
    latitude: lat,
    longitude: lon,
    timeZoneId: "auto",
    administrativeArea: resolved?.administrativeArea,
    country: resolved?.country,
    isDeviceLocation: true,
  };
}
