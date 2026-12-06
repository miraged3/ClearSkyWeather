import { useCallback, useEffect, useRef, useState } from "react";
import lottie, { type AnimationItem } from "lottie-web/build/player/lottie_light";
import type { WeatherCondition } from "../types/weather";
import { getWeatherIconPath, getWeatherLottiePath } from "../utils/formatters";

interface WeatherLottieIconProps {
  condition: WeatherCondition;
  isDay: boolean;
  label: string;
  playTrigger?: string | number;
  className?: string;
}

const FULL_SPEED_DURATION_MS = 1000;
const EASE_OUT_DURATION_MS = 800;

export function WeatherLottieIcon({
  condition,
  isDay,
  label,
  playTrigger,
  className = "h-28 w-28 md:h-44 md:w-44",
}: WeatherLottieIconProps) {
  const containerRef = useRef<HTMLDivElement>(null);
  const animRef = useRef<AnimationItem | null>(null);
  const rafRef = useRef<number | null>(null);
  const lastTriggerRef = useRef<string | number | undefined>(playTrigger);
  const [lottieReady, setLottieReady] = useState(false);

  const lottiePath = getWeatherLottiePath(condition, isDay);
  const svgPath = getWeatherIconPath(condition, isDay);

  const cancelPendingEase = useCallback(() => {
    if (rafRef.current !== null) {
      window.cancelAnimationFrame(rafRef.current);
      rafRef.current = null;
    }
  }, []);

  const startPlayback = useCallback(
    (anim: AnimationItem) => {
      cancelPendingEase();

      if (
        typeof window !== "undefined" &&
        window.matchMedia("(prefers-reduced-motion: reduce)").matches
      ) {
        anim.goToAndStop(0, true);
        return;
      }

      anim.setSpeed(1);
      anim.goToAndPlay(0, true);

      const startTime = performance.now();
      const step = (now: number) => {
        const elapsed = now - startTime;
        if (elapsed < FULL_SPEED_DURATION_MS) {
          rafRef.current = window.requestAnimationFrame(step);
          return;
        }

        const easeElapsed = elapsed - FULL_SPEED_DURATION_MS;
        if (easeElapsed >= EASE_OUT_DURATION_MS) {
          anim.setSpeed(0);
          anim.pause();
          rafRef.current = null;
          return;
        }

        const progress = easeElapsed / EASE_OUT_DURATION_MS;
        const speed = Math.pow(1 - progress, 3);
        anim.setSpeed(speed);
        rafRef.current = window.requestAnimationFrame(step);
      };

      rafRef.current = window.requestAnimationFrame(step);
    },
    [cancelPendingEase],
  );

  useEffect(() => {
    const container = containerRef.current;
    if (!container) return;

    setLottieReady(false);
    const anim = lottie.loadAnimation({
      container,
      renderer: "svg",
      loop: true,
      autoplay: false,
      path: lottiePath,
    });
    animRef.current = anim;
    lastTriggerRef.current = playTrigger;

    const onReady = () => {
      setLottieReady(true);
      startPlayback(anim);
    };
    anim.addEventListener("DOMLoaded", onReady);

    return () => {
      cancelPendingEase();
      anim.removeEventListener("DOMLoaded", onReady);
      anim.destroy();
      if (animRef.current === anim) {
        animRef.current = null;
      }
    };
  }, [lottiePath, startPlayback, cancelPendingEase]);

  useEffect(() => {
    if (playTrigger === lastTriggerRef.current) return;
    lastTriggerRef.current = playTrigger;

    const anim = animRef.current;
    if (anim && lottieReady) {
      startPlayback(anim);
    }
  }, [playTrigger, lottieReady, startPlayback]);

  return (
    <div className={`relative select-none ${className}`} aria-label={label}>
      {!lottieReady && (
        <img
          src={svgPath}
          alt={label}
          className="h-full w-full object-contain"
        />
      )}
      <div
        ref={containerRef}
        className={`h-full w-full transition-opacity duration-200 ${
          lottieReady ? "opacity-100" : "opacity-0"
        }`}
      />
    </div>
  );
}
