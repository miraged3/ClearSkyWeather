import { describe, expect, it } from "vitest";
import {
  computeSolarState,
  formatDaylightDuration,
  formatPrecipitation,
  formatPressure,
  formatTemperature,
  formatTemperatureRange,
  formatUvIndex,
  formatVisibility,
  formatWindSpeed,
  getAlertIconPath,
  getBeaufortScale,
  getCityCurrentMinutes,
  getWeatherBackgroundPath,
  getWeatherIconPath,
  getWeatherLottiePath,
  isDaytimeHour,
  minutesToHm,
} from "./formatters";

describe("formatTemperature", () => {
  it("converts celsius to fahrenheit", () => {
    expect(formatTemperature(0, "fahrenheit")).toBe("32°");
    expect(formatTemperature(20, "fahrenheit")).toBe("68°");
    expect(formatTemperature(-40, "fahrenheit")).toBe("-40°");
  });

  it("formats celsius ranges", () => {
    expect(formatTemperatureRange(18, 27, "celsius")).toBe("18° / 27°");
  });
});

describe("formatPressure", () => {
  it("formats hPa", () => {
    expect(formatPressure(1013, "hpa")).toBe("1013 hPa");
    expect(formatPressure(1013.25, "hpa")).toBe("1013.3 hPa");
  });

  it("formats inHg", () => {
    expect(formatPressure(1013.25, "inhg")).toBe("29.92 inHg");
    expect(formatPressure(1000, "inhg")).toBe("29.53 inHg");
  });

  it("formats both hPa and inHg", () => {
    expect(formatPressure(1013.25, "both")).toBe("1013.3 hPa · 29.92 inHg");
  });
});

describe("weather asset mapping", () => {
  it("maps day and night clear assets", () => {
    expect(getWeatherIconPath("clear", true)).toBe("/assets/meteocons/clear-day.svg");
    expect(getWeatherIconPath("clear", false)).toBe("/assets/meteocons/clear-night.svg");
    expect(getWeatherLottiePath("clear", true)).toBe("/assets/meteocons/Lottie/clear-day.json");
    expect(getWeatherBackgroundPath("clear", false)).toBe("/assets/backgrounds/clear-night.jpg");
  });
});

describe("solar trajectory helpers", () => {
  it("computes midday progress and daylight duration", () => {
    const solar = computeSolarState("2026-11-29T12:00", "06:00", "18:00");
    expect(solar).toEqual({
      progress: 0.5,
      isDaytime: true,
      daylightMinutes: 720,
    });
    expect(formatDaylightDuration(618, true)).toBe("10 小时 18 分钟");
    expect(formatDaylightDuration(618, false)).toBe("10h 18m");
  });

  it("clamps solar progress outside daylight hours", () => {
    const beforeDawn = computeSolarState("2026-11-29T05:00", "06:30", "17:00");
    const afterDusk = computeSolarState("2026-11-29T20:00", "06:30", "17:00");
    expect(beforeDawn?.isDaytime).toBe(false);
    expect(beforeDawn?.progress).toBe(0);
    expect(afterDusk?.isDaytime).toBe(false);
    expect(afterDusk?.progress).toBe(1);
  });

  it("uses actual sunrise/sunset in isDaytimeHour when provided, including cross-midnight sunset", () => {
    expect(isDaytimeHour("2026-11-29T06:00", "06:35", "16:50")).toBe(false);
    expect(isDaytimeHour("2026-11-29T16:00", "06:35", "16:50")).toBe(true);
    expect(isDaytimeHour("2026-11-29T17:00", "06:35", "16:50")).toBe(false);
    expect(isDaytimeHour("2026-06-21T23:30", "03:30", "00:45")).toBe(true);
    expect(isDaytimeHour("2026-06-21T02:00", "03:30", "00:45")).toBe(false);
  });

  it("computes real-time city minutes using timezone or utc offset", () => {
    const fixedNow = new Date("2026-12-06T06:30:00Z");
    expect(
      getCityCurrentMinutes({ timeZoneId: "Asia/Shanghai", now: fixedNow }),
    ).toBe(14 * 60 + 30);
    expect(
      getCityCurrentMinutes({
        timeZoneId: "auto",
        utcOffsetSeconds: -5 * 3600,
        now: fixedNow,
      }),
    ).toBe(90);
    expect(minutesToHm(14 * 60 + 30)).toBe("14:30");
  });
});

describe("wind, precipitation, UV, and alert icon helpers", () => {
  it("formats wind speed across km/h, m/s, mph, and Beaufort scale", () => {
    expect(formatWindSpeed(36, "kmh", true)).toBe("36 km/h");
    expect(formatWindSpeed(36, "ms", true)).toBe("10.0 m/s");
    expect(formatWindSpeed(16.09344, "mph", false)).toBe("10 mph");
    expect(getBeaufortScale(15)).toBe(3);
    expect(formatWindSpeed(15, "bft", true)).toBe("3 级");
    expect(formatWindSpeed(15, "bft", false)).toBe("Bft 3");
  });

  it("formats precipitation, visibility, and UV index", () => {
    expect(formatPrecipitation(25.4, "in")).toBe("1.00 in");
    expect(formatPrecipitation(3.2, "mm")).toBe("3.2 mm");
    expect(formatVisibility(16.09344, "mph")).toBe("10 mi");
    expect(formatVisibility(12.5, "kmh")).toBe("12.5 km");
    expect(formatUvIndex(6.6, true)).toBe("7 · 强");
    expect(formatUvIndex(2.1, false)).toBe("2 · Low");
  });

  it("maps weather alerts to specialized Meteocons alert SVGs", () => {
    const base = {
      id: "1",
      headline: "",
      issuedAt: "2026-12-06T00:00",
      severity: "severe" as const,
      description: "",
    };
    expect(getAlertIconPath({ ...base, eventName: "台风橙色预警" })).toBe(
      "/assets/meteocons/Alerts/hurricane-alert.svg",
    );
    expect(getAlertIconPath({ ...base, eventName: "暴雨红色预警" })).toBe(
      "/assets/meteocons/Alerts/extreme-rain.svg",
    );
    expect(getAlertIconPath({ ...base, eventName: "寒潮蓝色预警" })).toBe(
      "/assets/meteocons/Alerts/thermometer-colder.svg",
    );
    expect(getAlertIconPath({ ...base, eventName: "未知预警" })).toBe(
      "/assets/meteocons/Alerts/weather-alert.svg",
    );
  });
});
