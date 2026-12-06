import {
  AlertTriangle,
  Calendar,
  Clock,
  Cloud,
  Droplets,
  Gauge,
  Navigation,
  Radio,
  RefreshCw,
  Sunrise,
  Sunset,
  Thermometer,
  Wind,
  Leaf,
} from "lucide-react";
import type {
  AppPreferences,
  WeatherAlert,
  WeatherLocation,
  WeatherSnapshot,
} from "../types/weather";
import {
  computeSolarState,
  formatDaylightDuration,
  formatPressure,
  formatTemperature,
  formatTemperatureRange,
  formatWindDirection,
  getTemperatureColor,
  getWeatherIconPath,
  isDaytimeHour,
  parseTimeMinutes,
} from "../utils/formatters";
import { getAqiMeta, t } from "../i18n/strings";
import { isPlaceholderLocationName } from "../services/geolocation";
import { WeatherLottieIcon } from "./WeatherLottieIcon";

interface HomePageProps {
  location: WeatherLocation;
  snapshot: WeatherSnapshot | null;
  preferences: AppPreferences;
  isLoading: boolean;
  isStale: boolean;
  error: string | null;
  isZh: boolean;
  refreshKey?: number;
  onRefresh: () => void;
  onToggleDailyView: (mode: "list" | "chart") => void;
  onSelectAlert: (alert: WeatherAlert) => void;
}

