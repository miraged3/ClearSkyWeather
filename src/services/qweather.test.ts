import { afterEach, describe, expect, it, vi } from "vitest";
import {
  fetchQWeatherSnapshot,
  isQWeatherNightIcon,
  mapQWeatherIconCode,
  mapQWeatherSeverity,
  normalizeQWeatherHost,
} from "./qweather";

afterEach(() => {
  vi.unstubAllGlobals();
});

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
  it("maps icon codes, night icons, and alert severities", () => {
    expect(mapQWeatherIconCode("100")).toBe("clear");
    expect(mapQWeatherIconCode("150")).toBe("clear");
    expect(mapQWeatherIconCode("302")).toBe("thunderstorm");
    expect(isQWeatherNightIcon("150")).toBe(true);
    expect(isQWeatherNightIcon("100")).toBe(false);
    expect(mapQWeatherSeverity("Orange")).toBe("severe");
    expect(mapQWeatherSeverity("红色")).toBe("extreme");
  });
});

describe("fetchQWeatherSnapshot location param", () => {
  const mockFetch = () => {
    const fn = vi.fn().mockImplementation((url: string) => {
      if (url.includes("/v7/weather/now")) {
        return Promise.resolve(
          new Response(
            JSON.stringify({
              code: "200",
              now: {
                obsTime: "2026-12-06T14:30+08:00",
                temp: "18",
                feelsLike: "17",
                icon: "100",
                text: "晴",
                humidity: "45",
              },
            }),
            { status: 200 },
          ),
        );
      }
      return Promise.resolve(
        new Response(JSON.stringify({ code: "200" }), { status: 200 }),
      );
    });
    vi.stubGlobal("fetch", fn);
    return fn;
  };

  it("uses providerLocationId when available", async () => {
    const fn = mockFetch();
    await fetchQWeatherSnapshot(
      {
        id: "39.9042,116.4074",
        displayName: "北京",
        latitude: 39.9042,
        longitude: 116.4074,
        timeZoneId: "Asia/Shanghai",
        providerLocationId: "101010100",
      },
      "https://abc.qweatherapi.com",
      "test-key",
      true,
    );
    expect(fn.mock.calls[0][0]).toContain("location=101010100");
  });

  it("rounds fallback coordinates to 2 decimal places for QWeather v7 API", async () => {
    const fn = mockFetch();
    await fetchQWeatherSnapshot(
      {
        id: "31.0437,121.5289",
        displayName: "上海市 闵行区",
        latitude: 31.0437,
        longitude: 121.5289,
        timeZoneId: "Asia/Shanghai",
      },
      "https://abc.qweatherapi.com",
      "test-key",
      true,
    );
    expect(fn.mock.calls[0][0]).toContain("location=121.53%2C31.04");
  });
});
