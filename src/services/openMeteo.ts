import type {
  AirQuality,
  DailyForecast,
  HourlyForecast,
  MinutelyPrecipitationPoint,
  WeatherCondition,
  WeatherLocation,
  WeatherSnapshot,
} from "../types/weather";
import { computeCnAqi } from "../utils/aqi";
import { t } from "../i18n/strings";

function mapWmoCode(
  code: number | undefined,
  isZh: boolean,
): { condition: WeatherCondition; description: string } {
  switch (code) {
    case 0:
      return { condition: "clear", description: t(isZh, "晴", "Clear") };
    case 1:
      return { condition: "clear", description: t(isZh, "晴朗", "Mainly clear") };
    case 2:
      return { condition: "partly-cloudy", description: t(isZh, "多云", "Partly cloudy") };
    case 3:
      return { condition: "overcast", description: t(isZh, "阴", "Overcast") };
    case 45:
    case 48:
      return { condition: "fog", description: t(isZh, "雾", "Fog") };
    case 51:
    case 53:
    case 55:
      return { condition: "rain", description: t(isZh, "毛毛雨", "Drizzle") };
    case 56:
    case 57:
    case 66:
    case 67:
      return { condition: "freezing-rain", description: t(isZh, "冻雨", "Freezing rain") };
    case 61:
    case 63:
    case 65:
    case 80:
    case 81:
    case 82:
      return { condition: "rain", description: t(isZh, "雨", "Rain") };
    case 71:
    case 73:
    case 75:
    case 77:
    case 85:
    case 86:
      return { condition: "snow", description: t(isZh, "雪", "Snow") };
    case 95:
      return { condition: "thunderstorm", description: t(isZh, "雷暴", "Thunderstorm") };
    case 96:
    case 99:
      return { condition: "hail", description: t(isZh, "雷暴伴冰雹", "Thunderstorm with hail") };
    default:
      return { condition: "cloudy", description: t(isZh, "多云", "Cloudy") };
  }
}

export async function searchLocations(
  keyword: string,
  isZh: boolean,
  signal?: AbortSignal,
): Promise<WeatherLocation[]> {
  const url = new URL("https://geocoding-api.open-meteo.com/v1/search");
  url.searchParams.set("name", keyword);
  url.searchParams.set("count", "8");
  url.searchParams.set("language", isZh ? "zh" : "en");
  url.searchParams.set("format", "json");

  const res = await fetch(url.toString(), { signal });
  if (!res.ok) throw new Error(`Geocoding failed (${res.status})`);
  const data = (await res.json()) as {
    results?: Array<{
      id: number;
      name: string;
      latitude: number;
      longitude: number;
      timezone?: string;
      admin1?: string;
      country?: string;
    }>;
  };

  return (data.results ?? []).map((item) => ({
    id: `${item.latitude.toFixed(4)},${item.longitude.toFixed(4)}`,
    displayName: item.name,
    latitude: item.latitude,
    longitude: item.longitude,
    timeZoneId: item.timezone ?? "auto",
    administrativeArea: item.admin1,
    country: item.country,
  }));
}

