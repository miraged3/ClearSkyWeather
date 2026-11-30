import type {
  PressureUnit,
  TemperatureUnit,
  WeatherCondition,
} from "../types/weather";

const HPA_PER_INHG = 33.863886666667;

export function convertTemperature(
  celsius: number,
  unit: TemperatureUnit,
): number {
  return unit === "fahrenheit" ? (celsius * 9) / 5 + 32 : celsius;
}

export function formatTemperature(
  celsius: number,
  unit: TemperatureUnit,
): string {
  return `${Math.round(convertTemperature(celsius, unit))}°`;
}

export function formatTemperatureRange(
  minCelsius: number,
  maxCelsius: number,
  unit: TemperatureUnit,
): string {
  return `${formatTemperature(minCelsius, unit)} / ${formatTemperature(maxCelsius, unit)}`;
}

export function toInchesOfMercury(hpa: number): number {
  return hpa / HPA_PER_INHG;
}

export function formatPressure(hpa: number, unit: PressureUnit): string {
  const hpaText = `${Number(hpa.toFixed(1))} hPa`;
  const inhgText = `${toInchesOfMercury(hpa).toFixed(2)} inHg`;

  if (unit === "inhg") return inhgText;
  if (unit === "both") return `${hpaText} · ${inhgText}`;
  return hpaText;
}

export function parseTimeMinutes(timeStr?: string): number | null {
  if (!timeStr) return null;
  const isoMatch = timeStr.match(/T(\d{2}):(\d{2})/);
  if (isoMatch) {
    return Number(isoMatch[1]) * 60 + Number(isoMatch[2]);
  }
  const hmMatch = timeStr.trim().match(/^(\d{1,2}):(\d{2})/);
  if (hmMatch) {
    return Number(hmMatch[1]) * 60 + Number(hmMatch[2]);
  }
  return null;
}

export interface SolarState {
  progress: number;
  isDaytime: boolean;
  daylightMinutes: number;
}

export function computeSolarState(
  observedAt: string,
  sunrise?: string,
  sunset?: string,
): SolarState | null {
  const obsMin = parseTimeMinutes(observedAt);
  const riseMin = parseTimeMinutes(sunrise);
  const setMin = parseTimeMinutes(sunset);
  if (obsMin === null || riseMin === null || setMin === null) return null;

  const daylightMinutes = setMin >= riseMin ? setMin - riseMin : 24 * 60 - riseMin + setMin;
  if (daylightMinutes <= 0) return null;

  const isDaytime =
    setMin >= riseMin
      ? obsMin >= riseMin && obsMin <= setMin
      : obsMin >= riseMin || obsMin <= setMin;

  const rawProgress =
    setMin >= riseMin
      ? (obsMin - riseMin) / daylightMinutes
      : ((obsMin >= riseMin ? obsMin - riseMin : obsMin + 24 * 60 - riseMin) / daylightMinutes);

  return {
    progress: Math.max(0, Math.min(1, rawProgress)),
    isDaytime,
    daylightMinutes,
  };
}

export function formatDaylightDuration(minutes: number, isZh: boolean): string {
  const hrs = Math.floor(minutes / 60);
  const mins = minutes % 60;
  return isZh ? `${hrs} 小时 ${mins} 分钟` : `${hrs}h ${mins}m`;
}

export function isDaytimeHour(
  isoTime: string,
  sunrise?: string,
  sunset?: string,
): boolean {
  const timeMin = parseTimeMinutes(isoTime);
  if (timeMin === null) return true;

  const riseMin = parseTimeMinutes(sunrise);
  const setMin = parseTimeMinutes(sunset);
  if (riseMin !== null && setMin !== null && riseMin < setMin) {
    return timeMin >= riseMin && timeMin < setMin;
  }

  const hour = Math.floor(timeMin / 60);
  return hour >= 6 && hour < 18;
}

function getMeteoconBaseName(
  condition: WeatherCondition,
  isDay: boolean,
): string {
  switch (condition) {
    case "clear":
      return isDay ? "clear-day" : "clear-night";
    case "partly-cloudy":
      return isDay ? "partly-cloudy-day" : "partly-cloudy-night";
    case "cloudy":
      return "cloudy";
    case "overcast":
      return "overcast";
    case "rain":
    case "freezing-rain":
      return "rain";
    case "thunderstorm":
    case "hail":
      return "thunderstorms";
    case "snow":
    case "sleet":
    case "cold":
      return "snow";
    case "fog":
      return "fog";
    case "haze":
    case "sand-dust":
      return "haze";
    case "hot":
      return "clear-day";
    default:
      return "not-available";
  }
}

