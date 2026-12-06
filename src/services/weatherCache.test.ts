import { describe, expect, it } from "vitest";
import {
  buildCacheKey,
  isSnapshotFresh,
  type CachedWeatherRecord,
} from "./weatherCache";

describe("weatherCache", () => {
  it("evaluates freshness against expiresAt", () => {
    const record = { expiresAt: 2000 } as CachedWeatherRecord;
    expect(isSnapshotFresh(record, 1500)).toBe(true);
    expect(isSnapshotFresh(record, 2000)).toBe(false);
    expect(isSnapshotFresh(null, 1000)).toBe(false);
  });

  it("separates cache keys by language and PWS station", () => {
    const zhKey = buildCacheKey("open-meteo", "39.9042,116.4074", true);
    const enKey = buildCacheKey("open-meteo", "39.9042,116.4074", false);
    const pwsKey = buildCacheKey(
      "open-meteo",
      "39.9042,116.4074",
      true,
      "IBJ123",
    );
    expect(zhKey).not.toBe(enKey);
    expect(zhKey).not.toBe(pwsKey);
  });
});
