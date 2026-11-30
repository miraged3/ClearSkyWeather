import { describe, expect, it } from "vitest";
import { resolveWeatherEffectParams } from "./WeatherEffectsCanvas";

describe("resolveWeatherEffectParams", () => {
  it("configures bright solar glow and no stars for daytime clear weather", () => {
    const params = resolveWeatherEffectParams({
      condition: "clear",
      isDay: true,
    });

    expect(params.isDay).toBe(1);
    expect(params.sunGlow).toBeGreaterThan(0.6);
    expect(params.stars).toBe(0);
    expect(params.rainIntensity).toBe(0);
  });

  it("configures starfield and no sun glow for nighttime clear weather", () => {
    const params = resolveWeatherEffectParams({
      condition: "clear",
      isDay: false,
    });

    expect(params.isDay).toBe(0);
    expect(params.stars).toBeGreaterThan(0.6);
    expect(params.sunGlow).toBe(0);
  });

  it("enables heavy rain, dense clouds, and lightning for thunderstorm", () => {
    const params = resolveWeatherEffectParams({
      condition: "thunderstorm",
      isDay: false,
      precipitationMm: 10,
    });

    expect(params.rainIntensity).toBeGreaterThan(0.7);
    expect(params.lightningIntensity).toBeGreaterThan(0.7);
    expect(params.cloudDensity).toBeGreaterThan(0.7);
  });

  it("configures snow and mixed precipitation for snow and sleet", () => {
    const snow = resolveWeatherEffectParams({
      condition: "snow",
      isDay: true,
    });
    const sleet = resolveWeatherEffectParams({
      condition: "sleet",
      isDay: true,
    });

    expect(snow.snowIntensity).toBeGreaterThan(0.5);
    expect(snow.rainIntensity).toBe(0);
    expect(sleet.snowIntensity).toBeGreaterThan(0);
    expect(sleet.rainIntensity).toBeGreaterThan(0);
  });

  it("configures fog and sand-dust intensities", () => {
    const fog = resolveWeatherEffectParams({
      condition: "fog",
      isDay: true,
    });
    const dust = resolveWeatherEffectParams({
      condition: "sand-dust",
      isDay: true,
    });

    expect(fog.fogIntensity).toBeGreaterThan(0.5);
    expect(dust.dustIntensity).toBeGreaterThan(0.5);
  });

  it("scales windFactor with windSpeedKmh and clamps within [0.15, 1.0]", () => {
    const calm = resolveWeatherEffectParams({
      condition: "rain",
      isDay: true,
      windSpeedKmh: 0,
    });
    const breezy = resolveWeatherEffectParams({
      condition: "rain",
      isDay: true,
      windSpeedKmh: 30,
    });
    const gale = resolveWeatherEffectParams({
      condition: "rain",
      isDay: true,
      windSpeedKmh: 120,
    });

    expect(calm.windFactor).toBe(0.15);
    expect(breezy.windFactor).toBeGreaterThan(calm.windFactor);
    expect(gale.windFactor).toBe(1.0);
  });
});