export function HomePage({
  location,
  snapshot,
  preferences,
  isLoading,
  isStale,
  error,
  isZh,
  refreshKey = 0,
  onRefresh,
  onToggleDailyView,
  onSelectAlert,
}: HomePageProps) {
  const tempUnit = preferences.temperatureUnit;
  const pressureUnit = preferences.pressureUnit;

  const current = snapshot?.current;
  const hourly = snapshot?.hourly ?? [];
  const daily = snapshot?.daily ?? [];
  const aqi = snapshot?.airQuality;

  const updatedTime = current
    ? current.observedAt.slice(11, 16)
    : "--:--";

  const windDir = formatWindDirection(current?.windDirectionDegrees, isZh);
  const windParts = [
    windDir,
    current?.windSpeedKmh !== undefined
      ? `${Math.round(current.windSpeedKmh)} km/h`
      : undefined,
  ].filter(Boolean);

  const metrics: Array<{ label: string; value: string; icon: React.ReactNode }> = current
    ? [
        {
          label: t(isZh, "体感", "Feels like"),
          value: formatTemperature(current.feelsLikeCelsius, tempUnit),
          icon: <Thermometer className="h-3.5 w-3.5 opacity-70" />,
        },
        {
          label: t(isZh, "湿度", "Humidity"),
          value: `${current.humidityPercent}%`,
          icon: <Droplets className="h-3.5 w-3.5 opacity-70" />,
        },
        ...(windParts.length > 0
          ? [
              {
                label: t(isZh, "风", "Wind"),
                value: windParts.join(" · "),
                icon: <Wind className="h-3.5 w-3.5 opacity-70" />,
              },
            ]
          : []),
        ...(current.precipitationMm !== undefined
          ? [
              {
                label: t(isZh, "降水量", "Precipitation"),
                value: `${Number(current.precipitationMm.toFixed(1))} mm`,
                icon: <Droplets className="h-3.5 w-3.5 opacity-70" />,
              },
            ]
          : []),
        ...(current.pressureHpa !== undefined
          ? [
              {
                label: t(isZh, "气压", "Pressure"),
                value: formatPressure(current.pressureHpa, pressureUnit),
                icon: <Gauge className="h-3.5 w-3.5 opacity-70" />,
              },
            ]
          : []),
        ...(current.cloudCoverPercent !== undefined
          ? [
              {
                label: t(isZh, "云量", "Cloud cover"),
                value: `${current.cloudCoverPercent}%`,
                icon: <Cloud className="h-3.5 w-3.5 opacity-70" />,
              },
            ]
          : []),
      ]
    : [];

  // Hourly chart geometry
  const hourlyItemW = 60;
  const hourlyTemps = hourly.map((h) => h.temperatureCelsius);
  const hourlyMin = hourlyTemps.length ? Math.min(...hourlyTemps) : 0;
  const hourlyMax = hourlyTemps.length ? Math.max(...hourlyTemps) : 1;
  const hourlyRange = hourlyMax - hourlyMin;
  const hourlyPoints = hourly
    .map((h, i) => {
      const x = (i + 0.5) * hourlyItemW;
      const y =
        hourlyRange < 0.1
          ? 37
          : 46 - ((h.temperatureCelsius - hourlyMin) / hourlyRange) * 18;
      return `${x},${y}`;
    })
    .join(" ");

  // Daily range geometry
  const dailyMins = daily.map((d) => d.minTempCelsius);
  const dailyMaxs = daily.map((d) => d.maxTempCelsius);
  const weekMin = dailyMins.length ? Math.min(...dailyMins) : 0;
  const weekMax = dailyMaxs.length ? Math.max(...dailyMaxs) : 1;
  const weekRange = weekMax - weekMin;

  const getDayLabel = (dateStr: string, index: number) => {
    if (index === 0) return t(isZh, "今天", "Today");
    if (index === 1) return t(isZh, "明天", "Tomorrow");
    if (index === 2) return t(isZh, "后天", "Day+2");
    const dt = new Date(`${dateStr}T00:00:00`);
    const zhDays = ["周日", "周一", "周二", "周三", "周四", "周五", "周六"];
    const enDays = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
    return (isZh ? zhDays : enDays)[dt.getDay()];
  };

  // Daily chart geometry
  const chartW = 700;
  const chartColW = daily.length > 0 ? chartW / daily.length : 100;
  const getDailyY = (temp: number) =>
    weekRange < 0.1 ? 46 : 66 - ((temp - weekMin) / weekRange) * 40;
  const dailyMaxPoints = daily
    .map((d, i) => `${(i + 0.5) * chartColW},${getDailyY(d.maxTempCelsius)}`)
    .join(" ");
  const dailyMinPoints = daily
    .map((d, i) => `${(i + 0.5) * chartColW},${getDailyY(d.minTempCelsius)}`)
    .join(" ");

  const aqiMeta = aqi ? getAqiMeta(aqi.aqi, isZh) : null;

  return (
    <div
      key={`${location.id}:${refreshKey}`}
      className="animate-page-enter flex flex-col"
    >
      {/* Header */}
      <div className="flex items-start justify-between gap-4">
        <div>
          <h1 className="text-3xl font-semibold tracking-tight">
            {location.displayName}
          </h1>
          <div className="mt-1 flex items-center gap-2 text-xs opacity-75">
            {location.isDeviceLocation &&
              !isPlaceholderLocationName(location.displayName) && (
              <>
                <Navigation className="h-3 w-3" />
                <span>{t(isZh, "当前位置", "Current location")}</span>
                <span>·</span>
              </>
            )}
            <Clock className="h-3.5 w-3.5" />
            <span>
              {t(isZh, `更新于 ${updatedTime}`, `Updated at ${updatedTime}`)}
            </span>
            {snapshot?.pwsStation && (
              <>
                <span>·</span>
                <span
                  className="inline-flex items-center gap-1"
                  title={snapshot.pwsStation.neighborhood ?? snapshot.pwsStation.stationId}
                >
                  <Radio className="h-3 w-3" />
                  <span>PWS {snapshot.pwsStation.stationId}</span>
                </span>
              </>
            )}
          </div>
        </div>

        <button
          type="button"
          onClick={onRefresh}
          disabled={isLoading}
          className="flex h-9 w-9 items-center justify-center rounded-md opacity-75 transition-all hover:bg-white/10 hover:opacity-100 active:scale-95 disabled:opacity-40"
          aria-label={t(isZh, "刷新天气", "Refresh weather")}
          title={t(isZh, "刷新天气", "Refresh weather")}
        >
          <RefreshCw className={`h-4 w-4 ${isLoading ? "animate-spin" : ""}`} />
        </button>
      </div>

      {/* Hero Weather */}
      <div className="flex items-center justify-between gap-4 py-6 md:px-2 md:py-8">
        <div className="flex flex-col">
          <div className="text-[68px] leading-none font-semibold tracking-tight md:text-[92px] text-shadow-hero">
            {current
              ? formatTemperature(current.temperatureCelsius, tempUnit)
              : "--°"}
          </div>
          <div className="mt-2 text-xl font-semibold md:text-2xl">
            {current?.description ?? t(isZh, "正在加载…", "Loading…")}
          </div>
        </div>

        {current && (
          <WeatherLottieIcon
            condition={current.condition}
            isDay={current.isDay}
            label={current.description}
            playTrigger={
              snapshot ? `${snapshot.location.id}:${snapshot.fetchedAt}` : undefined
            }
          />
        )}
      </div>

      {snapshot?.alerts && snapshot.alerts.length > 0 && (
        <div className="mb-5 flex flex-wrap gap-2">
          {snapshot.alerts.map((alert) => (
            <button
              key={alert.id}
              type="button"
              onClick={() => onSelectAlert(alert)}
              className="animate-fade-up inline-flex items-center gap-2 rounded-lg border border-amber-300/35 bg-amber-500/20 px-3 py-1.5 text-xs font-semibold transition-all hover:-translate-y-0.5 hover:bg-amber-500/30 active:scale-95"
            >
              <AlertTriangle className="h-3.5 w-3.5 text-amber-200" />
              <span>{alert.eventName}</span>
            </button>
          ))}
        </div>
      )}

      {(error || isStale) && (
        <div className="mb-5 rounded-lg border border-amber-300/30 bg-amber-500/20 px-4 py-2.5 text-sm">
          {error ??
            t(
              isZh,
              "天气暂时无法更新，当前显示上次保存的离线数据。",
              "Weather could not be updated. Showing the last cached data.",
            )}
        </div>
      )}

      <hr className="border-current/20" />

      {/* Current Weather Details */}
      {metrics.length > 0 && (
        <div className="my-5 grid grid-cols-2 gap-x-4 gap-y-4 sm:grid-cols-3">
          {metrics.map((m, idx) => (
            <div
              key={m.label}
              style={{ animationDelay: `${idx * 45}ms` }}
              className="animate-fade-up flex min-h-[52px] items-center gap-3"
            >
              <div className="w-[2px] self-stretch bg-current opacity-35" />
              <div className="min-w-0 flex-1">
                <div className="flex items-center gap-1.5 text-[11px] tracking-wider uppercase opacity-70">
                  {m.icon}
                  <span>{m.label}</span>
                </div>
                <div
                  className="mt-0.5 truncate text-base font-semibold"
                  title={m.value}
                >
                  {m.value}
                </div>
              </div>
            </div>
          ))}
        </div>
      )}

      <hr className="border-current/20" />

      {/* Hourly Forecast */}
      <section className="mt-6">
        <div className="mb-3 flex items-center gap-2 text-lg font-semibold">
          <Clock className="h-4 w-4 opacity-75" />
          <h2>{t(isZh, "逐小时预报", "Hourly forecast")}</h2>
        </div>

        <div className="overflow-x-auto pb-2">
          <div
            className="relative"
            style={{ width: `${Math.max(hourly.length * hourlyItemW, 300)}px` }}
          >
            {hourly.length > 1 && (
              <svg
                className="pointer-events-none absolute top-[52px] left-0 h-[56px] w-full"
                viewBox={`0 0 ${hourly.length * hourlyItemW} 56`}
                preserveAspectRatio="none"
              >
                <polyline
                  pathLength={1}
                  fill="none"
                  stroke="currentColor"
                  strokeOpacity="0.65"
                  strokeWidth="1.5"
                  strokeLinejoin="round"
                  points={hourlyPoints}
                  className="animate-line-draw"
                />
              </svg>
            )}

            <div className="flex">
              {hourly.map((h) => {
                const y =
                  hourlyRange < 0.1
                    ? 37
                    : 46 - ((h.temperatureCelsius - hourlyMin) / hourlyRange) * 18;
                return (
                  <div
                    key={h.time}
                    className="flex w-[60px] shrink-0 flex-col items-center"
                  >
                    <span className="h-4 text-[11px] leading-4 font-semibold opacity-85">
                      {h.time.slice(11, 16)}
                    </span>
                    <img
                      src={getWeatherIconPath(
                        h.condition,
                        isDaytimeHour(
                          h.time,
                          daily[0]?.sunrise,
                          daily[0]?.sunset,
                        ),
                      )}
                      alt={h.description}
                      className="my-1 h-7 w-7"
                    />
                    <div className="relative h-[56px] w-full">
                      <span
                        className="absolute left-1/2 -translate-x-1/2 text-sm leading-none font-semibold"
                        style={{ top: `${y - 20}px` }}
                      >
                        {formatTemperature(h.temperatureCelsius, tempUnit)}
                      </span>
                      <span
                        className="absolute left-1/2 h-1.5 w-1.5 -translate-x-1/2 -translate-y-1/2 rounded-full bg-current"
                        style={{ top: `${y}px` }}
                      />
                    </div>
                    <span className="w-full truncate text-center text-[10px] opacity-65">
                      {h.description}
                    </span>
                  </div>
                );
              })}
            </div>
          </div>
        </div>
      </section>

      <hr className="mt-5 border-current/20" />

      {/* 7-Day Forecast */}
      <section className="mt-7">
        <div className="mb-3 flex items-center justify-between">
          <div className="flex items-center gap-2 text-lg font-semibold">
            <Calendar className="h-4 w-4 opacity-75" />
            <h2>{t(isZh, "七日预报", "7-day forecast")}</h2>
          </div>

          <div className="flex items-center gap-4 text-xs">
            <button
              type="button"
              onClick={() => onToggleDailyView("list")}
              className={`border-b-2 pb-1 font-semibold transition-opacity ${
                preferences.dailyView === "list"
                  ? "border-current opacity-100"
                  : "border-transparent opacity-55 hover:opacity-85"
              }`}
            >
              {t(isZh, "列表", "List")}
            </button>
            <button
              type="button"
              onClick={() => onToggleDailyView("chart")}
              className={`border-b-2 pb-1 font-semibold transition-opacity ${
                preferences.dailyView === "chart"
                  ? "border-current opacity-100"
                  : "border-transparent opacity-55 hover:opacity-85"
              }`}
            >
              {t(isZh, "折线", "Chart")}
            </button>
          </div>
        </div>

        {preferences.dailyView === "list" ? (
          <div className="divide-y divide-current/15">
            {daily.map((d, idx) => {
              const startPct =
                weekRange < 0.1
                  ? 25
                  : ((d.minTempCelsius - weekMin) / weekRange) * 100;
              const spanPct =
                weekRange < 0.1
                  ? 50
                  : Math.max(6, ((d.maxTempCelsius - d.minTempCelsius) / weekRange) * 100);
              const currentDotPct =
                current && weekRange >= 0.1
                  ? Math.min(
                      100,
                      Math.max(
                        0,
                        ((current.temperatureCelsius - weekMin) / weekRange) * 100,
                      ),
                    )
                  : 50;

              return (
                <div
                  key={d.date}
                  className="grid h-16 grid-cols-[56px_40px_76px_1fr] items-center gap-2.5"
                >
                  <span className="text-sm font-semibold" title={d.date}>
                    {getDayLabel(d.date, idx)}
                  </span>
                  <img
                    src={getWeatherIconPath(d.condition, true)}
                    alt={d.description}
                    className="h-9 w-9 justify-self-center"
                  />
                  <span className="truncate text-xs opacity-75">
                    {d.description}
                  </span>
                  <div className="flex items-center justify-end gap-3">
                    <span className="w-10 text-right text-sm font-semibold opacity-60">
                      {formatTemperature(d.minTempCelsius, tempUnit)}
                    </span>
                    <div
                      className="relative h-2 w-24 overflow-hidden rounded-full bg-current/15 sm:w-44"
                      title={formatTemperatureRange(
                        d.minTempCelsius,
                        d.maxTempCelsius,
                        tempUnit,
                      )}
                    >
                      <div
                        className="animate-bar-grow absolute top-0 bottom-0 rounded-full"
                        style={{
                          left: `${startPct}%`,
                          width: `${Math.min(spanPct, 100 - startPct)}%`,
                          animationDelay: `${idx * 50}ms`,
                          background: `linear-gradient(90deg, ${getTemperatureColor(
                            d.minTempCelsius,
                          )}, ${getTemperatureColor(d.maxTempCelsius)})`,
                        }}
                      />
                      {idx === 0 && current && (
                        <span
                          className="absolute top-1/2 h-2.5 w-2.5 -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-slate-900 bg-white"
                          style={{ left: `${currentDotPct}%` }}
                        />
                      )}
                    </div>
                    <span className="w-10 text-left text-sm font-semibold">
                      {formatTemperature(d.maxTempCelsius, tempUnit)}
                    </span>
                  </div>
                </div>
              );
            })}
          </div>
        ) : (
          <div className="animate-fade-up relative mt-2 h-[168px]">
            {daily.length > 1 && (
              <svg
                className="pointer-events-none absolute top-[52px] left-0 h-[96px] w-full"
                viewBox={`0 0 ${chartW} 96`}
                preserveAspectRatio="none"
              >
                <polyline
                  pathLength={1}
                  fill="none"
                  stroke="currentColor"
                  strokeOpacity="0.85"
                  strokeWidth="1.5"
                  strokeLinejoin="round"
                  points={dailyMaxPoints}
                  className="animate-line-draw"
                />
                <polyline
                  pathLength={1}
                  fill="none"
                  stroke="currentColor"
                  strokeOpacity="0.45"
                  strokeWidth="1.5"
                  strokeLinejoin="round"
                  points={dailyMinPoints}
                  className="animate-line-draw"
                />
              </svg>
            )}

            <div
              className="grid h-full"
              style={{
                gridTemplateColumns: `repeat(${Math.max(daily.length, 1)}, minmax(0, 1fr))`,
              }}
            >
              {daily.map((d, idx) => {
                const maxY = getDailyY(d.maxTempCelsius);
                const minY = getDailyY(d.minTempCelsius);
                return (
                  <div key={d.date} className="flex flex-col items-center">
                    <span className="h-4 text-[11px] leading-4 font-semibold">
                      {getDayLabel(d.date, idx)}
                    </span>
                    <img
                      src={getWeatherIconPath(d.condition, true)}
                      alt={d.description}
                      className="my-1 h-7 w-7"
                    />
                    <div className="relative h-[96px] w-full">
                      <span
                        className="absolute left-1/2 -translate-x-1/2 text-xs leading-none font-semibold"
                        style={{ top: `${maxY - 19}px` }}
                      >
                        {formatTemperature(d.maxTempCelsius, tempUnit)}
                      </span>
                      <span
                        className="absolute left-1/2 h-1.5 w-1.5 -translate-x-1/2 -translate-y-1/2 rounded-full bg-current"
                        style={{ top: `${maxY}px` }}
                      />
                      <span
                        className="absolute left-1/2 h-1.5 w-1.5 -translate-x-1/2 -translate-y-1/2 rounded-full bg-current opacity-60"
                        style={{ top: `${minY}px` }}
                      />
                      <span
                        className="absolute left-1/2 -translate-x-1/2 text-xs leading-none font-semibold opacity-70"
                        style={{ top: `${minY + 8}px` }}
                      >
                        {formatTemperature(d.minTempCelsius, tempUnit)}
                      </span>
                    </div>
                    <span className="w-full truncate text-center text-[10px] opacity-65">
                      {d.description}
                    </span>
                  </div>
                );
              })}
            </div>
          </div>
        )}
      </section>

      <hr className="mt-7 border-current/20" />

      {/* Air Quality */}
      {aqi && aqiMeta && (
        <section className="my-6 flex items-center gap-6 md:gap-10">
          <div className="w-28 shrink-0 md:w-40">
            <div className="flex items-center gap-1.5 text-[11px] font-semibold tracking-wider uppercase opacity-70">
              <Leaf className="h-3.5 w-3.5" />
              <span>{t(isZh, "空气质量", "Air quality")}</span>
            </div>
            <div className="mt-1 text-5xl font-semibold md:text-6xl">
              {aqi.aqi}
            </div>
            <div className="text-[11px] opacity-65">US AQI</div>
          </div>

          <div className="flex-1 space-y-1.5">
            <div className="text-xl font-semibold">{aqiMeta.category}</div>
            <p className="text-sm opacity-90">{aqiMeta.advice}</p>
            <div className="grid max-w-xs grid-cols-2 gap-6 pt-2">
              <div>
                <div className="text-[11px] opacity-65">PM2.5</div>
                <div className="text-sm font-semibold">
                  {aqi.pm25 !== undefined ? `${aqi.pm25.toFixed(1)} μg/m³` : "--"}
                </div>
              </div>
              <div>
                <div className="text-[11px] opacity-65">PM10</div>
                <div className="text-sm font-semibold">
                  {aqi.pm10 !== undefined ? `${aqi.pm10.toFixed(1)} μg/m³` : "--"}
                </div>
              </div>
            </div>
          </div>
        </section>
      )}

      {/* Sunrise & Sunset */}
      {(() => {
        const todaySunrise = daily[0]?.sunrise;
        const todaySunset = daily[0]?.sunset;
        if (!todaySunrise || !todaySunset || !current) return null;

        const riseMin = parseTimeMinutes(todaySunrise);
        const setMin = parseTimeMinutes(todaySunset);
        const obsMin = parseTimeMinutes(current.observedAt);
        const solar = computeSolarState(
          current.observedAt,
          todaySunrise,
          todaySunset,
        );
        if (riseMin === null || setMin === null || obsMin === null || !solar) {
          return null;
        }

        const svgW = 800;
        const horizonY = 60;
        const midMin = (riseMin + setMin) / 2;
        const halfDay = Math.max(1, (setMin - riseMin) / 2);
        const horizonCos = Math.cos((halfDay / 1440) * Math.PI * 2);
        const maxAbove = Math.max(0.05, 1 - horizonCos);
        const maxBelow = Math.max(0.05, 1 + horizonCos);

        const getSolarY = (minute: number) => {
          const raw =
            Math.cos(((minute - midMin) / 1440) * Math.PI * 2) - horizonCos;
          return raw >= 0
            ? horizonY - (raw / maxAbove) * 44
            : horizonY + (-raw / maxBelow) * 34;
        };

        const steps = 96;
        const wavePts: string[] = [];
        for (let i = 0; i <= steps; i++) {
          const m = (i / steps) * 1440;
          const x = (i / steps) * svgW;
          const y = getSolarY(m);
          wavePts.push(`${i === 0 ? "M" : "L"} ${x.toFixed(1)} ${y.toFixed(1)}`);
        }
        const wavePath = wavePts.join(" ");
        const areaPath = `${wavePath} L ${svgW} ${horizonY} L 0 ${horizonY} Z`;

        const obsPctX = (obsMin / 1440) * 100;
        const obsPctY = (getSolarY(obsMin) / 110) * 100;
        const risePctX = (riseMin / 1440) * 100;
        const setPctX = (setMin / 1440) * 100;
        const horizonPctY = (horizonY / 110) * 100;

        const nextEventLabel = solar.isDaytime
          ? t(
              isZh,
              `距日落 ${formatDaylightDuration(Math.max(0, setMin - obsMin), isZh)}`,
              `Sunset in ${formatDaylightDuration(Math.max(0, setMin - obsMin), isZh)}`,
            )
          : (() => {
              const minsToRise =
                obsMin < riseMin ? riseMin - obsMin : 1440 - obsMin + riseMin;
              return t(
                isZh,
                `距日出 ${formatDaylightDuration(minsToRise, isZh)}`,
                `Sunrise in ${formatDaylightDuration(minsToRise, isZh)}`,
              );
            })();

        return (
          <>
            <section className="my-6 space-y-3">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div className="flex items-center gap-2 text-xs font-semibold tracking-wider uppercase opacity-75">
                  <Sunrise className="h-3.5 w-3.5" />
                  <span>{t(isZh, "日出与日落", "Sunrise & Sunset")}</span>
                </div>
                <div className="flex items-center gap-3 text-xs opacity-70">
                  <span>{nextEventLabel}</span>
                  <span>·</span>
                  <span>
                    {t(isZh, "白昼 ", "Daylight ")}
                    {formatDaylightDuration(solar.daylightMinutes, isZh)}
                  </span>
                </div>
              </div>

              <div className="rounded-xl border border-current/12 bg-black/15 px-4 pt-3 pb-3.5 backdrop-blur-sm">
                <div className="relative h-28 w-full">
                  <svg
                    viewBox="0 0 800 110"
                    preserveAspectRatio="none"
                    className="h-full w-full overflow-visible"
                    aria-hidden="true"
                  >
                    <defs>
                      <linearGradient id="solarDayFill" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor="rgba(251, 191, 36, 0.34)" />
                        <stop offset="100%" stopColor="rgba(251, 191, 36, 0.02)" />
                      </linearGradient>
                      <clipPath id="solarAboveHorizon">
                        <rect x="0" y="0" width="800" height={horizonY} />
                      </clipPath>
                      <clipPath id="solarBelowHorizon">
                        <rect x="0" y={horizonY} width="800" height={110 - horizonY} />
                      </clipPath>
                    </defs>

                    {/* Daytime golden glow above horizon */}
                    <path
                      d={areaPath}
                      fill="url(#solarDayFill)"
                      clipPath="url(#solarAboveHorizon)"
                    />

                    {/* Horizon line */}
                    <line
                      x1="0"
                      y1={horizonY}
                      x2="800"
                      y2={horizonY}
                      stroke="currentColor"
                      strokeOpacity="0.24"
                      strokeWidth="1"
                      strokeDasharray="5 5"
                    />

                    {/* Nighttime curve below horizon */}
                    <path
                      d={wavePath}
                      fill="none"
                      stroke="rgba(148, 163, 184, 0.45)"
                      strokeWidth="2"
                      clipPath="url(#solarBelowHorizon)"
                    />

                    {/* Daytime curve above horizon */}
                    <path
                      d={wavePath}
                      fill="none"
                      stroke="#fbbf24"
                      strokeOpacity="0.9"
                      strokeWidth="2.4"
                      clipPath="url(#solarAboveHorizon)"
                    />
                  </svg>

                  {/* Sunrise & sunset horizon anchors (HTML dots stay perfectly circular) */}
                  <span
                    className="pointer-events-none absolute h-2 w-2 -translate-x-1/2 -translate-y-1/2 rounded-full bg-amber-300/80"
                    style={{ left: `${risePctX}%`, top: `${horizonPctY}%` }}
                  />
                  <span
                    className="pointer-events-none absolute h-2 w-2 -translate-x-1/2 -translate-y-1/2 rounded-full bg-orange-300/80"
                    style={{ left: `${setPctX}%`, top: `${horizonPctY}%` }}
                  />

                  {/* Current time sun / night orb */}
                  {solar.isDaytime ? (
                    <span
                      className="pointer-events-none absolute flex h-5 w-5 -translate-x-1/2 -translate-y-1/2 items-center justify-center rounded-full bg-amber-400/30"
                      style={{ left: `${obsPctX}%`, top: `${obsPctY}%` }}
                    >
                      <span className="h-2.5 w-2.5 rounded-full border border-amber-400 bg-amber-200 shadow-[0_0_8px_rgba(251,191,36,0.9)]" />
                    </span>
                  ) : (
                    <span
                      className="pointer-events-none absolute flex h-4 w-4 -translate-x-1/2 -translate-y-1/2 items-center justify-center rounded-full bg-slate-300/20"
                      style={{ left: `${obsPctX}%`, top: `${obsPctY}%` }}
                    >
                      <span className="h-2 w-2 rounded-full border border-slate-300/80 bg-slate-200/90" />
                    </span>
                  )}
                </div>

                <div className="mt-1 flex items-center justify-between text-xs font-semibold">
                  <div className="flex items-center gap-1.5">
                    <Sunrise className="h-3.5 w-3.5 text-amber-300" />
                    <span className="opacity-75">{t(isZh, "日出", "Sunrise")}</span>
                    <span>{todaySunrise}</span>
                  </div>
                  <div className="flex items-center gap-1.5 opacity-60 text-[11px]">
                    <span>00:00</span>
                    <span>·</span>
                    <span>12:00</span>
                    <span>·</span>
                    <span>24:00</span>
                  </div>
                  <div className="flex items-center gap-1.5">
                    <Sunset className="h-3.5 w-3.5 text-orange-300" />
                    <span className="opacity-75">{t(isZh, "日落", "Sunset")}</span>
                    <span>{todaySunset}</span>
                  </div>
                </div>
              </div>
            </section>

            <hr className="border-current/20" />
          </>
        );
      })()}

      {/* Attribution */}
      <div className="mt-4 text-center">
        <a
          href={
            snapshot?.providerId === "qweather"
              ? "https://www.qweather.com/"
              : "https://open-meteo.com/"
          }
          target="_blank"
          rel="noreferrer"
          className="text-[11px] opacity-65 hover:underline hover:opacity-100"
        >
          {snapshot?.providerId === "qweather"
            ? t(isZh, "天气数据：和风天气", "Weather data: QWeather")
            : t(isZh, "天气数据：Open-Meteo", "Weather data: Open-Meteo")}
        </a>
      </div>
    </div>
  );
}
