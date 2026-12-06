import { describe, expect, it } from "vitest";
import {
  computeVisibleTiles,
  getRadarTileUrl,
  RADAR_MAX_NATIVE_ZOOM,
  TILE_SIZE,
} from "./radar";

describe("radar tile overzooming", () => {
  it("keeps native tile size at or below RADAR_MAX_NATIVE_ZOOM", () => {
    const res = computeVisibleTiles({
      latitude: 31.1128,
      longitude: 121.3817,
      zoom: 7,
      panX: 0,
      panY: 0,
      viewportWidth: 800,
      viewportHeight: 600,
      maxNativeZoom: RADAR_MAX_NATIVE_ZOOM,
    });

    expect(res.tileZoom).toBe(7);
    expect(res.list.length).toBeGreaterThan(0);
    expect(res.list[0].size).toBe(TILE_SIZE);
  });

  it("overzooms Z7 tiles cleanly for Z8+ while aligning pin position with base map", () => {
    const base = computeVisibleTiles({
      latitude: 31.1128,
      longitude: 121.3817,
      zoom: 9,
      panX: 120,
      panY: -80,
      viewportWidth: 960,
      viewportHeight: 640,
    });
    const radar = computeVisibleTiles({
      latitude: 31.1128,
      longitude: 121.3817,
      zoom: 9,
      panX: 120,
      panY: -80,
      viewportWidth: 960,
      viewportHeight: 640,
      maxNativeZoom: RADAR_MAX_NATIVE_ZOOM,
    });

    expect(base.tileZoom).toBe(9);
    expect(radar.tileZoom).toBe(7);
    expect(radar.list[0].size).toBe(TILE_SIZE * 4);
    expect(radar.pinLeft).toBeCloseTo(base.pinLeft, 6);
    expect(radar.pinTop).toBeCloseTo(base.pinTop, 6);
  });

  it("clamps radar tile URL zoom to RADAR_MAX_NATIVE_ZOOM", () => {
    const url = getRadarTileUrl(
      "https://tilecache.rainviewer.com",
      "/v2/radar/123456",
      9,
      107,
      52,
    );
    expect(url).toBe(
      "https://tilecache.rainviewer.com/v2/radar/123456/256/7/107/52/2/1_1.png",
    );
  });
});
