import type {
  PrecipitationUnit,
  PressureUnit,
  TemperatureUnit,
  WeatherAlert,
  WeatherCondition,
  WindSpeedUnit,
} from "../types/weather";

const HPA_PER_INHG = 33.863886666667;
const MM_PER_INCH = 25.4;
const KMH_PER_MPH = 1.609344;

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

export function getBeaufortScale(kmh: number): number {
  const thresholds = [1, 5, 11, 19, 28, 38, 49, 61, 74, 88, 102, 117];
  for (let i = 0; i < thresholds.length; i++) {
    if (kmh <= thresholds[i]) return i;
  }
  return 12;
}

export function formatWindSpeed(
  kmh: number,
  unit: WindSpeedUnit,
  isZh: boolean,
): string {
  switch (unit) {
    case "ms":
      return `${(kmh / 3.6).toFixed(1)} m/s`;
    case "mph":
      return `${Math.round(kmh / KMH_PER_MPH)} mph`;
    case "bft": {
      const scale = getBeaufortScale(kmh);
      return isZh ? `${scale} 级` : `Bft ${scale}`;
    }
    default:
      return `${Math.round(kmh)} km/h`;
  }
}

export function formatPrecipitation(
  mm: number,
  unit: PrecipitationUnit,
): string {
  if (unit === "in") {
    return `${(mm / MM_PER_INCH).toFixed(2)} in`;
  }
  return `${Number(mm.toFixed(1))} mm`;
}

export function formatVisibility(
  km: number,
  windUnit: WindSpeedUnit,
): string {
  if (windUnit === "mph") {
    return `${Number((km / KMH_PER_MPH).toFixed(1))} mi`;
  }
  return `${Number(km.toFixed(1))} km`;
}

export function formatUvIndex(uv: number, isZh: boolean): string {
  const rounded = Math.round(uv);
  let level: string;
  if (uv < 3) level = isZh ? "弱" : "Low";
  else if (uv < 6) level = isZh ? "中等" : "Moderate";
  else if (uv < 8) level = isZh ? "强" : "High";
  else if (uv < 11) level = isZh ? "很强" : "Very high";
  else level = isZh ? "极强" : "Extreme";
  return `${rounded} · ${level}`;
}

export function getAlertIconPath(alert: WeatherAlert): string {
  const text = `${alert.eventName} ${alert.headline}`.toLowerCase();
  if (/台风|飓风|旋风|typhoon|hurricane|cyclone/.test(text)) {
    return "/assets/meteocons/Alerts/hurricane-alert.svg";
  }
  if (/雷电|雷暴|雷雨|thunder|lightning/.test(text)) {
    return "/assets/meteocons/Alerts/extreme-thunderstorms.svg";
  }
  if (/冰雹|hail/.test(text)) {
    return "/assets/meteocons/Alerts/extreme-hail.svg";
  }
  if (/内涝|山洪|洪水|渍涝|flood|waterlog/.test(text)) {
    return "/assets/meteocons/Alerts/water-alert.svg";
  }
  if (/暴雨|强降雨|大雨|rain|downpour|torrential/.test(text)) {
    return "/assets/meteocons/Alerts/extreme-rain.svg";
  }
  if (/暴雪|大雪|雪灾|blizzard|snow/.test(text)) {
    return "/assets/meteocons/Alerts/extreme-snow.svg";
  }
  if (/大雾|浓雾|雾|fog/.test(text)) {
    return "/assets/meteocons/Alerts/extreme-fog.svg";
  }
  if (/霾|沙尘|扬沙|浮尘|haze|smog|dust|sand/.test(text)) {
    return "/assets/meteocons/Alerts/haze.svg";
  }
  if (/大风|狂风|烈风|gale|wind/.test(text)) {
    return "/assets/meteocons/Alerts/wind-alert.svg";
  }
  if (/高温|酷暑|heat/.test(text)) {
    return "/assets/meteocons/Alerts/thermometer-alert.svg";
  }
  if (/寒潮|霜冻|低温|结冰|冰冻|cold|frost|freeze|ice/.test(text)) {
    return "/assets/meteocons/Alerts/thermometer-colder.svg";
  }
  if (/火险|火灾|山火|fire/.test(text)) {
    return "/assets/meteocons/Alerts/fire-alert.svg";
  }
  return "/assets/meteocons/Alerts/weather-alert.svg";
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

export function getCityCurrentMinutes(options: {
  timeZoneId?: string;
  utcOffsetSeconds?: number;
  fallbackTime?: string;
  now?: Date;
}): number | null {
  const now = options.now ?? new Date();
  const tz = options.timeZoneId?.trim();
  if (tz && tz !== "auto") {
    try {
      const parts = new Intl.DateTimeFormat("en-US", {
        timeZone: tz,
        hour12: false,
        hour: "2-digit",
        minute: "2-digit",
      }).formatToParts(now);
      const hourStr = parts.find((p) => p.type === "hour")?.value;
      const minStr = parts.find((p) => p.type === "minute")?.value;
      if (hourStr !== undefined && minStr !== undefined) {
        const hour = Number(hourStr) % 24;
        const minute = Number(minStr);
        if (Number.isFinite(hour) && Number.isFinite(minute)) {
          return hour * 60 + minute;
        }
      }
    } catch {
      // Fall back to UTC offset or observedAt
    }
  }

  if (
    options.utcOffsetSeconds !== undefined &&
    Number.isFinite(options.utcOffsetSeconds)
  ) {
    const shifted = new Date(now.getTime() + options.utcOffsetSeconds * 1000);
    return shifted.getUTCHours() * 60 + shifted.getUTCMinutes();
  }

  if (options.fallbackTime) {
    const match = options.fallbackTime.match(/([+-])(\d{2}):(\d{2})$/);
    if (match) {
      const sign = match[1] === "-" ? -1 : 1;
      const offsetSec =
        sign * (Number(match[2]) * 3600 + Number(match[3]) * 60);
      const shifted = new Date(now.getTime() + offsetSec * 1000);
      return shifted.getUTCHours() * 60 + shifted.getUTCMinutes();
    }
    return parseTimeMinutes(options.fallbackTime);
  }

  return null;
}

export function minutesToHm(minutes: number): string {
  const normalized = ((Math.round(minutes) % 1440) + 1440) % 1440;
  const h = Math.floor(normalized / 60);
  const m = normalized % 60;
  return `${String(h).padStart(2, "0")}:${String(m).padStart(2, "0")}`;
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
  if (riseMin !== null && setMin !== null && riseMin !== setMin) {
    if (riseMin < setMin) {
      return timeMin >= riseMin && timeMin < setMin;
    }
    return timeMin >= riseMin || timeMin < setMin;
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
