import { afterEach, describe, expect, it, vi } from "vitest";
import {
  fetchIpCoordinates,
  formatReverseGeocodedName,
  isPlaceholderLocationName,
  locateCurrentCity,
  reverseGeocodeCoordinates,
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

  it("uses Nominatim fallback in locateCurrentCity when BigDataCloud fails", async () => {
    vi.stubGlobal("navigator", {});
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({ latitude: "31.0437", longitude: "121.5289" }),
          { status: 200 },
        ),
      )
      .mockRejectedValueOnce(new Error("bigdatacloud timeout"))
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            address: {
              city: "闵行区",
              state: "上海市",
              country: "中国",
            },
          }),
          { status: 200 },
        ),
      );
    vi.stubGlobal("fetch", fetchMock);

    await expect(locateCurrentCity(true)).resolves.toEqual({
      id: "31.0437,121.5289",
      displayName: "上海市 闵行区",
      latitude: 31.0437,
      longitude: 121.5289,
      timeZoneId: "auto",
      administrativeArea: "上海市",
      country: "中国",
      isDeviceLocation: true,
    });
  });
});

describe("isPlaceholderLocationName", () => {
  it("recognizes empty and generic fallback names", () => {
    expect(isPlaceholderLocationName("")).toBe(true);
    expect(isPlaceholderLocationName("  当前位置  ")).toBe(true);
    expect(isPlaceholderLocationName("Current location")).toBe(true);
    expect(isPlaceholderLocationName("上海市 闵行区")).toBe(false);
  });
});

describe("reverseGeocodeCoordinates", () => {
  it("falls back to Nominatim when BigDataCloud returns non-ok status", async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(new Response("rate limited", { status: 429 }))
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            address: {
              city: "Sydney",
              state: "New South Wales",
              country: "Australia",
            },
          }),
          { status: 200 },
        ),
      );
    vi.stubGlobal("fetch", fetchMock);

    await expect(
      reverseGeocodeCoordinates(-33.8688, 151.2093, false),
    ).resolves.toEqual({
      displayName: "Sydney",
      administrativeArea: "New South Wales",
      country: "Australia",
    });
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });

  it("returns null when both BigDataCloud and Nominatim fail", async () => {
    const fetchMock = vi
      .fn()
      .mockRejectedValueOnce(new Error("network error"))
      .mockResolvedValueOnce(new Response("error", { status: 503 }));
    vi.stubGlobal("fetch", fetchMock);

    await expect(
      reverseGeocodeCoordinates(31.0437, 121.5289, true),
    ).resolves.toBeNull();
  });
});
