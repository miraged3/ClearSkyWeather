import type {
  AirQuality,
  DailyForecast,
  HourlyForecast,
  WeatherAlert,
  WeatherAlertSeverity,
  WeatherCondition,
  WeatherLocation,
  WeatherSnapshot,
} from "../types/weather";
import { isDaytimeHour } from "../utils/formatters";

export function normalizeQWeatherHost(raw: string): string | null {
  const trimmed = raw.trim();
  if (!trimmed) return null;
  const candidate = trimmed.includes("://") ? trimmed : `https://${trimmed}`;
  try {
    const url = new URL(candidate);
    if (url.protocol !== "https:" || !url.hostname) return null;
    return `https://${url.host}`;
  } catch {
    return null;
  }
}

export function mapQWeatherIconCode(icon: string): WeatherCondition {
  const code = Number(icon);
  if (code === 100 || code === 150) return "clear";
  if (code === 101 || code === 102 || code === 103 || code === 151 || code === 152 || code === 153) {
    return "partly-cloudy";
  }
  if (code === 104 || code === 154) return "overcast";
  if (code >= 302 && code <= 304) return "thunderstorm";
  if (code === 313 || code === 404 || code === 405 || code === 406 || code === 456) {
    return code === 313 ? "freezing-rain" : "sleet";
  }
  if (code >= 300 && code <= 399) return "rain";
  if (code >= 400 && code <= 499) return "snow";
  if (code === 503 || code === 504 || code === 507 || code === 508) return "sand-dust";
  if (code >= 500 && code <= 515) return code === 502 || code === 511 || code === 512 || code === 513 ? "haze" : "fog";
  if (code === 900) return "hot";
  if (code === 901) return "cold";
  return "cloudy";
}

export function mapQWeatherSeverity(severity: string): WeatherAlertSeverity {
  const normalized = severity.trim().toLowerCase();
  if (normalized === "minor" || normalized === "blue" || normalized === "蓝色") return "minor";
  if (normalized === "moderate" || normalized === "yellow" || normalized === "黄色") return "moderate";
  if (normalized === "severe" || normalized === "orange" || normalized === "橙色") return "severe";
  if (normalized === "extreme" || normalized === "red" || normalized === "红色") return "extreme";
  return "unknown";
}

async function fetchQWeatherJson<T>(
  url: string,
  apiKey: string,
  signal?: AbortSignal,
): Promise<T> {
  const res = await fetch(url, {
    headers: { "X-QW-Api-Key": apiKey },
    signal,
  });
  if (!res.ok) {
    throw new Error(`QWeather HTTP ${res.status}`);
  }
  return (await res.json()) as T;
}

export async function searchQWeatherLocations(
  keyword: string,
  host: string,
  apiKey: string,
  isZh: boolean,
  signal?: AbortSignal,
): Promise<WeatherLocation[]> {
  const url = new URL(`${host}/geo/v2/city/lookup`);
  url.searchParams.set("location", keyword);
  url.searchParams.set("number", "8");
  url.searchParams.set("lang", isZh ? "zh" : "en");

  const data = await fetchQWeatherJson<{
    code: string;
    location?: Array<{
      id: string;
      name: string;
      lat: string;
      lon: string;
      tz?: string;
      adm1?: string;
      country?: string;
    }>;
  }>(url.toString(), apiKey, signal);

  if (data.code !== "200" || !data.location) return [];

  return data.location.map((item) => {
    const lat = Number(item.lat);
    const lon = Number(item.lon);
    return {
      id: `${lat.toFixed(4)},${lon.toFixed(4)}`,
      displayName: item.name,
      latitude: lat,
      longitude: lon,
      timeZoneId: item.tz ?? "Asia/Shanghai",
      administrativeArea: item.adm1,
      country: item.country,
    };
  });
}

