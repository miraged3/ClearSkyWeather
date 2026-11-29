import type { WeatherSnapshot } from "../types/weather";

export interface NearbyPwsStation {
  stationId: string;
  neighborhood?: string;
  distanceKm?: number;
}

export interface PwsCurrentObservation {
  stationId: string;
  neighborhood?: string;
  observedAt?: string;
  temperatureCelsius?: number;
  feelsLikeCelsius?: number;
  humidityPercent?: number;
  windDirectionDegrees?: number;
  windSpeedKmh?: number;
  pressureHpa?: number;
  precipitationMm?: number;
  dewPointCelsius?: number;
}

const STATION_ID_REGEX = /^[A-Z0-9_-]{3,24}$/;

export function normalizePwsStationId(raw: string): string | null {
  const normalized = raw.trim().toUpperCase();
  if (!normalized || !STATION_ID_REGEX.test(normalized)) {
    return null;
  }
  return normalized;
}

export function parseNearbyPwsStationsResponse(
  data: unknown,
): NearbyPwsStation[] {
  const loc = (data as { location?: Record<string, unknown> })?.location;
  if (!loc || !Array.isArray(loc.stationId)) {
    return [];
  }

  const stationIds = loc.stationId as Array<unknown>;
  const neighborhoods = Array.isArray(loc.stationName)
    ? (loc.stationName as Array<unknown>)
    : [];
  const distances = Array.isArray(loc.distanceKm)
    ? (loc.distanceKm as Array<unknown>)
    : [];

  const result: NearbyPwsStation[] = [];
  for (let i = 0; i < stationIds.length; i++) {
    const rawId = stationIds[i];
    if (typeof rawId !== "string") continue;
    const id = normalizePwsStationId(rawId);
    if (!id) continue;
    const name = neighborhoods[i];
    const dist = distances[i];
    result.push({
      stationId: id,
      neighborhood:
        typeof name === "string" && name.trim().length > 0
          ? name.trim()
          : undefined,
      distanceKm: typeof dist === "number" ? dist : undefined,
    });
  }
  return result;
}

export function parsePwsObservationResponse(
  data: unknown,
): PwsCurrentObservation | null {
  const observations = (data as { observations?: Array<Record<string, unknown>> })
    ?.observations;
  if (!Array.isArray(observations) || observations.length === 0) {
    return null;
  }

  const obs = observations[0];
  const rawId = typeof obs.stationID === "string" ? obs.stationID : "";
  const stationId = normalizePwsStationId(rawId);
  if (!stationId) return null;

  const metric =
    obs.metric && typeof obs.metric === "object"
      ? (obs.metric as Record<string, unknown>)
      : {};

  const num = (v: unknown): number | undefined =>
    typeof v === "number" && Number.isFinite(v) ? v : undefined;

  const temp = num(metric.temp);
  const heatIndex = num(metric.heatIndex);
  const windChill = num(metric.windChill);
  const feelsLike =
    temp !== undefined && temp >= 27 && heatIndex !== undefined
      ? heatIndex
      : temp !== undefined && temp <= 10 && windChill !== undefined
        ? windChill
        : heatIndex ?? windChill ?? temp;

  return {
    stationId,
    neighborhood:
      typeof obs.neighborhood === "string" && obs.neighborhood.trim().length > 0
        ? obs.neighborhood.trim()
        : undefined,
    observedAt:
      typeof obs.obsTimeLocal === "string"
        ? obs.obsTimeLocal.replace(" ", "T")
        : typeof obs.obsTimeUtc === "string"
          ? obs.obsTimeUtc
          : undefined,
    temperatureCelsius: temp,
    feelsLikeCelsius: feelsLike,
    humidityPercent: num(obs.humidity) !== undefined ? Math.round(num(obs.humidity)!) : undefined,
    windDirectionDegrees: num(obs.winddir),
    windSpeedKmh: num(metric.windSpeed),
    pressureHpa: num(metric.pressure),
    precipitationMm: num(metric.precipTotal),
    dewPointCelsius: num(metric.dewpt),
  };
}

export function mergePwsObservation(
  snapshot: WeatherSnapshot,
  obs: PwsCurrentObservation,
): WeatherSnapshot {
  return {
    ...snapshot,
    pwsStation: {
      stationId: obs.stationId,
      neighborhood: obs.neighborhood,
    },
    current: {
      ...snapshot.current,
      observedAt: obs.observedAt ?? snapshot.current.observedAt,
      temperatureCelsius:
        obs.temperatureCelsius ?? snapshot.current.temperatureCelsius,
      feelsLikeCelsius:
        obs.feelsLikeCelsius ?? snapshot.current.feelsLikeCelsius,
      humidityPercent: obs.humidityPercent ?? snapshot.current.humidityPercent,
      windDirectionDegrees:
        obs.windDirectionDegrees ?? snapshot.current.windDirectionDegrees,
      windSpeedKmh: obs.windSpeedKmh ?? snapshot.current.windSpeedKmh,
      pressureHpa: obs.pressureHpa ?? snapshot.current.pressureHpa,
      precipitationMm:
        obs.precipitationMm ?? snapshot.current.precipitationMm,
      dewPointCelsius: obs.dewPointCelsius ?? snapshot.current.dewPointCelsius,
    },
  };
}

export async function fetchNearbyPwsStations(
  latitude: number,
  longitude: number,
  apiKey: string,
  signal?: AbortSignal,
): Promise<NearbyPwsStation[]> {
  const url = new URL("https://api.weather.com/v3/location/near");
  url.searchParams.set("geocode", `${latitude.toFixed(4)},${longitude.toFixed(4)}`);
  url.searchParams.set("product", "pws");
  url.searchParams.set("format", "json");
  url.searchParams.set("apiKey", apiKey.trim());

  const res = await fetch(url.toString(), { signal });
  if (!res.ok) {
    throw new Error(`WU nearby PWS HTTP ${res.status}`);
  }
  const data = (await res.json()) as unknown;
  return parseNearbyPwsStationsResponse(data);
}

export async function fetchPwsCurrentObservation(
  stationId: string,
  apiKey: string,
  signal?: AbortSignal,
): Promise<PwsCurrentObservation | null> {
  const normalized = normalizePwsStationId(stationId);
  if (!normalized) return null;

  const url = new URL("https://api.weather.com/v2/pws/observations/current");
  url.searchParams.set("stationId", normalized);
  url.searchParams.set("format", "json");
  url.searchParams.set("units", "m");
  url.searchParams.set("numericPrecision", "decimal");
  url.searchParams.set("apiKey", apiKey.trim());

  const res = await fetch(url.toString(), { signal });
  if (!res.ok) {
    throw new Error(`WU PWS observation HTTP ${res.status}`);
  }
  const data = (await res.json()) as unknown;
  return parsePwsObservationResponse(data);
}
