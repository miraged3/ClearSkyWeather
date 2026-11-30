import { useEffect, useRef } from "react";
import type { WeatherCondition } from "../types/weather";

export interface WeatherEffectInput {
  condition: WeatherCondition;
  isDay: boolean;
  windSpeedKmh?: number;
  precipitationMm?: number;
  cloudCoverPercent?: number;
}

export interface WeatherEffectParams {
  isDay: number;
  sunGlow: number;
  stars: number;
  cloudDensity: number;
  cloudDarkness: number;
  rainIntensity: number;
  snowIntensity: number;
  hailIntensity: number;
  lightningIntensity: number;
  fogIntensity: number;
  dustIntensity: number;
  windFactor: number;
}

export interface WeatherEffectsCanvasProps extends WeatherEffectInput {}

function clamp01(value: number): number {
  return Math.max(0, Math.min(1, value));
}

function clamp(value: number, min: number, max: number): number {
  return Math.max(min, Math.min(max, value));
}

export function resolveWeatherEffectParams(
  input: WeatherEffectInput,
): WeatherEffectParams {
  const { condition, isDay, windSpeedKmh, precipitationMm, cloudCoverPercent } =
    input;

  const windFactor = clamp(0.15 + ((windSpeedKmh ?? 12) / 60) * 0.85, 0.15, 1.0);
  const precipBoost =
    precipitationMm !== undefined
      ? clamp01(precipitationMm / 8) * 0.25
      : 0;
  const cloudBoost =
    cloudCoverPercent !== undefined
      ? clamp01(cloudCoverPercent / 100) * 0.2
      : 0;

  const base: WeatherEffectParams = {
    isDay: isDay ? 1 : 0,
    sunGlow: 0,
    stars: 0,
    cloudDensity: 0,
    cloudDarkness: isDay ? 0.12 : 0.72,
    rainIntensity: 0,
    snowIntensity: 0,
    hailIntensity: 0,
    lightningIntensity: 0,
    fogIntensity: 0,
    dustIntensity: 0,
    windFactor,
  };

  switch (condition) {
    case "clear":
    case "hot":
      if (isDay) {
        base.sunGlow = condition === "hot" ? 1.0 : 0.85;
        base.cloudDensity = clamp01(0.08 + cloudBoost * 0.5);
      } else {
        base.stars = 0.92;
        base.cloudDensity = clamp01(0.06 + cloudBoost * 0.4);
      }
      break;

    case "cold":
      if (isDay) {
        base.sunGlow = 0.45;
        base.cloudDensity = clamp01(0.18 + cloudBoost * 0.5);
        base.fogIntensity = 0.14;
      } else {
        base.stars = 0.85;
        base.cloudDensity = clamp01(0.15 + cloudBoost * 0.4);
      }
      break;

    case "partly-cloudy":
      if (isDay) {
        base.sunGlow = 0.52;
        base.cloudDensity = clamp01(0.38 + cloudBoost);
        base.cloudDarkness = 0.16;
      } else {
        base.stars = 0.45;
        base.cloudDensity = clamp01(0.35 + cloudBoost);
        base.cloudDarkness = 0.76;
      }
      break;

    case "cloudy":
      base.cloudDensity = clamp01(0.65 + cloudBoost);
      base.cloudDarkness = isDay ? 0.34 : 0.82;
      base.sunGlow = isDay ? 0.14 : 0;
      break;

    case "overcast":
      base.cloudDensity = clamp01(0.84 + cloudBoost * 0.6);
      base.cloudDarkness = isDay ? 0.58 : 0.9;
      break;

    case "rain":
      base.cloudDensity = clamp01(0.82 + cloudBoost * 0.5);
      base.cloudDarkness = isDay ? 0.68 : 0.92;
      base.rainIntensity = clamp01(0.75 + precipBoost);
      base.fogIntensity = 0.18;
      break;

    case "freezing-rain":
      base.cloudDensity = clamp01(0.82 + cloudBoost * 0.5);
      base.cloudDarkness = isDay ? 0.66 : 0.9;
      base.rainIntensity = clamp01(0.68 + precipBoost);
      base.fogIntensity = 0.28;
      break;

    case "thunderstorm":
      base.cloudDensity = clamp01(0.92 + cloudBoost * 0.4);
      base.cloudDarkness = isDay ? 0.84 : 0.96;
      base.rainIntensity = clamp01(0.92 + precipBoost * 0.32);
      base.lightningIntensity = 0.95;
      base.fogIntensity = 0.22;
      break;

    case "snow":
      base.cloudDensity = clamp01(0.72 + cloudBoost * 0.6);
      base.cloudDarkness = isDay ? 0.38 : 0.78;
      base.snowIntensity = clamp01(0.78 + precipBoost * 0.6);
      base.fogIntensity = 0.15;
      break;

    case "sleet":
      base.cloudDensity = clamp01(0.78 + cloudBoost * 0.5);
      base.cloudDarkness = isDay ? 0.55 : 0.85;
      base.snowIntensity = clamp01(0.55 + precipBoost * 0.5);
      base.rainIntensity = clamp01(0.45 + precipBoost * 0.5);
      base.fogIntensity = 0.18;
      break;

    case "hail":
      base.cloudDensity = clamp01(0.85 + cloudBoost * 0.4);
      base.cloudDarkness = isDay ? 0.72 : 0.92;
      base.hailIntensity = clamp01(0.82 + precipBoost * 0.5);
      base.rainIntensity = 0.32;
      break;

    case "fog":
      base.cloudDensity = 0.45;
      base.cloudDarkness = isDay ? 0.3 : 0.75;
      base.fogIntensity = 0.88;
      break;

    case "haze":
      base.cloudDensity = 0.3;
      base.cloudDarkness = isDay ? 0.32 : 0.72;
      base.fogIntensity = 0.72;
      base.sunGlow = isDay ? 0.25 : 0;
      break;

    case "sand-dust":
      base.cloudDensity = 0.35;
      base.cloudDarkness = isDay ? 0.42 : 0.78;
      base.dustIntensity = 0.88;
      base.fogIntensity = 0.45;
      break;

    case "unknown":
    default:
      if (isDay) {
        base.sunGlow = 0.3;
        base.cloudDensity = 0.22;
      } else {
        base.stars = 0.4;
        base.cloudDensity = 0.2;
      }
      break;
  }

  return base;
}

