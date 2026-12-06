import { useEffect, useMemo, useRef, useState } from "react";
import { createPortal } from "react-dom";
import {
  Crosshair,
  Loader2,
  Minus,
  Pause,
  Play,
  Plus,
  X,
} from "lucide-react";
import type { WeatherLocation } from "../types/weather";
import { t } from "../i18n/strings";

interface RadarFrame {
  time: number;
  path: string;
}

interface RadarMapModalProps {
  location: WeatherLocation;
  isZh: boolean;
  onClose: () => void;
}

const TILE_SIZE = 256;
const MIN_ZOOM = 3;
const MAX_ZOOM = 10;

function lonToTileX(lon: number, zoom: number): number {
  return ((lon + 180) / 360) * Math.pow(2, zoom);
}

function latToTileY(lat: number, zoom: number): number {
  const clampedLat = Math.max(-85.0511, Math.min(85.0511, lat));
  const rad = (clampedLat * Math.PI) / 180;
  return (
    ((1 - Math.log(Math.tan(rad) + 1 / Math.cos(rad)) / Math.PI) / 2) *
    Math.pow(2, zoom)
  );
}

export function RadarMapModal({
  location,
  isZh,
  onClose,
}: RadarMapModalProps) {
  const viewportRef = useRef<HTMLDivElement>(null);
  const dragRef = useRef<{ x: number; y: number; px: number; py: number } | null>(
    null,
  );

  const [zoom, setZoom] = useState(6);
  const [pan, setPan] = useState({ x: 0, y: 0 });
  const [viewportSize, setViewportSize] = useState({ w: 680, h: 380 });
  const [host, setHost] = useState("https://tilecache.rainviewer.com");
  const [frames, setFrames] = useState<RadarFrame[]>([]);
  const [frameIndex, setFrameIndex] = useState(0);
  const [isPlaying, setIsPlaying] = useState(false);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState(false);
  const [opacity, setOpacity] = useState(0.75);

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") onClose();
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [onClose]);

  useEffect(() => {
    const el = viewportRef.current;
    if (!el) return;
    const updateSize = () => {
      setViewportSize({
        w: el.clientWidth || 680,
        h: el.clientHeight || 380,
      });
    };
    updateSize();
    const ro = new ResizeObserver(updateSize);
    ro.observe(el);
    return () => ro.disconnect();
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setLoadError(false);

    fetch("https://api.rainviewer.com/public/weather-maps.json", {
      signal: controller.signal,
    })
      .then((res) => {
        if (!res.ok) throw new Error(`HTTP ${res.status}`);
        return res.json() as Promise<{
          host?: string;
          radar?: {
            past?: RadarFrame[];
            nowcast?: RadarFrame[];
          };
        }>;
      })
      .then((data) => {
        if (data.host) setHost(data.host);
        const past = data.radar?.past ?? [];
        const nowcast = data.radar?.nowcast ?? [];
        const combined = [...past.slice(-8), ...nowcast.slice(0, 4)];
        setFrames(combined);
        setFrameIndex(Math.max(0, past.slice(-8).length - 1));
      })
      .catch((err) => {
        if ((err as Error).name !== "AbortError") {
          setLoadError(true);
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      });

    return () => controller.abort();
  }, []);

  useEffect(() => {
    if (!isPlaying || frames.length <= 1) return;
    const timer = window.setInterval(() => {
      setFrameIndex((i) => (i + 1) % frames.length);
    }, 700);
    return () => window.clearInterval(timer);
  }, [isPlaying, frames.length]);

  const currentFrame = frames[frameIndex];

  const tiles = useMemo(() => {
    const baseTileX = lonToTileX(location.longitude, zoom);
    const baseTileY = latToTileY(location.latitude, zoom);
    const centerTileX = baseTileX - pan.x / TILE_SIZE;
    const centerTileY = baseTileY - pan.y / TILE_SIZE;

    const halfCols = viewportSize.w / (2 * TILE_SIZE);
    const halfRows = viewportSize.h / (2 * TILE_SIZE);
    const minX = Math.floor(centerTileX - halfCols);
    const maxX = Math.floor(centerTileX + halfCols);
    const minY = Math.floor(centerTileY - halfRows);
    const maxY = Math.floor(centerTileY + halfRows);

    const n = Math.pow(2, zoom);
    const list: Array<{
      key: string;
      wx: number;
      ty: number;
      left: number;
      top: number;
    }> = [];

    for (let tx = minX; tx <= maxX; tx++) {
      for (let ty = minY; ty <= maxY; ty++) {
        if (ty < 0 || ty >= n) continue;
        const wx = ((tx % n) + n) % n;
        list.push({
          key: `${zoom}:${tx}:${ty}`,
          wx,
          ty,
          left: (tx - centerTileX) * TILE_SIZE + viewportSize.w / 2,
          top: (ty - centerTileY) * TILE_SIZE + viewportSize.h / 2,
        });
      }
    }

    const pinLeft = (baseTileX - centerTileX) * TILE_SIZE + viewportSize.w / 2;
    const pinTop = (baseTileY - centerTileY) * TILE_SIZE + viewportSize.h / 2;

    return { list, pinLeft, pinTop };
  }, [location.latitude, location.longitude, zoom, pan, viewportSize]);

  const frameTimeLabel = currentFrame
    ? new Date(currentFrame.time * 1000).toLocaleTimeString(
        isZh ? "zh-CN" : "en-US",
        { hour: "2-digit", minute: "2-digit", hour12: false },
      )
    : "--:--";

  return createPortal(
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/75 p-4 backdrop-blur-sm">
      <div className="animate-modal-in w-full max-w-3xl rounded-2xl border border-white/15 bg-slate-900/95 p-5 text-white shadow-2xl backdrop-blur-xl">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2 className="text-lg font-semibold">
              {t(
                isZh,
                `${location.displayName} · 降水雷达`,
                `${location.displayName} · Precipitation Radar`,
              )}
            </h2>
            <p className="mt-0.5 text-xs text-white/65">
              {t(
                isZh,
                "拖动地图平移，点击播放查看雷达回波演变",
                "Drag to pan and play frames to inspect precipitation movement",
              )}
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="rounded-lg p-1.5 text-white/70 transition-colors hover:bg-white/10 hover:text-white"
            aria-label={t(isZh, "关闭", "Close")}
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        {/* Map Viewport */}
        <div
          ref={viewportRef}
          onPointerDown={(e) => {
            e.currentTarget.setPointerCapture(e.pointerId);
            dragRef.current = {
              x: e.clientX,
              y: e.clientY,
              px: pan.x,
              py: pan.y,
            };
          }}
          onPointerMove={(e) => {
            if (!dragRef.current) return;
            setPan({
              x: dragRef.current.px + (e.clientX - dragRef.current.x),
              y: dragRef.current.py + (e.clientY - dragRef.current.y),
            });
          }}
          onPointerUp={() => {
            dragRef.current = null;
          }}
          className="relative mt-4 h-[340px] w-full cursor-grab overflow-hidden rounded-xl border border-white/15 bg-slate-950 select-none active:cursor-grabbing sm:h-[390px]"
        >
          {/* Base Map Tiles (OpenStreetMap) */}
          {tiles.list.map((tile) => (
            <img
              key={`osm:${tile.key}`}
              src={`https://tile.openstreetmap.org/${zoom}/${tile.wx}/${tile.ty}.png`}
              alt=""
              draggable={false}
              style={{
                left: `${tile.left}px`,
                top: `${tile.top}px`,
                width: `${TILE_SIZE}px`,
                height: `${TILE_SIZE}px`,
              }}
              className="pointer-events-none absolute max-w-none brightness-[0.82] contrast-[1.05]"
            />
          ))}

          {/* Radar Overlay Tiles (RainViewer) */}
          {currentFrame &&
            tiles.list.map((tile) => (
              <img
                key={`rv:${currentFrame.time}:${tile.key}`}
                src={`${host}${currentFrame.path}/${TILE_SIZE}/${zoom}/${tile.wx}/${tile.ty}/2/1_1.png`}
                alt=""
                draggable={false}
                style={{
                  left: `${tile.left}px`,
                  top: `${tile.top}px`,
                  width: `${TILE_SIZE}px`,
                  height: `${TILE_SIZE}px`,
                  opacity,
                }}
                className="pointer-events-none absolute max-w-none"
              />
            ))}

          {/* Target Location Marker */}
          <div
            style={{
              left: `${tiles.pinLeft}px`,
              top: `${tiles.pinTop}px`,
            }}
            className="pointer-events-none absolute -translate-x-1/2 -translate-y-1/2"
          >
            <span className="flex h-5 w-5 items-center justify-center rounded-full bg-sky-400/35">
              <span className="h-2.5 w-2.5 rounded-full border-2 border-white bg-sky-500 shadow" />
            </span>
          </div>

          {/* Map Zoom & Recenter Controls */}
          <div
            onPointerDown={(e) => e.stopPropagation()}
            className="absolute top-3 right-3 flex flex-col gap-1.5"
          >
            <button
              type="button"
              disabled={zoom >= MAX_ZOOM}
              onClick={() => {
                setZoom((z) => Math.min(MAX_ZOOM, z + 1));
                setPan((p) => ({ x: p.x * 2, y: p.y * 2 }));
              }}
              className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/15 bg-slate-950/80 text-white transition-colors hover:bg-slate-900 disabled:opacity-40"
              aria-label={t(isZh, "放大", "Zoom in")}
            >
              <Plus className="h-4 w-4" />
            </button>
            <button
              type="button"
              disabled={zoom <= MIN_ZOOM}
              onClick={() => {
                setZoom((z) => Math.max(MIN_ZOOM, z - 1));
                setPan((p) => ({ x: p.x / 2, y: p.y / 2 }));
              }}
              className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/15 bg-slate-950/80 text-white transition-colors hover:bg-slate-900 disabled:opacity-40"
              aria-label={t(isZh, "缩小", "Zoom out")}
            >
              <Minus className="h-4 w-4" />
            </button>
            <button
              type="button"
              onClick={() => setPan({ x: 0, y: 0 })}
              className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/15 bg-slate-950/80 text-white transition-colors hover:bg-slate-900"
              aria-label={t(isZh, "回到城市中心", "Recenter")}
              title={t(isZh, "回到城市中心", "Recenter")}
            >
              <Crosshair className="h-3.5 w-3.5" />
            </button>
          </div>

          {loading && (
            <div className="absolute inset-0 flex items-center justify-center bg-slate-950/50">
              <div className="flex items-center gap-2 rounded-xl bg-slate-900/90 px-4 py-2 text-xs">
                <Loader2 className="h-4 w-4 animate-spin" />
                <span>{t(isZh, "正在加载雷达图…", "Loading radar…")}</span>
              </div>
            </div>
          )}

          {loadError && !loading && (
            <div className="absolute inset-x-4 bottom-4 rounded-xl border border-amber-400/35 bg-amber-500/20 px-3 py-2 text-xs text-amber-100">
              {t(
                isZh,
                "暂时无法加载 RainViewer 雷达数据，请稍后重试。",
                "Radar data could not be loaded right now.",
              )}
            </div>
          )}
        </div>

        {/* Timeline & Opacity Controls */}
        <div className="mt-4 flex flex-wrap items-center justify-between gap-4">
          <div className="flex min-w-[220px] flex-1 items-center gap-3">
            <button
              type="button"
              disabled={frames.length <= 1}
              onClick={() => setIsPlaying((v) => !v)}
              className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-sky-500 text-white transition-colors hover:bg-sky-400 disabled:opacity-40"
              aria-label={
                isPlaying
                  ? t(isZh, "暂停", "Pause")
                  : t(isZh, "播放", "Play")
              }
            >
              {isPlaying ? (
                <Pause className="h-3.5 w-3.5" />
              ) : (
                <Play className="h-3.5 w-3.5" />
              )}
            </button>

            <input
              type="range"
              min={0}
              max={Math.max(0, frames.length - 1)}
              value={frameIndex}
              disabled={frames.length <= 1}
              onChange={(e) => {
                setIsPlaying(false);
                setFrameIndex(Number(e.target.value));
              }}
              className="w-full accent-sky-400"
            />

            <span className="w-12 shrink-0 text-right text-xs font-semibold text-white/85">
              {frameTimeLabel}
            </span>
          </div>

          <div className="flex items-center gap-2 text-xs text-white/75">
            <span>{t(isZh, "透明度", "Opacity")}</span>
            <input
              type="range"
              min={0.2}
              max={1}
              step={0.05}
              value={opacity}
              onChange={(e) => setOpacity(Number(e.target.value))}
              className="w-20 accent-sky-400"
            />
          </div>
        </div>

        <div className="mt-3 flex items-center justify-between text-[11px] text-white/55">
          <span>© OpenStreetMap contributors · RainViewer</span>
          <span>Z{zoom}</span>
        </div>
      </div>
    </div>,
    document.body,
  );
}
