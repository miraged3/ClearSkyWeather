import { describe, expect, it } from "vitest";
import { computeCnAqi, computeUsAqi } from "./aqi";

describe("AQI standard calculators", () => {
  it("computes China HJ 633-2012 AQI correctly at standard breakpoints", () => {
    expect(computeCnAqi({ pm25: 35 })).toBe(50);
    expect(computeCnAqi({ pm25: 75 })).toBe(100);
    expect(computeCnAqi({ pm25: 115, pm10: 50 })).toBe(150);
    expect(computeCnAqi({ pm25: 350 })).toBe(400);
  });

  it("computes US EPA AQI correctly including multi-pollutant max", () => {
    expect(computeUsAqi({ pm25: 9.0 })).toBe(50);
    expect(computeUsAqi({ pm25: 35.4 })).toBe(100);
    expect(computeUsAqi({ pm25: 5.0, pm10: 154 })).toBe(100);
  });

  it("returns undefined when no valid pollutants are provided", () => {
    expect(computeCnAqi({})).toBeUndefined();
    expect(computeUsAqi({ pm25: -1 })).toBeUndefined();
  });
});
