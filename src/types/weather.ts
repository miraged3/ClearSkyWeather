export type WeatherCondition =
  | "clear"
  | "partly-cloudy"
  | "cloudy"
  | "overcast"
  | "rain"
  | "thunderstorm"
  | "snow"
  | "fog"
  | "haze"
  | "hail"
  | "freezing-rain"
  | "sleet"
  | "sand-dust"
  | "hot"
  | "cold"
  | "unknown";

export type WeatherProviderId = "open-meteo" | "qweather";
export type WeatherAlertSeverity =
  | "minor"
  | "moderate"
  | "severe"
  | "extreme"
  | "unknown";

export type TemperatureUnit = "celsius" | "fahrenheit";
export type PressureUnit = "hpa" | "inhg" | "both";
export type WindSpeedUnit = "kmh" | "ms" | "mph" | "bft";
export type PrecipitationUnit = "mm" | "in";
export type AqiStandardPreference = "auto" | "us" | "cn";
export type DailyViewMode = "list" | "chart";
export type AppLanguage = "system" | "zh-CN" | "en-US";
export type AppTheme = "system" | "light" | "dark";

export interface WeatherLocation {
  id: string;
  displayName: string;
  latitude: number;
  longitude: number;
  timeZoneId: string;
  administrativeArea?: string;
  country?: string;
  isDeviceLocation?: boolean;
  providerLocationId?: string;
  pwsStationId?: string;
  pwsStationName?: string;
}

export interface PwsStationInfo {
  stationId: string;
  neighborhood?: string;
}

export interface WeatherAlert {
  id: string;
  headline: string;
  eventName: string;
  senderName?: string;
  issuedAt: string;
  expiresAt?: string;
  severity: WeatherAlertSeverity;
  description: string;
  instruction?: string;
}

export interface CurrentWeather {
  observedAt: string;
  isDay: boolean;
  temperatureCelsius: number;
  feelsLikeCelsius: number;
  humidityPercent: number;
  condition: WeatherCondition;
  description: string;
  windDirectionDegrees?: number;
  windSpeedKmh?: number;
  windGustKmh?: number;
  precipitationMm?: number;
  precipitationProbability?: number;
  pressureHpa?: number;
  cloudCoverPercent?: number;
  dewPointCelsius?: number;
  visibilityKm?: number;
  uvIndex?: number;
}

export interface HourlyForecast {
  time: string;
  temperatureCelsius: number;
  condition: WeatherCondition;
  description: string;
  precipitationProbability?: number;
}

export interface MinutelyPrecipitationPoint {
  time: string;
  precipitationMm: number;
  type?: "rain" | "snow";
}

export interface DailyForecast {
  date: string;
  minTempCelsius: number;
  maxTempCelsius: number;
  condition: WeatherCondition;
  description: string;
  sunrise?: string;
  sunset?: string;
  precipitationProbabilityMax?: number;
  precipitationMmSum?: number;
  uvIndexMax?: number;
  windSpeedMaxKmh?: number;
  windDirectionDegrees?: number;
  humidityPercent?: number;
  pressureHpa?: number;
}

export interface AirQuality {
  aqi: number;
  standard?: "us" | "cn";
  usAqi?: number;
  cnAqi?: number;
  pm25?: number;
  pm10?: number;
  o3?: number;
  no2?: number;
  so2?: number;
  coMgM3?: number;
}

export interface WeatherSnapshot {
  providerId: WeatherProviderId;
  location: WeatherLocation;
  fetchedAt: string;
  timeZoneId?: string;
  utcOffsetSeconds?: number;
  current: CurrentWeather;
  hourly: HourlyForecast[];
  daily: DailyForecast[];
  minutely?: MinutelyPrecipitationPoint[];
  minutelyIntervalMinutes?: 5 | 15;
  minutelySummary?: string;
  airQuality?: AirQuality;
  alerts?: WeatherAlert[];
  pwsStation?: PwsStationInfo;
}

export interface AppPreferences {
  temperatureUnit: TemperatureUnit;
  pressureUnit: PressureUnit;
  windSpeedUnit: WindSpeedUnit;
  precipitationUnit: PrecipitationUnit;
  aqiStandard: AqiStandardPreference;
  dailyView: DailyViewMode;
  language: AppLanguage;
  theme: AppTheme;
  refreshOnStartup: boolean;
  minimizeToTray: boolean;
  alertNotificationsEnabled: boolean;
  weatherAnimationsEnabled: boolean;
  customBackgroundDataUrl?: string;
  providerId: WeatherProviderId;
  qweatherHost: string;
  qweatherApiKey: string;
  wuPwsApiKey: string;
}
