import { describe, expect, it } from "vitest";
import { isSnapshotFresh, type CachedWeatherRecord } from "./weatherCache";

describe("weatherCache", () => {
  it("evaluates freshness against expiresAt", () => {
    const record = { expiresAt: 2000 } as CachedWeatherRecord;
    expect(isSnapshotFresh(record, 1500)).toBe(true);
    expect(isSnapshotFresh(record, 2000)).toBe(false);
    expect(isSnapshotFresh(null, 1000)).toBe(false);
  });
});