export function getWeatherIconPath(
  condition: WeatherCondition,
  isDay: boolean,
): string {
  return `/assets/meteocons/${getMeteoconBaseName(condition, isDay)}.svg`;
}

export function getWeatherLottiePath(
  condition: WeatherCondition,
  isDay: boolean,
): string {
  return `/assets/meteocons/Lottie/${getMeteoconBaseName(condition, isDay)}.json`;
}

export function getWeatherBackgroundPath(
  condition: WeatherCondition,
  isDay: boolean,
  animationsEnabled = false,
): string {
  switch (condition) {
    case "clear":
      return isDay
        ? "/assets/backgrounds/clear.jpg"
        : "/assets/backgrounds/clear-night.jpg";
    case "partly-cloudy":
      return isDay
        ? "/assets/backgrounds/partly-cloudy.jpg"
        : "/assets/backgrounds/partly-cloudy-night.jpg";
    case "cloudy":
      return "/assets/backgrounds/cloudy.jpg";
    case "overcast":
      return "/assets/backgrounds/overcast.jpg";
    case "rain":
      return "/assets/backgrounds/rain.jpg";
    case "thunderstorm":
      return animationsEnabled
        ? "/assets/backgrounds/overcast.jpg"
        : "/assets/backgrounds/thunderstorm.jpg";
    case "snow":
      return "/assets/backgrounds/snow.jpg";
    case "fog":
      return "/assets/backgrounds/fog.jpg";
    case "haze":
      return "/assets/backgrounds/haze.jpg";
    case "hail":
      return "/assets/backgrounds/hail.jpg";
    case "freezing-rain":
      return "/assets/backgrounds/freezing-rain.jpg";
    case "sleet":
      return "/assets/backgrounds/sleet.jpg";
    case "sand-dust":
      return "/assets/backgrounds/sand-dust.jpg";
    case "hot":
      return "/assets/backgrounds/hot.jpg";
    case "cold":
      return "/assets/backgrounds/cold.jpg";
    default:
      return "/assets/sky-background.jpg";
  }
}

const TEMP_STOPS: Array<{ temp: number; rgb: [number, number, number] }> = [
  { temp: -20, rgb: [97, 87, 217] },
  { temp: 0, rgb: [74, 131, 227] },
  { temp: 10, rgb: [67, 183, 212] },
  { temp: 20, rgb: [107, 197, 139] },
  { temp: 25, rgb: [232, 196, 79] },
  { temp: 30, rgb: [244, 154, 62] },
  { temp: 40, rgb: [235, 85, 78] },
];

export function getTemperatureColor(celsius: number): string {
  if (celsius <= TEMP_STOPS[0].temp) {
    const [r, g, b] = TEMP_STOPS[0].rgb;
    return `rgb(${r}, ${g}, ${b})`;
  }
  for (let i = 1; i < TEMP_STOPS.length; i++) {
    const upper = TEMP_STOPS[i];
    if (celsius <= upper.temp) {
      const lower = TEMP_STOPS[i - 1];
      const t = (celsius - lower.temp) / (upper.temp - lower.temp);
      const r = Math.round(lower.rgb[0] + (upper.rgb[0] - lower.rgb[0]) * t);
      const g = Math.round(lower.rgb[1] + (upper.rgb[1] - lower.rgb[1]) * t);
      const b = Math.round(lower.rgb[2] + (upper.rgb[2] - lower.rgb[2]) * t);
      return `rgb(${r}, ${g}, ${b})`;
    }
  }
  const [r, g, b] = TEMP_STOPS[TEMP_STOPS.length - 1].rgb;
  return `rgb(${r}, ${g}, ${b})`;
}

export function formatWindDirection(degrees: number | undefined, isZh: boolean): string | undefined {
  if (degrees === undefined || Number.isNaN(degrees)) return undefined;
  const zhDirs = ["北风", "东北风", "东风", "东南风", "南风", "西南风", "西风", "西北风"];
  const enDirs = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
  const idx = Math.round((((degrees % 360) + 360) % 360) / 45) % 8;
  return isZh ? zhDirs[idx] : enDirs[idx];
}
