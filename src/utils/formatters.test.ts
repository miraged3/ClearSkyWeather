import { describe, expect, it } from "vitest";
import {
  computeSolarState,
  formatDaylightDuration,
  formatPressure,
  formatTemperature,
  formatTemperatureRange,
  getWeatherBackgroundPath,
  getWeatherIconPath,
  getWeatherLottiePath,
  isDaytimeHour,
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

  it("uses actual sunrise/sunset in isDaytimeHour when provided", () => {
    expect(isDaytimeHour("2026-11-29T06:00", "06:35", "16:50")).toBe(false);
    expect(isDaytimeHour("2026-11-29T16:00", "06:35", "16:50")).toBe(true);
    expect(isDaytimeHour("2026-11-29T17:00", "06:35", "16:50")).toBe(false);
  });
});
