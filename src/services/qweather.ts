import type {
  AirQuality,
  DailyForecast,
  HourlyForecast,
  MinutelyPrecipitationPoint,
  WeatherAlert,
  WeatherAlertSeverity,
  WeatherCondition,
  WeatherLocation,
  WeatherSnapshot,
} from "../types/weather";
import { computeUsAqi } from "../utils/aqi";
import { isDaytimeHour } from "../utils/formatters";
import { logError, logInfo, logWarn } from "./logger";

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

export function isQWeatherNightIcon(icon: string): boolean {
  const code = Number(icon);
  return (
    (code >= 150 && code <= 154) ||
    code === 350 ||
    code === 351 ||
    code === 456 ||
    code === 457
  );
}

function parseIsoUtcOffsetSeconds(isoStr: string): number | undefined {
  if (isoStr.endsWith("Z")) return 0;
  const match = isoStr.match(/([+-])(\d{2}):(\d{2})$/);
  if (!match) return undefined;
  const sign = match[1] === "-" ? -1 : 1;
  const hours = Number(match[2]);
  const minutes = Number(match[3]);
  return sign * (hours * 3600 + minutes * 60);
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
    let bodyText = "";
    try {
      bodyText = (await res.text()).slice(0, 240);
    } catch {
      // Ignore body read error
    }
    logError("qweather", `HTTP ${res.status} from ${url}: ${bodyText}`);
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
      providerLocationId: item.id,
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
  // QWeather /v7/* endpoints require either a LocationID or lon,lat with at most 2 decimal places
  const locationParam =
    location.providerLocationId ??
    `${location.longitude.toFixed(2)},${location.latitude.toFixed(2)}`;
  const lang = isZh ? "zh" : "en";
  const qs = `location=${encodeURIComponent(locationParam)}&lang=${lang}`;
  logInfo("qweather", `Fetching weather from ${host} (${qs})`);

  const [nowRes, hourlyRes, dailyRes, airRes, alertRes, minutelyRes] =
    await Promise.all([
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
          vis?: string;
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
          pop?: string;
        }>;
      }>(`${host}/v7/weather/24h?${qs}`, apiKey, signal).catch((err) => {
        if ((err as Error).name === "AbortError") throw err;
        logWarn("qweather", `24h forecast unavailable: ${String(err)}`);
        return { code: "error" as const, hourly: undefined };
      }),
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
          uvIndex?: string;
          windSpeedDay?: string;
          wind360Day?: string;
          humidity?: string;
          precip?: string;
          pressure?: string;
        }>;
      }>(`${host}/v7/weather/7d?${qs}`, apiKey, signal).catch((err) => {
        if ((err as Error).name === "AbortError") throw err;
        logWarn("qweather", `7d forecast unavailable: ${String(err)}`);
        return { code: "error" as const, daily: undefined };
      }),
      fetchQWeatherJson<{
        code: string;
        now?: {
          aqi?: string;
          pm10?: string;
          pm2p5?: string;
          no2?: string;
          so2?: string;
          co?: string;
          o3?: string;
        };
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
      fetchQWeatherJson<{
        code: string;
        summary?: string;
        minutely?: Array<{
          fxTime: string;
          precip: string;
          type?: string;
        }>;
      }>(`${host}/v7/minutely/5m?${qs}`, apiKey, signal).catch(() => null),
    ]);

  if (nowRes.code !== "200" || !nowRes.now) {
    logError("qweather", `now endpoint returned code=${nowRes.code}`);
    throw new Error(`QWeather error code ${nowRes.code}`);
  }

  const now = nowRes.now;
  const hourly: HourlyForecast[] = (hourlyRes.hourly ?? []).slice(0, 24).map((h) => ({
    time: h.fxTime,
    temperatureCelsius: Number(h.temp),
    condition: mapQWeatherIconCode(h.icon),
    description: h.text,
    precipitationProbability: h.pop ? Number(h.pop) : undefined,
  }));

  const daily: DailyForecast[] = (dailyRes.daily ?? []).map((d) => ({
    date: d.fxDate,
    minTempCelsius: Number(d.tempMin),
    maxTempCelsius: Number(d.tempMax),
    condition: mapQWeatherIconCode(d.iconDay),
    description: d.textDay,
    sunrise: d.sunrise || undefined,
    sunset: d.sunset || undefined,
    uvIndexMax: d.uvIndex ? Number(d.uvIndex) : undefined,
    windSpeedMaxKmh: d.windSpeedDay ? Number(d.windSpeedDay) : undefined,
    windDirectionDegrees: d.wind360Day ? Number(d.wind360Day) : undefined,
    humidityPercent: d.humidity ? Number(d.humidity) : undefined,
    precipitationMmSum: d.precip ? Number(d.precip) : undefined,
    pressureHpa: d.pressure ? Number(d.pressure) : undefined,
  }));

  let airQuality: AirQuality | undefined;
  if (airRes?.code === "200" && airRes.now?.aqi) {
    const pm25 = airRes.now.pm2p5 ? Number(airRes.now.pm2p5) : undefined;
    const pm10 = airRes.now.pm10 ? Number(airRes.now.pm10) : undefined;
    const o3 = airRes.now.o3 ? Number(airRes.now.o3) : undefined;
    const no2 = airRes.now.no2 ? Number(airRes.now.no2) : undefined;
    const so2 = airRes.now.so2 ? Number(airRes.now.so2) : undefined;
    const coMgM3 = airRes.now.co ? Number(airRes.now.co) : undefined;
    const cnAqi = Number(airRes.now.aqi);
    const usAqi =
      computeUsAqi({ pm25, pm10, o3, no2, so2, coMgM3 }) ?? cnAqi;
    airQuality = {
      aqi: cnAqi,
      standard: "cn",
      cnAqi,
      usAqi,
      pm25,
      pm10,
      o3,
      no2,
      so2,
      coMgM3,
    };
  }

  const minutely: MinutelyPrecipitationPoint[] =
    minutelyRes?.code === "200" && Array.isArray(minutelyRes.minutely)
      ? minutelyRes.minutely.map((m) => ({
          time: m.fxTime,
          precipitationMm: Number(m.precip) || 0,
          type: m.type === "snow" ? "snow" : "rain",
        }))
      : [];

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

  const todaySunrise = daily[0]?.sunrise;
  const todaySunset = daily[0]?.sunset;
  const isDay =
    todaySunrise && todaySunset
      ? isDaytimeHour(now.obsTime, todaySunrise, todaySunset)
      : !isQWeatherNightIcon(now.icon) && isDaytimeHour(now.obsTime);

  return {
    providerId: "qweather",
    location,
    fetchedAt: new Date().toISOString(),
    timeZoneId: location.timeZoneId,
    utcOffsetSeconds: parseIsoUtcOffsetSeconds(now.obsTime),
    current: {
      observedAt: now.obsTime,
      isDay,
      temperatureCelsius: Number(now.temp),
      feelsLikeCelsius: Number(now.feelsLike),
      humidityPercent: Number(now.humidity),
      condition: mapQWeatherIconCode(now.icon),
      description: now.text,
      windDirectionDegrees: now.wind360 ? Number(now.wind360) : undefined,
      windSpeedKmh: now.windSpeed ? Number(now.windSpeed) : undefined,
      precipitationMm: now.precip ? Number(now.precip) : undefined,
      precipitationProbability: hourly[0]?.precipitationProbability,
      pressureHpa: now.pressure ? Number(now.pressure) : undefined,
      cloudCoverPercent: now.cloud ? Number(now.cloud) : undefined,
      dewPointCelsius: now.dew ? Number(now.dew) : undefined,
      visibilityKm: now.vis ? Number(now.vis) : undefined,
      uvIndex: isDay ? daily[0]?.uvIndexMax : 0,
    },
    hourly,
    daily,
    minutely: minutely.length > 0 ? minutely : undefined,
    minutelyIntervalMinutes: minutely.length > 0 ? 5 : undefined,
    minutelySummary: minutelyRes?.summary || undefined,
    airQuality,
    alerts,
  };
}
