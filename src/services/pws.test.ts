import { describe, expect, it } from "vitest";
import type { WeatherSnapshot } from "../types/weather";
import {
  mergePwsObservation,
  normalizePwsStationId,
  parseNearbyPwsStationsResponse,
  parsePwsObservationResponse,
} from "./pws";

describe("normalizePwsStationId", () => {
  it("normalizes valid station ids to uppercase", () => {
    expect(normalizePwsStationId(" kcaelkgr63 ")).toBe("KCAELKGR63");
    expect(normalizePwsStationId("KCA-ELK_1")).toBe("KCA-ELK_1");
  });

  it("rejects empty or invalid station ids", () => {
    expect(normalizePwsStationId("")).toBeNull();
    expect(normalizePwsStationId("ab")).toBeNull();
    expect(normalizePwsStationId("bad id!")).toBeNull();
  });
});

describe("parseNearbyPwsStationsResponse", () => {
  it("extracts station id, neighborhood, and distance", () => {
    const parsed = parseNearbyPwsStationsResponse({
      location: {
        stationId: ["kcaelkgr63", "KCAELKGR10"],
        stationName: ["Elk Grove - Fallbrook", "Laguna"],
        distanceKm: [1.2, 3.8],
      },
    });
    expect(parsed).toEqual([
      {
        stationId: "KCAELKGR63",
        neighborhood: "Elk Grove - Fallbrook",
        distanceKm: 1.2,
      },
      {
        stationId: "KCAELKGR10",
        neighborhood: "Laguna",
        distanceKm: 3.8,
      },
    ]);
  });
});

describe("parsePwsObservationResponse & mergePwsObservation", () => {
  it("parses metric observation and merges onto primary snapshot", () => {
    const obs = parsePwsObservationResponse({
      observations: [
        {
          stationID: "KCAELKGR63",
          neighborhood: "Elk Grove - Fallbrook",
          obsTimeLocal: "2026-11-28 14:25:00",
          humidity: 48,
          winddir: 315,
          metric: {
            temp: 19.4,
            heatIndex: 19.4,
            windChill: 19.4,
            windSpeed: 12.5,
            pressure: 1016.2,
            precipTotal: 0.0,
            dewpt: 8.1,
          },
        },
      ],
    });

    expect(obs).not.toBeNull();

    const baseSnapshot: WeatherSnapshot = {
      providerId: "open-meteo",
      location: {
        id: "38.4088,-121.3716",
        displayName: "Elk Grove",
        latitude: 38.4088,
        longitude: -121.3716,
        timeZoneId: "America/Los_Angeles",
        pwsStationId: "KCAELKGR63",
      },
      fetchedAt: "2026-11-28T22:00:00Z",
      current: {
        observedAt: "2026-11-28T14:00",
        isDay: true,
        temperatureCelsius: 18,
        feelsLikeCelsius: 18,
        humidityPercent: 55,
        condition: "clear",
        description: "Clear",
        pressureHpa: 1014,
      },
      hourly: [],
      daily: [],
    };

    const merged = mergePwsObservation(baseSnapshot, obs!);
    expect(merged.pwsStation).toEqual({
      stationId: "KCAELKGR63",
      neighborhood: "Elk Grove - Fallbrook",
    });
    expect(merged.current.temperatureCelsius).toBe(19.4);
    expect(merged.current.pressureHpa).toBe(1016.2);
    expect(merged.current.humidityPercent).toBe(48);
    expect(merged.current.condition).toBe("clear");
    expect(merged.current.description).toBe("Clear");
  });
});