export async function fetchQWeatherSnapshot(
  location: WeatherLocation,
  host: string,
  apiKey: string,
  isZh: boolean,
  signal?: AbortSignal,
): Promise<WeatherSnapshot> {
  const coord = `${location.longitude.toFixed(2)},${location.latitude.toFixed(2)}`;
  const lang = isZh ? "zh" : "en";
  const qs = `location=${encodeURIComponent(coord)}&lang=${lang}`;

  const [nowRes, hourlyRes, dailyRes, airRes, alertRes] = await Promise.all([
    fetchQWeatherJson<{
      code: string;
      now?: {
        obsTime: string;
        temp: string;
        feelsLike: string;
        icon: string;
        text: string;
        wind360?: string;
        windSpeed?: string;
        humidity: string;
        precip?: string;
        pressure?: string;
        cloud?: string;
        dew?: string;
      };
    }>(`${host}/v7/weather/now?${qs}`, apiKey, signal),
    fetchQWeatherJson<{
      code: string;
      hourly?: Array<{
        fxTime: string;
        temp: string;
        icon: string;
        text: string;
      }>;
    }>(`${host}/v7/weather/24h?${qs}`, apiKey, signal),
    fetchQWeatherJson<{
      code: string;
      daily?: Array<{
        fxDate: string;
        tempMax: string;
        tempMin: string;
        iconDay: string;
        textDay: string;
        sunrise?: string;
        sunset?: string;
      }>;
    }>(`${host}/v7/weather/7d?${qs}`, apiKey, signal),
    fetchQWeatherJson<{
      code: string;
      now?: { aqi?: string; pm10?: string; pm2p5?: string };
    }>(`${host}/v7/air/now?${qs}`, apiKey, signal).catch(() => null),
    fetchQWeatherJson<{
      code: string;
      warning?: Array<{
        id: string;
        sender?: string;
        pubTime: string;
        title: string;
        endTime?: string;
        severity?: string;
        severityColor?: string;
        typeName?: string;
        text: string;
      }>;
    }>(`${host}/v7/warning/now?${qs}`, apiKey, signal).catch(() => null),
  ]);

  if (nowRes.code !== "200" || !nowRes.now) {
    throw new Error(`QWeather error code ${nowRes.code}`);
  }

  const now = nowRes.now;
  const hourly: HourlyForecast[] = (hourlyRes.hourly ?? []).slice(0, 24).map((h) => ({
    time: h.fxTime,
    temperatureCelsius: Number(h.temp),
    condition: mapQWeatherIconCode(h.icon),
    description: h.text,
  }));

  const daily: DailyForecast[] = (dailyRes.daily ?? []).map((d) => ({
    date: d.fxDate,
    minTempCelsius: Number(d.tempMin),
    maxTempCelsius: Number(d.tempMax),
    condition: mapQWeatherIconCode(d.iconDay),
    description: d.textDay,
    sunrise: d.sunrise || undefined,
    sunset: d.sunset || undefined,
  }));

  let airQuality: AirQuality | undefined;
  if (airRes?.code === "200" && airRes.now?.aqi) {
    airQuality = {
      aqi: Number(airRes.now.aqi),
      pm25: airRes.now.pm2p5 ? Number(airRes.now.pm2p5) : undefined,
      pm10: airRes.now.pm10 ? Number(airRes.now.pm10) : undefined,
    };
  }

  const alerts: WeatherAlert[] = (alertRes?.warning ?? []).map((w) => ({
    id: w.id,
    headline: w.title,
    eventName: w.typeName ?? w.title,
    senderName: w.sender,
    issuedAt: w.pubTime,
    expiresAt: w.endTime,
    severity: mapQWeatherSeverity(w.severityColor || w.severity || ""),
    description: w.text,
  }));

  return {
    providerId: "qweather",
    location,
    fetchedAt: new Date().toISOString(),
    current: {
      observedAt: now.obsTime,
      isDay: isDaytimeHour(now.obsTime),
      temperatureCelsius: Number(now.temp),
      feelsLikeCelsius: Number(now.feelsLike),
      humidityPercent: Number(now.humidity),
      condition: mapQWeatherIconCode(now.icon),
      description: now.text,
      windDirectionDegrees: now.wind360 ? Number(now.wind360) : undefined,
      windSpeedKmh: now.windSpeed ? Number(now.windSpeed) : undefined,
      precipitationMm: now.precip ? Number(now.precip) : undefined,
      pressureHpa: now.pressure ? Number(now.pressure) : undefined,
      cloudCoverPercent: now.cloud ? Number(now.cloud) : undefined,
      dewPointCelsius: now.dew ? Number(now.dew) : undefined,
    },
    hourly,
    daily,
    airQuality,
    alerts,
  };
}