const VERTEX_SHADER_SOURCE = `
attribute vec2 a_position;
varying vec2 v_uv;

void main() {
  v_uv = a_position * 0.5 + 0.5;
  gl_Position = vec4(a_position, 0.0, 1.0);
}
`;

const FRAGMENT_SHADER_SOURCE = `
#ifdef GL_FRAGMENT_PRECISION_HIGH
precision highp float;
#else
precision mediump float;
#endif

varying vec2 v_uv;

uniform vec2 u_resolution;
uniform float u_time;
uniform float u_isDay;
uniform float u_sunGlow;
uniform float u_stars;
uniform float u_cloudDensity;
uniform float u_cloudDarkness;
uniform float u_rain;
uniform float u_snow;
uniform float u_hail;
uniform float u_lightning;
uniform float u_fog;
uniform float u_dust;
uniform float u_wind;

float hash11(float p) {
  p = fract(p * 0.1031);
  p *= p + 33.33;
  p *= p + p;
  return fract(p);
}

float hash21(vec2 p) {
  vec3 p3 = fract(vec3(p.xyx) * 0.1031);
  p3 += dot(p3, p3.yzx + 33.33);
  return fract((p3.x + p3.y) * p3.z);
}

vec2 hash22(vec2 p) {
  vec3 p3 = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
  p3 += dot(p3, p3.yzx + 33.33);
  return fract((p3.xx + p3.yz) * p3.zy);
}

float noise(vec2 p) {
  vec2 i = floor(p);
  vec2 f = fract(p);
  vec2 u = f * f * (3.0 - 2.0 * f);
  float a = hash21(i);
  float b = hash21(i + vec2(1.0, 0.0));
  float c = hash21(i + vec2(0.0, 1.0));
  float d = hash21(i + vec2(1.0, 1.0));
  return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

float fbm(vec2 p) {
  float value = 0.0;
  float amp = 0.5;
  mat2 rot = mat2(0.8, 0.6, -0.6, 0.8);
  for (int i = 0; i < 5; i++) {
    value += amp * noise(p);
    p = rot * p * 2.02 + vec2(13.7, 7.3);
    amp *= 0.5;
  }
  return value;
}

vec3 computeLightningEvent(float t) {
  float slot = floor(t / 4.2);
  float localT = mod(t, 4.2);
  float trigger = hash11(slot * 17.31 + 3.1);
  if (trigger < 0.45) {
    return vec3(0.0, slot, 0.0);
  }
  float onset = 0.35 + 1.8 * hash11(slot * 29.7 + 1.3);
  float flash1 = exp(-pow((localT - onset) * 16.0, 2.0));
  float flash2 = 0.82 * exp(-pow((localT - (onset + 0.16)) * 13.0, 2.0));
  float flash3 = 0.42 * exp(-pow((localT - (onset + 0.31)) * 10.0, 2.0));
  float pulse = clamp(flash1 + flash2 + flash3, 0.0, 1.0);
  float styleRnd = hash11(slot * 43.17 + 7.9);
  return vec3(pulse, slot, styleRnd);
}

vec2 boltGlow(float dist, float coreW, float haloScale, float mask) {
  float core = smoothstep(coreW, 0.0, dist) * mask;
  float halo = exp(-dist * haloScale) * mask * 0.52;
  return vec2(core, halo);
}

float rainLayer(vec2 uv, float aspect, float scale, float speed, float tilt, float t, float layerSeed) {
  vec2 p = vec2(uv.x * aspect + uv.y * tilt, uv.y);
  p *= vec2(scale, scale * 0.16);
  p.y += t * speed;
  p.x += layerSeed * 13.7;

  vec2 cell = floor(p);
  vec2 f = fract(p);

  float seed = hash21(cell + vec2(layerSeed * 7.3, layerSeed * 19.1));
  if (seed < 0.54) {
    return 0.0;
  }

  float xOffset = 0.14 + 0.72 * fract(seed * 19.37);
  float yOffset = fract(seed * 41.13);
  float dx = abs(f.x - xOffset);
  float streakWidth = 0.018 + 0.012 * fract(seed * 61.3);
  float xMask = smoothstep(streakWidth, 0.0, dx);

  float yRel = fract(f.y + yOffset);
  float streakLen = 0.35 + 0.42 * fract(seed * 23.17);
  float taper = smoothstep(0.0, 0.08, yRel) * smoothstep(streakLen, 0.08, yRel);
  float brightness = 0.45 + 0.55 * fract(seed * 73.1);

  return xMask * taper * brightness;
}

float glassDrops(vec2 uv, float aspect, float t) {
  vec2 grid = vec2(uv.x * aspect * 14.0, uv.y * 14.0);
  vec2 cell = floor(grid);
  vec2 f = fract(grid) - 0.5;

  float rnd = hash21(cell + vec2(4.2, 9.1));
  if (rnd < 0.74) {
    return 0.0;
  }

  float slide = fract(t * (0.035 + rnd * 0.05) + rnd * 13.0);
  vec2 dropPos = vec2(
    (fract(rnd * 27.1) - 0.5) * 0.6 + sin(t * 0.7 + rnd * 20.0) * 0.025,
    0.4 - slide * 0.8
  );

  vec2 d = f - dropPos;
  d.y *= 0.84;
  float dist = length(d);
  float radius = 0.028 + 0.024 * fract(rnd * 53.7);

  float body = smoothstep(radius, radius * 0.5, dist);
  float highlight = smoothstep(radius * 0.55, 0.0, length(d - vec2(-radius * 0.32, radius * 0.32)));
  float trail = smoothstep(radius * 0.35, 0.0, abs(d.x)) * smoothstep(0.0, 0.18, d.y) * smoothstep(0.28, 0.0, d.y);

  return clamp(body * 0.15 + highlight * 0.85 + trail * 0.1, 0.0, 1.0);
}

float snowLayer(vec2 uv, float aspect, float scale, float speed, float windDrift, float t, float layerIdx) {
  vec2 p = vec2(uv.x * aspect, uv.y) * scale;
  p.y += t * speed;
  p.x -= t * windDrift;

  vec2 cell = floor(p);
  vec2 f = fract(p) - 0.5;

  vec2 rnd = hash22(cell + vec2(layerIdx * 19.7, layerIdx * 7.3));
  if (rnd.x < 0.58) {
    return 0.0;
  }

  float sway = sin(t * (0.8 + rnd.y * 1.4) + rnd.x * 18.0) * 0.22;
  vec2 offset = vec2((rnd.x - 0.5) * 0.5 + sway, (rnd.y - 0.5) * 0.5);
  float dist = length(f - offset);
  float size = 0.032 + 0.034 * fract(rnd.x * 31.7);

  return smoothstep(size, size * 0.1, dist) * (0.45 + 0.55 * rnd.y);
}

vec4 blendOver(vec4 dst, vec3 srcRgb, float srcA) {
  float a = clamp(srcA, 0.0, 1.0);
  return vec4(srcRgb * a + dst.rgb * (1.0 - a), a + dst.a * (1.0 - a));
}

void main() {
  vec2 uv = v_uv;
  float aspect = max(u_resolution.x / max(u_resolution.y, 1.0), 0.5);
  float t = u_time;

  vec4 accum = vec4(0.0);

  // 1. Nighttime Stars & Shooting Stars
  if (u_stars > 0.01) {
    float skyFade = smoothstep(0.18, 0.85, uv.y);
    float starAccum = 0.0;
    vec3 starTint = vec3(0.9, 0.95, 1.0);

    for (int i = 0; i < 2; i++) {
      float fi = float(i);
      float density = 42.0 + fi * 38.0;
      vec2 grid = vec2(uv.x * aspect, uv.y) * density;
      vec2 cell = floor(grid);
      vec2 f = fract(grid) - 0.5;
      vec2 rnd = hash22(cell + vec2(fi * 71.0, fi * 29.0));

      if (rnd.x > 0.86) {
        vec2 pos = (rnd - 0.5) * 0.7;
        float dist = length(f - pos);
        float twinkle = 0.55 + 0.45 * sin(t * (1.5 + rnd.y * 3.0) + rnd.x * 40.0);
        float radius = 0.045 + 0.04 * fract(rnd.y * 17.0);
        float glow = smoothstep(radius * 2.2, 0.0, dist) * twinkle;
        starAccum += glow * (0.65 - fi * 0.2);
        starTint = mix(vec3(0.82, 0.9, 1.0), vec3(1.0, 0.93, 0.84), fract(rnd.x * 91.3));
      }
    }

    // Occasional meteor trail
    float meteorCycle = floor(t / 9.0);
    float meteorT = mod(t, 9.0);
    float meteorSeed = hash11(meteorCycle * 23.7);
    if (meteorSeed > 0.45 && meteorT < 1.1) {
      vec2 startPos = vec2(0.25 + 0.55 * meteorSeed, 0.82 + 0.1 * fract(meteorSeed * 13.0));
      vec2 dir = normalize(vec2(-0.85, -0.45));
      vec2 head = startPos + dir * meteorT * 0.65;
      vec2 rel = vec2((uv.x - head.x) * aspect, uv.y - head.y);
      float proj = dot(rel, -dir);
      float perp = length(rel + dir * proj);
      float trail = smoothstep(0.005, 0.0, perp) * smoothstep(0.0, 0.02, proj) * smoothstep(0.22, 0.0, proj);
      float fadeEnv = sin(clamp(meteorT / 1.1, 0.0, 1.0) * 3.14159);
      starAccum += trail * fadeEnv * 1.4;
    }

    float starAlpha = clamp(starAccum * skyFade * u_stars, 0.0, 0.75);
    accum = blendOver(accum, starTint, starAlpha);
  }

  // 2. Daytime Sun Glow & Crepuscular Rays
  if (u_sunGlow > 0.01) {
    vec2 sunPos = vec2(0.82, 0.85);
    vec2 delta = vec2((uv.x - sunPos.x) * aspect, uv.y - sunPos.y);
    float dist = length(delta);

    float corona = exp(-dist * 3.4) * 0.45 + exp(-dist * 10.0) * 0.32;
    float angle = atan(delta.y, delta.x);
    float rays = 0.5 + 0.5 * sin(angle * 7.0 + t * 0.18 + sin(angle * 3.0 - t * 0.12));
    float rayShaft = pow(rays, 2.2) * exp(-dist * 2.1) * 0.22;

    vec3 sunColor = mix(vec3(1.0, 0.86, 0.62), vec3(1.0, 0.97, 0.9), exp(-dist * 6.0));
    float sunAlpha = clamp((corona + rayShaft) * u_sunGlow, 0.0, 0.48);
    accum = blendOver(accum, sunColor, sunAlpha);
  }

  // 3. Volumetric FBM Clouds & Lightning Illumination
  vec3 lightningEvt = u_lightning > 0.01 ? computeLightningEvent(t) : vec3(0.0);
  float lightningPulse = lightningEvt.x * u_lightning;
  float lightningSlot = lightningEvt.y;
  float lightningStyle = lightningEvt.z;
  vec2 flashOrigin = vec2(
    0.18 + 0.64 * hash11(lightningSlot * 13.7 + 2.1),
    0.66 + 0.24 * hash11(lightningSlot * 31.3 + 5.7)
  );
  float flashGlowDist = length(vec2((uv.x - flashOrigin.x) * aspect, uv.y - flashOrigin.y));
  float radialFlash = exp(-flashGlowDist * 2.4);

  if (u_cloudDensity > 0.01) {
    vec2 cloudUv = vec2(uv.x * aspect * 1.45, uv.y * 2.1);
    float drift = t * (0.018 + u_wind * 0.045);
    vec2 warp = vec2(
      fbm(cloudUv * 0.75 + vec2(drift * 0.6, 0.0)),
      fbm(cloudUv * 0.75 + vec2(4.3 - drift * 0.35, 2.1))
    );
    float densityRaw = fbm(cloudUv + warp * 0.65 + vec2(drift, 0.0));
    float heightMask = smoothstep(0.08, 0.92, uv.y);
    float threshold = mix(0.68, 0.24, u_cloudDensity);
    float cloudShape = smoothstep(threshold, threshold + 0.32, densityRaw) * heightMask;

    // Directional rim lighting from top-right
    float rimSample = fbm(cloudUv + warp * 0.65 + vec2(drift - 0.06, 0.08));
    float rim = clamp((densityRaw - rimSample) * 3.2 + 0.5, 0.0, 1.0);

    vec3 dayCloudBright = vec3(0.97, 0.99, 1.0);
    vec3 dayCloudShadow = vec3(0.55, 0.63, 0.74);
    vec3 nightCloudBright = vec3(0.28, 0.34, 0.45);
    vec3 nightCloudShadow = vec3(0.08, 0.11, 0.18);

    vec3 brightCol = mix(nightCloudBright, dayCloudBright, u_isDay);
    vec3 shadowCol = mix(nightCloudShadow, dayCloudShadow, u_isDay);
    vec3 cloudBase = mix(shadowCol, brightCol, rim * (1.0 - u_cloudDarkness * 0.65));

    // Localized sheet lightning illuminating clouds from inside
    if (lightningPulse > 0.01) {
      float innerGlow = smoothstep(0.2, 0.85, densityRaw) * (0.35 + 0.95 * radialFlash);
      cloudBase += vec3(0.75, 0.86, 1.0) * lightningPulse * innerGlow;
    }

    float cloudAlpha = clamp(cloudShape * (0.18 + u_cloudDensity * 0.34), 0.0, 0.55);
    accum = blendOver(accum, cloudBase, cloudAlpha);
  }

  // 4. Multi-Style Thunderstorm Lightning
  if (lightningPulse > 0.08) {
    float coreAcc = 0.0;
    float haloAcc = 0.0;

    if (lightningStyle < 0.32) {
      // Style A: Cloud-interior sheet lightning burst (no bolt)
      haloAcc += radialFlash * 0.85;
    } else if (lightningStyle < 0.66) {
      // Style B: Forked cloud-to-ground bolt with 2 diagonal branches
      float boltX = flashOrigin.x;
      float lean = (hash11(lightningSlot * 7.1) - 0.5) * 0.14;
      float jag = (noise(vec2(uv.y * 14.0, lightningSlot * 5.0)) - 0.5) * 0.09
                + (noise(vec2(uv.y * 36.0, lightningSlot * 11.0)) - 0.5) * 0.032
                + (noise(vec2(uv.y * 80.0, lightningSlot * 19.0)) - 0.5) * 0.01;
      float mainX = boltX + (1.0 - uv.y) * lean + jag;
      float mainMask = smoothstep(0.06, 0.24, uv.y) * smoothstep(0.96, 0.72, uv.y);
      vec2 mainG = boltGlow(abs((uv.x - mainX) * aspect), 0.0042, 42.0, mainMask);
      coreAcc += mainG.x;
      haloAcc += mainG.y;

      float forkY1 = 0.64;
      float forkDir1 = hash11(lightningSlot * 21.3) > 0.5 ? 1.0 : -1.0;
      float forkX1 = mainX + max(0.0, forkY1 - uv.y) * 0.36 * forkDir1 + jag * 0.45;
      float forkMask1 = smoothstep(0.24, 0.36, uv.y) * smoothstep(forkY1 + 0.01, forkY1 - 0.03, uv.y);
      vec2 forkG1 = boltGlow(abs((uv.x - forkX1) * aspect), 0.0024, 58.0, forkMask1 * 0.72);
      coreAcc += forkG1.x;
      haloAcc += forkG1.y;

      float forkY2 = 0.48;
      float forkX2 = mainX - max(0.0, forkY2 - uv.y) * 0.3 * forkDir1 + jag * 0.35;
      float forkMask2 = smoothstep(0.16, 0.28, uv.y) * smoothstep(forkY2 + 0.01, forkY2 - 0.03, uv.y);
      vec2 forkG2 = boltGlow(abs((uv.x - forkX2) * aspect), 0.002, 62.0, forkMask2 * 0.6);
      coreAcc += forkG2.x;
      haloAcc += forkG2.y;
    } else if (lightningStyle < 0.88) {
      // Style C: Horizontal cloud-to-cloud spider lightning across upper sky
      float spanDir = hash11(lightningSlot * 15.9) > 0.5 ? 1.0 : -1.0;
      float arcY = flashOrigin.y - (uv.x - flashOrigin.x) * spanDir * 0.16
                 + (noise(vec2(uv.x * 12.0, lightningSlot * 8.3)) - 0.5) * 0.09
                 + (noise(vec2(uv.x * 34.0, lightningSlot * 17.7)) - 0.5) * 0.025;
      float xMask = smoothstep(0.08, 0.24, uv.x) * smoothstep(0.92, 0.74, uv.x);
      vec2 spiderG = boltGlow(abs(uv.y - arcY), 0.0032, 48.0, xMask * 0.9);
      coreAcc += spiderG.x;
      haloAcc += spiderG.y + radialFlash * 0.4;

      float tendrilY = arcY - max(0.0, (uv.x - flashOrigin.x) * spanDir) * 0.22;
      float tendrilMask = smoothstep(flashOrigin.x - 0.02, flashOrigin.x + 0.05, uv.x) * xMask;
      vec2 tendrilG = boltGlow(abs(uv.y - tendrilY), 0.0018, 65.0, tendrilMask * 0.55);
      coreAcc += tendrilG.x;
      haloAcc += tendrilG.y;
    } else {
      // Style D: Twin-fork double strike
      for (int b = 0; b < 2; b++) {
        float fb = float(b);
        float bx = clamp(flashOrigin.x + (fb - 0.5) * 0.26, 0.14, 0.86);
        float bJag = (noise(vec2(uv.y * 15.0, lightningSlot * 6.0 + fb * 9.0)) - 0.5) * 0.08
                   + (noise(vec2(uv.y * 40.0, lightningSlot * 13.0 + fb * 15.0)) - 0.5) * 0.025;
        float bMask = smoothstep(0.1, 0.28, uv.y) * smoothstep(0.95, 0.7, uv.y);
        vec2 bg = boltGlow(abs((uv.x - bx - bJag) * aspect), 0.0038, 40.0, bMask * (1.0 - fb * 0.22));
        coreAcc += bg.x;
        haloAcc += bg.y;
      }
      haloAcc += radialFlash * 0.45;
    }

    vec3 boltRgb = mix(vec3(0.64, 0.78, 1.0), vec3(0.97, 0.99, 1.0), clamp(coreAcc, 0.0, 1.0));
    float boltAlpha = clamp((coreAcc + haloAcc) * lightningPulse * 0.85, 0.0, 0.82);
    accum = blendOver(accum, boltRgb, boltAlpha);
  }

  // 5. Realistic Multi-Layer Wind-Tilted Rain, Mist & Glass Droplets
  if (u_rain > 0.01) {
    float tilt = 0.08 + u_wind * 0.26;
    float rFar = rainLayer(uv, aspect, 68.0, 1.45, tilt * 0.9, t, 1.0) * 0.22;
    float rMidFar = rainLayer(uv + vec2(0.19, 0.31), aspect, 44.0, 2.05, tilt, t, 2.0) * 0.36;
    float rMidNear = rainLayer(uv + vec2(0.47, 0.67), aspect, 28.0, 2.75, tilt * 1.08, t, 3.0) * 0.52;
    float rNear = rainLayer(uv + vec2(0.73, 0.17), aspect, 17.0, 3.45, tilt * 1.16, t, 4.0) * 0.72;
    float drops = glassDrops(uv, aspect, t) * 0.38;

    float rainTotal = (rFar + rMidFar + rMidNear + rNear + drops) * u_rain;
    vec3 rainCol = mix(vec3(0.75, 0.84, 0.96), vec3(0.93, 0.97, 1.0), u_isDay);
    float rainAlpha = clamp(rainTotal * 0.78, 0.0, 0.7);
    accum = blendOver(accum, rainCol, rainAlpha);

    // Subtle wind-driven rain mist veil
    float mistDrift = t * (0.04 + u_wind * 0.08);
    float rainMist = smoothstep(0.35, 0.85, fbm(vec2(uv.x * aspect * 1.6 + mistDrift, uv.y * 2.2)));
    float mistAlpha = clamp(rainMist * u_rain * 0.14, 0.0, 0.16);
    accum = blendOver(accum, vec3(0.78, 0.86, 0.94), mistAlpha);
  }

  // 6. Depth-of-Field Snowflakes
  if (u_snow > 0.01) {
    float windDrift = 0.08 + u_wind * 0.35;
    float s1 = snowLayer(uv, aspect, 34.0, 0.22, windDrift * 0.6, t, 1.0) * 0.38;
    float s2 = snowLayer(uv, aspect, 24.0, 0.34, windDrift * 0.85, t, 2.0) * 0.58;
    float s3 = snowLayer(uv, aspect, 16.0, 0.46, windDrift * 1.1, t, 3.0) * 0.78;
    float s4 = snowLayer(uv, aspect, 11.0, 0.58, windDrift * 1.3, t, 4.0) * 0.95;

    float snowTotal = (s1 + s2 + s3 + s4) * u_snow;
    vec3 snowCol = vec3(1.0, 1.0, 1.0);
    float snowAlpha = clamp(snowTotal * 0.72, 0.0, 0.75);
    accum = blendOver(accum, snowCol, snowAlpha);
  }

  // 7. Hail Pellets
  if (u_hail > 0.01) {
    float tilt = 0.06 + u_wind * 0.16;
    float h1 = rainLayer(uv + vec2(0.19, 0.41), aspect, 20.0, 3.6, tilt, t, 8.0) * 0.75;
    float h2 = snowLayer(uv, aspect, 14.0, 1.65, u_wind * 0.45, t, 5.0) * 0.85;
    float hailTotal = (h1 + h2) * u_hail;
    float hailAlpha = clamp(hailTotal * 0.7, 0.0, 0.68);
    accum = blendOver(accum, vec3(0.9, 0.96, 1.0), hailAlpha);
  }

  // 8. Fog, Haze & Sand-Dust
  if (u_fog > 0.01 || u_dust > 0.01) {
    float fogSpeed = t * (0.012 + u_wind * 0.03);
    vec2 fogUv = vec2(uv.x * aspect * 1.2 + fogSpeed, uv.y * 1.8);
    float mist1 = fbm(fogUv);
    float mist2 = fbm(fogUv * 1.7 - vec2(fogSpeed * 0.6, 1.3));
    float mistLayer = smoothstep(0.28, 0.82, mist1 * 0.6 + mist2 * 0.4);
    float verticalEnv = smoothstep(1.0, 0.15, uv.y) * 0.85 + 0.15;

    if (u_fog > 0.01) {
      vec3 fogCol = mix(vec3(0.32, 0.38, 0.46), vec3(0.86, 0.9, 0.94), u_isDay);
      float fogAlpha = clamp(mistLayer * verticalEnv * u_fog * 0.45, 0.0, 0.48);
      accum = blendOver(accum, fogCol, fogAlpha);
    }

    if (u_dust > 0.01) {
      float grains = snowLayer(uv, aspect, 28.0, -0.05, u_wind * 1.4, t, 7.0) * 0.4;
      vec3 dustCol = mix(vec3(0.45, 0.33, 0.2), vec3(0.82, 0.64, 0.42), u_isDay);
      float dustAlpha = clamp((mistLayer * 0.45 + grains * 0.35) * u_dust, 0.0, 0.52);
      accum = blendOver(accum, dustCol, dustAlpha);
    }
  }

  gl_FragColor = clamp(accum, 0.0, 1.0);
}
`;

