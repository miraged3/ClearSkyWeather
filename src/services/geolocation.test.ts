import { describe, expect, it } from "vitest";
import { formatReverseGeocodedName } from "./geolocation";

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
