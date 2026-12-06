import { useEffect, useState } from "react";
import type { AppTheme, WeatherCondition } from "../types/weather";
import { WeatherEffectsCanvas } from "./WeatherEffectsCanvas";

interface BackgroundLayerProps {
  imageUrl: string;
  theme?: AppTheme;
  condition?: WeatherCondition;
  isDay?: boolean;
  windSpeedKmh?: number;
  precipitationMm?: number;
  cloudCoverPercent?: number;
  animationsEnabled?: boolean;
  onContrastChange?: (isLightText: boolean) => void;
}

export function BackgroundLayer({
  imageUrl,
  theme = "system",
  condition,
  isDay = true,
  windSpeedKmh,
  precipitationMm,
  cloudCoverPercent,
  animationsEnabled = true,
  onContrastChange,
}: BackgroundLayerProps) {
  const [activeUrl, setActiveUrl] = useState(imageUrl);
  const [incomingUrl, setIncomingUrl] = useState<string | null>(null);
  const [imageIsLightText, setImageIsLightText] = useState(true);

  useEffect(() => {
    if (imageUrl === activeUrl) return;
    setIncomingUrl(imageUrl);
    const timer = window.setTimeout(() => {
      setActiveUrl(imageUrl);
      setIncomingUrl(null);
    }, 650);
    return () => window.clearTimeout(timer);
  }, [imageUrl, activeUrl]);

  useEffect(() => {
    let cancelled = false;
    const img = new Image();
    img.crossOrigin = "anonymous";
    img.onload = () => {
      if (cancelled) return;
      try {
        const canvas = document.createElement("canvas");
        canvas.width = 32;
        canvas.height = 32;
        const ctx = canvas.getContext("2d");
        if (!ctx) return;
        ctx.drawImage(img, 0, 0, 32, 32);
        const { data } = ctx.getImageData(0, 0, 32, 32);
        let sum = 0;
        for (let i = 0; i < data.length; i += 4) {
          sum +=
            0.2126 * (data[i] / 255) +
            0.7152 * (data[i + 1] / 255) +
            0.0722 * (data[i + 2] / 255);
        }
        const avg = sum / (data.length / 4);
        setImageIsLightText(avg <= 0.78);
      } catch {
        setImageIsLightText(true);
      }
    };
    img.src = imageUrl;
    return () => {
      cancelled = true;
    };
  }, [imageUrl]);

  const isLightText =
    theme === "dark" ? true : theme === "light" ? false : imageIsLightText;

  useEffect(() => {
    onContrastChange?.(isLightText);
  }, [isLightText, onContrastChange]);

  const isAnimatedStorm = animationsEnabled && condition === "thunderstorm";

  const scrimClass =
    theme === "dark"
      ? imageIsLightText
        ? "bg-black/24"
        : "bg-slate-950/42"
      : theme === "light"
        ? imageIsLightText
          ? "bg-white/35"
          : "bg-white/15"
        : isLightText
          ? "bg-black/22"
          : "bg-white/15";

  return (
    <div className="pointer-events-none fixed inset-0 z-0 overflow-hidden bg-slate-950">
      <div
        className={`animate-bg-drift absolute inset-0 transition-[filter] duration-500 ${
          isAnimatedStorm ? "brightness-[0.52] contrast-110" : ""
        }`}
      >
        <img
          src={activeUrl}
          alt=""
          className="h-full w-full object-cover"
        />
        {incomingUrl && (
          <img
            src={incomingUrl}
            alt=""
            className="animate-bg-crossfade absolute inset-0 h-full w-full object-cover"
          />
        )}
      </div>
      {animationsEnabled && condition && (
        <WeatherEffectsCanvas
          condition={condition}
          isDay={isDay}
          windSpeedKmh={windSpeedKmh}
          precipitationMm={precipitationMm}
          cloudCoverPercent={cloudCoverPercent}
        />
      )}
      <div
        className={`absolute inset-0 transition-colors duration-500 ${scrimClass}`}
      />
    </div>
  );
}