export async function fetchWeatherSnapshot(
  location: WeatherLocation,
  isZh: boolean,
  signal?: AbortSignal,
): Promise<WeatherSnapshot> {
  const weatherUrl = new URL("https://api.open-meteo.com/v1/forecast");
  weatherUrl.searchParams.set("latitude", String(location.latitude));
  weatherUrl.searchParams.set("longitude", String(location.longitude));
  weatherUrl.searchParams.set(
    "current",
    "temperature_2m,relative_humidity_2m,apparent_temperature,is_day,precipitation,weather_code,cloud_cover,pressure_msl,wind_speed_10m,wind_gusts_10m,wind_direction_10m,dew_point_2m",
  );
  weatherUrl.searchParams.set(
    "hourly",
    "temperature_2m,weather_code,precipitation_probability,uv_index,visibility",
  );
  weatherUrl.searchParams.set(
    "daily",
    "weather_code,temperature_2m_max,temperature_2m_min,sunrise,sunset,precipitation_probability_max,precipitation_sum,uv_index_max,wind_speed_10m_max,wind_direction_10m_dominant",
  );
  weatherUrl.searchParams.set("minutely_15", "precipitation");
  weatherUrl.searchParams.set("timezone", location.timeZoneId || "auto");
  weatherUrl.searchParams.set("forecast_days", "7");

  const aqiUrl = new URL("https://air-quality-api.open-meteo.com/v1/air-quality");
  aqiUrl.searchParams.set("latitude", String(location.latitude));
  aqiUrl.searchParams.set("longitude", String(location.longitude));
  aqiUrl.searchParams.set(
    "current",
    "us_aqi,pm10,pm2_5,carbon_monoxide,nitrogen_dioxide,sulphur_dioxide,ozone",
  );
  aqiUrl.searchParams.set("timezone", location.timeZoneId || "auto");

  const [weatherRes, aqiRes] = await Promise.all([
    fetch(weatherUrl.toString(), { signal }),
    fetch(aqiUrl.toString(), { signal }).catch(() => null),
  ]);

  if (!weatherRes.ok) {
    throw new Error(`Weather API failed (${weatherRes.status})`);
  }

  const w = (await weatherRes.json()) as {
    timezone?: string;
    utc_offset_seconds?: number;
    current: {
      time: string;
      temperature_2m: number;
      relative_humidity_2m: number;
      apparent_temperature: number;
      is_day: number;
      precipitation: number;
      weather_code: number;
      cloud_cover: number;
      pressure_msl: number;
      wind_speed_10m: number;
      wind_gusts_10m?: number;
      wind_direction_10m: number;
      dew_point_2m: number;
    };
    hourly: {
      time: string[];
      temperature_2m: number[];
      weather_code: number[];
      precipitation_probability?: Array<number | null>;
      uv_index?: Array<number | null>;
      visibility?: Array<number | null>;
    };
    daily: {
      time: string[];
      weather_code: number[];
      temperature_2m_max: number[];
      temperature_2m_min: number[];
      sunrise?: string[];
      sunset?: string[];
      precipitation_probability_max?: Array<number | null>;
      precipitation_sum?: Array<number | null>;
      uv_index_max?: Array<number | null>;
      wind_speed_10m_max?: Array<number | null>;
      wind_direction_10m_dominant?: Array<number | null>;
    };
    minutely_15?: {
      time: string[];
      precipitation: Array<number | null>;
    };
  };

  let airQuality: AirQuality | undefined;
  if (aqiRes && aqiRes.ok) {
    const a = (await aqiRes.json()) as {
      current?: {
        us_aqi?: number;
        pm2_5?: number;
        pm10?: number;
        carbon_monoxide?: number;
        nitrogen_dioxide?: number;
        sulphur_dioxide?: number;
        ozone?: number;
      };
    };
    if (a.current?.us_aqi !== undefined) {
      const coMgM3 =
        a.current.carbon_monoxide !== undefined
          ? Number((a.current.carbon_monoxide / 1000).toFixed(2))
          : undefined;
      const pollutants = {
        pm25: a.current.pm2_5,
        pm10: a.current.pm10,
        o3: a.current.ozone,
        no2: a.current.nitrogen_dioxide,
        so2: a.current.sulphur_dioxide,
        coMgM3,
      };
      const usAqi = Math.round(a.current.us_aqi);
      const cnAqi = computeCnAqi(pollutants) ?? usAqi;
      airQuality = {
        aqi: usAqi,
        standard: "us",
        usAqi,
        cnAqi,
        pm25: pollutants.pm25,
        pm10: pollutants.pm10,
        o3: pollutants.o3,
        no2: pollutants.no2,
        so2: pollutants.so2,
        coMgM3,
      };
    }
  }

  const currentMapped = mapWmoCode(w.current.weather_code, isZh);
  const currentTime = w.current.time;

  const hourly: HourlyForecast[] = [];
  const startIdx = Math.max(
    0,
    w.hourly.time.findIndex((time) => time >= currentTime.slice(0, 13)),
  );
  for (let i = startIdx; i < Math.min(startIdx + 24, w.hourly.time.length); i++) {
    const mapped = mapWmoCode(w.hourly.weather_code[i], isZh);
    const pop = w.hourly.precipitation_probability?.[i];
    hourly.push({
      time: w.hourly.time[i],
      temperatureCelsius: w.hourly.temperature_2m[i],
      condition: mapped.condition,
      description: mapped.description,
      precipitationProbability:
        typeof pop === "number" && Number.isFinite(pop) ? Math.round(pop) : undefined,
    });
  }

  const daily: DailyForecast[] = w.daily.time.map((date, idx) => {
    const mapped = mapWmoCode(w.daily.weather_code[idx], isZh);
    const popMax = w.daily.precipitation_probability_max?.[idx];
    const precipSum = w.daily.precipitation_sum?.[idx];
    const uvMax = w.daily.uv_index_max?.[idx];
    const windMax = w.daily.wind_speed_10m_max?.[idx];
    const windDir = w.daily.wind_direction_10m_dominant?.[idx];
    return {
      date,
      minTempCelsius: w.daily.temperature_2m_min[idx],
      maxTempCelsius: w.daily.temperature_2m_max[idx],
      condition: mapped.condition,
      description: mapped.description,
      sunrise: w.daily.sunrise?.[idx]?.slice(11, 16),
      sunset: w.daily.sunset?.[idx]?.slice(11, 16),
      precipitationProbabilityMax:
        typeof popMax === "number" && Number.isFinite(popMax)
          ? Math.round(popMax)
          : undefined,
      precipitationMmSum:
        typeof precipSum === "number" && Number.isFinite(precipSum)
          ? Number(precipSum.toFixed(1))
          : undefined,
      uvIndexMax:
        typeof uvMax === "number" && Number.isFinite(uvMax) ? uvMax : undefined,
      windSpeedMaxKmh:
        typeof windMax === "number" && Number.isFinite(windMax)
          ? windMax
          : undefined,
      windDirectionDegrees:
        typeof windDir === "number" && Number.isFinite(windDir)
          ? windDir
          : undefined,
    };
  });

  const minutely: MinutelyPrecipitationPoint[] = [];
  if (w.minutely_15?.time && w.minutely_15?.precipitation) {
    const mStart = Math.max(
      0,
      w.minutely_15.time.findIndex((tm) => tm >= currentTime.slice(0, 16)),
    );
    for (
      let i = mStart;
      i < Math.min(mStart + 8, w.minutely_15.time.length);
      i++
    ) {
      const p = w.minutely_15.precipitation[i];
      minutely.push({
        time: w.minutely_15.time[i],
        precipitationMm: typeof p === "number" && Number.isFinite(p) ? p : 0,
      });
    }
  }

  const currentPop = w.hourly.precipitation_probability?.[startIdx];
  const currentUv = w.hourly.uv_index?.[startIdx];
  const currentVisM = w.hourly.visibility?.[startIdx];

  return {
    providerId: "open-meteo",
    location,
    fetchedAt: new Date().toISOString(),
    timeZoneId: w.timezone || location.timeZoneId,
    utcOffsetSeconds: w.utc_offset_seconds,
    current: {
      observedAt: w.current.time,
      isDay: w.current.is_day === 1,
      temperatureCelsius: w.current.temperature_2m,
      feelsLikeCelsius: w.current.apparent_temperature,
      humidityPercent: Math.round(w.current.relative_humidity_2m),
      condition: currentMapped.condition,
      description: currentMapped.description,
      windDirectionDegrees: w.current.wind_direction_10m,
      windSpeedKmh: w.current.wind_speed_10m,
      windGustKmh: w.current.wind_gusts_10m,
      precipitationMm: w.current.precipitation,
      precipitationProbability:
        typeof currentPop === "number" && Number.isFinite(currentPop)
          ? Math.round(currentPop)
          : undefined,
      pressureHpa: w.current.pressure_msl,
      cloudCoverPercent: Math.round(w.current.cloud_cover),
      dewPointCelsius: w.current.dew_point_2m,
      visibilityKm:
        typeof currentVisM === "number" && Number.isFinite(currentVisM)
          ? Number((currentVisM / 1000).toFixed(1))
          : undefined,
      uvIndex:
        typeof currentUv === "number" && Number.isFinite(currentUv)
          ? Number(currentUv.toFixed(1))
          : undefined,
    },
    hourly,
    daily,
    minutely: minutely.length > 0 ? minutely : undefined,
    minutelyIntervalMinutes: minutely.length > 0 ? 15 : undefined,
    airQuality,
  };
}