function compileShader(
  gl: WebGLRenderingContext,
  type: number,
  source: string,
): WebGLShader | null {
  const shader = gl.createShader(type);
  if (!shader) return null;
  gl.shaderSource(shader, source);
  gl.compileShader(shader);
  if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) {
    gl.deleteShader(shader);
    return null;
  }
  return shader;
}

function lerp(a: number, b: number, t: number): number {
  return a + (b - a) * t;
}

export function WeatherEffectsCanvas(props: WeatherEffectsCanvasProps) {
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const targetParamsRef = useRef<WeatherEffectParams>(
    resolveWeatherEffectParams(props),
  );

  targetParamsRef.current = resolveWeatherEffectParams(props);

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;

    const gl = canvas.getContext("webgl", {
      alpha: true,
      antialias: false,
      depth: false,
      stencil: false,
      premultipliedAlpha: true,
      powerPreference: "low-power",
    });
    if (!gl) return;

    const vertShader = compileShader(gl, gl.VERTEX_SHADER, VERTEX_SHADER_SOURCE);
    const fragShader = compileShader(
      gl,
      gl.FRAGMENT_SHADER,
      FRAGMENT_SHADER_SOURCE,
    );
    if (!vertShader || !fragShader) {
      if (vertShader) gl.deleteShader(vertShader);
      if (fragShader) gl.deleteShader(fragShader);
      return;
    }

    const program = gl.createProgram();
    if (!program) {
      gl.deleteShader(vertShader);
      gl.deleteShader(fragShader);
      return;
    }

    gl.attachShader(program, vertShader);
    gl.attachShader(program, fragShader);
    gl.linkProgram(program);

    if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
      gl.deleteProgram(program);
      gl.deleteShader(vertShader);
      gl.deleteShader(fragShader);
      return;
    }

    const buffer = gl.createBuffer();
    if (!buffer) {
      gl.deleteProgram(program);
      gl.deleteShader(vertShader);
      gl.deleteShader(fragShader);
      return;
    }

    gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
    gl.bufferData(
      gl.ARRAY_BUFFER,
      new Float32Array([-1, -1, 1, -1, -1, 1, -1, 1, 1, -1, 1, 1]),
      gl.STATIC_DRAW,
    );

    const posLoc = gl.getAttribLocation(program, "a_position");
    const uniforms = {
      resolution: gl.getUniformLocation(program, "u_resolution"),
      time: gl.getUniformLocation(program, "u_time"),
      isDay: gl.getUniformLocation(program, "u_isDay"),
      sunGlow: gl.getUniformLocation(program, "u_sunGlow"),
      stars: gl.getUniformLocation(program, "u_stars"),
      cloudDensity: gl.getUniformLocation(program, "u_cloudDensity"),
      cloudDarkness: gl.getUniformLocation(program, "u_cloudDarkness"),
      rain: gl.getUniformLocation(program, "u_rain"),
      snow: gl.getUniformLocation(program, "u_snow"),
      hail: gl.getUniformLocation(program, "u_hail"),
      lightning: gl.getUniformLocation(program, "u_lightning"),
      fog: gl.getUniformLocation(program, "u_fog"),
      dust: gl.getUniformLocation(program, "u_dust"),
      wind: gl.getUniformLocation(program, "u_wind"),
    };

    const currentParams: WeatherEffectParams = { ...targetParamsRef.current };

    const updateSize = () => {
      const dpr = Math.min(window.devicePixelRatio || 1, 1.5);
      const width = Math.max(1, Math.floor(canvas.clientWidth * dpr));
      const height = Math.max(1, Math.floor(canvas.clientHeight * dpr));
      if (canvas.width !== width || canvas.height !== height) {
        canvas.width = width;
        canvas.height = height;
      }
      gl.viewport(0, 0, canvas.width, canvas.height);
    };

    updateSize();

    let resizeObserver: ResizeObserver | null = null;
    if (typeof ResizeObserver !== "undefined") {
      resizeObserver = new ResizeObserver(updateSize);
      resizeObserver.observe(canvas);
    } else {
      window.addEventListener("resize", updateSize);
    }

    const reducedMotionQuery = window.matchMedia(
      "(prefers-reduced-motion: reduce)",
    );

    let rafId: number | null = null;
    let lastTimestamp = performance.now();
    let elapsedSeconds = 0;

    const renderFrame = (dt: number) => {
      const target = targetParamsRef.current;
      const blend = Math.min(1, dt * 3.0);

      currentParams.isDay = lerp(currentParams.isDay, target.isDay, blend);
      currentParams.sunGlow = lerp(currentParams.sunGlow, target.sunGlow, blend);
      currentParams.stars = lerp(currentParams.stars, target.stars, blend);
      currentParams.cloudDensity = lerp(
        currentParams.cloudDensity,
        target.cloudDensity,
        blend,
      );
      currentParams.cloudDarkness = lerp(
        currentParams.cloudDarkness,
        target.cloudDarkness,
        blend,
      );
      currentParams.rainIntensity = lerp(
        currentParams.rainIntensity,
        target.rainIntensity,
        blend,
      );
      currentParams.snowIntensity = lerp(
        currentParams.snowIntensity,
        target.snowIntensity,
        blend,
      );
      currentParams.hailIntensity = lerp(
        currentParams.hailIntensity,
        target.hailIntensity,
        blend,
      );
      currentParams.lightningIntensity = lerp(
        currentParams.lightningIntensity,
        target.lightningIntensity,
        blend,
      );
      currentParams.fogIntensity = lerp(
        currentParams.fogIntensity,
        target.fogIntensity,
        blend,
      );
      currentParams.dustIntensity = lerp(
        currentParams.dustIntensity,
        target.dustIntensity,
        blend,
      );
      currentParams.windFactor = lerp(
        currentParams.windFactor,
        target.windFactor,
        blend,
      );

      gl.clearColor(0, 0, 0, 0);
      gl.clear(gl.COLOR_BUFFER_BIT);
      gl.useProgram(program);

      gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
      gl.enableVertexAttribArray(posLoc);
      gl.vertexAttribPointer(posLoc, 2, gl.FLOAT, false, 0, 0);

      gl.uniform2f(uniforms.resolution, canvas.width, canvas.height);
      gl.uniform1f(uniforms.time, elapsedSeconds);
      gl.uniform1f(uniforms.isDay, currentParams.isDay);
      gl.uniform1f(uniforms.sunGlow, currentParams.sunGlow);
      gl.uniform1f(uniforms.stars, currentParams.stars);
      gl.uniform1f(uniforms.cloudDensity, currentParams.cloudDensity);
      gl.uniform1f(uniforms.cloudDarkness, currentParams.cloudDarkness);
      gl.uniform1f(uniforms.rain, currentParams.rainIntensity);
      gl.uniform1f(uniforms.snow, currentParams.snowIntensity);
      gl.uniform1f(uniforms.hail, currentParams.hailIntensity);
      gl.uniform1f(uniforms.lightning, currentParams.lightningIntensity);
      gl.uniform1f(uniforms.fog, currentParams.fogIntensity);
      gl.uniform1f(uniforms.dust, currentParams.dustIntensity);
      gl.uniform1f(uniforms.wind, currentParams.windFactor);

      gl.drawArrays(gl.TRIANGLES, 0, 6);
    };

    const tick = (now: number) => {
      const dt = Math.min(0.05, Math.max(0, (now - lastTimestamp) / 1000));
      lastTimestamp = now;
      elapsedSeconds += dt;
      renderFrame(dt);
      if (!reducedMotionQuery.matches && !document.hidden) {
        rafId = window.requestAnimationFrame(tick);
      } else {
        rafId = null;
      }
    };

    const startLoop = () => {
      if (reducedMotionQuery.matches) {
        renderFrame(0.016);
        return;
      }
      if (!document.hidden && rafId === null) {
        lastTimestamp = performance.now();
        rafId = window.requestAnimationFrame(tick);
      }
    };

    const handleVisibilityChange = () => {
      if (document.hidden) {
        if (rafId !== null) {
          window.cancelAnimationFrame(rafId);
          rafId = null;
        }
      } else {
        startLoop();
      }
    };

    document.addEventListener("visibilitychange", handleVisibilityChange);
    startLoop();

    return () => {
      if (rafId !== null) {
        window.cancelAnimationFrame(rafId);
      }
      document.removeEventListener("visibilitychange", handleVisibilityChange);
      if (resizeObserver) {
        resizeObserver.disconnect();
      } else {
        window.removeEventListener("resize", updateSize);
      }
      gl.deleteBuffer(buffer);
      gl.deleteProgram(program);
      gl.deleteShader(vertShader);
      gl.deleteShader(fragShader);
    };
  }, []);

  const SHADER_VERSION = 3;

  return (
    <canvas
      key={SHADER_VERSION}
      ref={canvasRef}
      className="pointer-events-none absolute inset-0 h-full w-full"
      aria-hidden="true"
    />
  );
}
