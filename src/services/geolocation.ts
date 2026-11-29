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

async function getRawCoordinates(
  isZh: boolean,
): Promise<{ latitude: number; longitude: number }> {
  if (isTauriRuntime()) {
    return invoke<{ latitude: number; longitude: number }>(
      "get_device_location",
    );
  }

  if (typeof navigator === "undefined" || !("geolocation" in navigator)) {
    throw new Error(
      t(
        isZh,
        "当前环境不支持设备定位。",
        "Device geolocation is unavailable in this environment.",
      ),
    );
  }

  const position = await new Promise<GeolocationPosition>((resolve, reject) => {
    navigator.geolocation.getCurrentPosition(resolve, reject, {
      enableHighAccuracy: false,
      timeout: 10000,
      maximumAge: 300000,
    });
  });

  return {
    latitude: position.coords.latitude,
    longitude: position.coords.longitude,
  };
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
