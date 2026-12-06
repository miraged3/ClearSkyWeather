import { afterEach, describe, expect, it, vi } from "vitest";
import {
  formatReverseGeocodedName,
  GeolocationError,
  getGeolocationErrorMessage,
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

describe("locateCurrentCity", () => {
  it("throws GeolocationError permission-denied without falling back to IP geolocation", async () => {
    vi.stubGlobal("navigator", {
      geolocation: {
        getCurrentPosition: (_ok: unknown, errCb: (err: unknown) => void) =>
          errCb({ code: 1, message: "User denied Geolocation" }),
      },
    });
    const fetchMock = vi.fn();
    vi.stubGlobal("fetch", fetchMock);

    await expect(locateCurrentCity(true)).rejects.toMatchObject({
      name: "GeolocationError",
      code: "permission-denied",
    });
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it("throws GeolocationError unavailable when navigator.geolocation is absent", async () => {
    vi.stubGlobal("navigator", {});
    const fetchMock = vi.fn();
    vi.stubGlobal("fetch", fetchMock);

    await expect(locateCurrentCity(false)).rejects.toBeInstanceOf(
      GeolocationError,
    );
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it("formats localized error message for permission-denied", () => {
    const err = new GeolocationError("permission-denied");
    expect(getGeolocationErrorMessage(err, true)).toContain("未开启定位权限");
    expect(getGeolocationErrorMessage(err, false)).toContain(
      "Location permission is disabled",
    );
  });

  it("uses Nominatim fallback in locateCurrentCity when BigDataCloud fails", async () => {
    vi.stubGlobal("navigator", {
      geolocation: {
        getCurrentPosition: (ok: (pos: GeolocationPosition) => void) =>
          ok({
            coords: { latitude: 31.0437, longitude: 121.5289 },
          } as GeolocationPosition),
      },
    });
    const fetchMock = vi
      .fn()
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
