import { describe, expect, it } from "vitest";
import {
  mapQWeatherIconCode,
  mapQWeatherSeverity,
  normalizeQWeatherHost,
} from "./qweather";

describe("normalizeQWeatherHost", () => {
  it("normalizes bare and https hosts", () => {
    expect(normalizeQWeatherHost("abc.qweatherapi.com/")).toBe(
      "https://abc.qweatherapi.com",
    );
    expect(normalizeQWeatherHost("https://devapi.qweather.com/v7")).toBe(
      "https://devapi.qweather.com",
    );
  });

  it("rejects empty or non-https hosts", () => {
    expect(normalizeQWeatherHost("   ")).toBeNull();
    expect(normalizeQWeatherHost("http://devapi.qweather.com")).toBeNull();
  });
});

describe("QWeather mappers", () => {
  it("maps icon codes and alert severities", () => {
    expect(mapQWeatherIconCode("100")).toBe("clear");
    expect(mapQWeatherIconCode("302")).toBe("thunderstorm");
    expect(mapQWeatherSeverity("Orange")).toBe("severe");
    expect(mapQWeatherSeverity("红色")).toBe("extreme");
  });
});
