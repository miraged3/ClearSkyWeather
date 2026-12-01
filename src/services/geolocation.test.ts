import { afterEach, describe, expect, it, vi } from "vitest";
import {
  fetchIpCoordinates,
  formatReverseGeocodedName,
  locateCurrentCity,
} from "./geolocation";

afterEach(() => {
  vi.unstubAllGlobals();
});

describe("formatReverseGeocodedName", () => {
  it("combines Chinese city and locality with a space", () => {
    expect(
      formatReverseGeocodedName(
        { city: "上海市", locality: "浦东新区" },
        true,
      ),
    ).toBe("上海市 浦东新区");
  });

  it("splits locality when it already starts with the city prefix", () => {
    expect(
      formatReverseGeocodedName(
        { city: "上海市", locality: "上海市闵行区" },
        true,
      ),
    ).toBe("上海市 闵行区");
  });

  it("deduplicates identical city and locality", () => {
    expect(
      formatReverseGeocodedName(
        { city: "上海市", locality: "上海市" },
        true,
      ),
    ).toBe("上海市");
  });

  it("combines English city and locality with comma", () => {
    expect(
      formatReverseGeocodedName(
        { city: "Shanghai", locality: "Pudong" },
        false,
      ),
    ).toBe("Shanghai, Pudong");
  });

  it("falls back to principalSubdivision when city and locality are empty", () => {
    expect(
      formatReverseGeocodedName({ principalSubdivision: "California" }, false),
    ).toBe("California");
  });
});

describe("fetchIpCoordinates", () => {
  it("returns parsed numeric coordinates from get.geojs.io", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(
          JSON.stringify({ latitude: "39.9042", longitude: "116.4074" }),
          { status: 200 },
        ),
      ),
    );

    await expect(fetchIpCoordinates()).resolves.toEqual({
      latitude: 39.9042,
      longitude: 116.4074,
    });
  });

  it("falls back to ipwho.is when get.geojs.io fails", async () => {
    const fetchMock = vi
      .fn()
      .mockRejectedValueOnce(new Error("geojs network error"))
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            success: true,
            latitude: 31.2304,
            longitude: 121.4737,
          }),
          { status: 200 },
        ),
      );
    vi.stubGlobal("fetch", fetchMock);

    await expect(fetchIpCoordinates()).resolves.toEqual({
      latitude: 31.2304,
      longitude: 121.4737,
    });
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });

  it("throws when both providers fail or return invalid coordinates", async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({ latitude: "invalid", longitude: "116.4" }),
          { status: 200 },
        ),
      )
      .mockResolvedValueOnce(
        new Response(JSON.stringify({ success: false }), { status: 200 }),
      );
    vi.stubGlobal("fetch", fetchMock);

    await expect(fetchIpCoordinates()).rejects.toThrow("IP geolocation failed");
  });
});

describe("locateCurrentCity", () => {
  it("falls back to IP geolocation when navigator.geolocation is unavailable", async () => {
    vi.stubGlobal("navigator", {});
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({ latitude: "39.9042", longitude: "116.4074" }),
          { status: 200 },
        ),
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            city: "北京市",
            locality: "朝阳区",
            principalSubdivision: "北京市",
            countryName: "China",
          }),
          { status: 200 },
        ),
      );
    vi.stubGlobal("fetch", fetchMock);

    await expect(locateCurrentCity(true)).resolves.toEqual({
      id: "39.9042,116.4074",
      displayName: "北京市 朝阳区",
      latitude: 39.9042,
      longitude: 116.4074,
      timeZoneId: "auto",
      administrativeArea: "北京市",
      country: "China",
      isDeviceLocation: true,
    });
  });
});
