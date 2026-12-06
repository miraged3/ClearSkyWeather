import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import {
  ChevronDown,
  CloudRain,
  Crosshair,
  Layers,
  Loader2,
  MapPin,
  Minus,
  Pause,
  Play,
  Plus,
  RefreshCw,
} from "lucide-react";
import type { WeatherLocation } from "../types/weather";
import { t } from "../i18n/strings";
import {
  computeVisibleTiles,
  fetchRadarTimeline,
  formatRadarFrameTime,
  getBaseTileFilterClass,
  getBaseTileUrl,
  getRadarTileUrl,
  isDarkBasemapStyle,
  MAX_ZOOM,
  MIN_ZOOM,
  RADAR_MAX_NATIVE_ZOOM,
  type MapBasemapStyle,
  type RadarFrame,
} from "../services/radar";

export type WeatherMapLayerId = "precipitation";

interface WeatherMapPageProps {
  location: WeatherLocation;
  savedLocations: WeatherLocation[];
  timeZoneId?: string;
  isZh: boolean;
  basemap: MapBasemapStyle;
  onChangeBasemap: (basemap: MapBasemapStyle) => void;
  onSelectLocation?: (location: WeatherLocation) => void;
}

const BASEMAP_OPTIONS: Array<{
  id: MapBasemapStyle;
  zh: string;
  en: string;
}> = [
  { id: "dark", zh: "暗色地图", en: "Dark" },
  { id: "muted", zh: "素雅灰图", en: "Muted" },
  { id: "standard", zh: "标准地图", en: "Standard" },
];

export function WeatherMapPage({
  location,
  savedLocations,
  timeZoneId,
  isZh,
  basemap,
  onChangeBasemap,
  onSelectLocation,
}: WeatherMapPageProps) {
  const viewportRef = useRef<HTMLDivElement>(null);
  const timelineTrackRef = useRef<HTMLDivElement>(null);
  const layersMenuRef = useRef<HTMLDivElement>(null);
  const cityMenuRef = useRef<HTMLDivElement>(null);
  const dragRef = useRef<{ x: number; y: number; px: number; py: number } | null>(
    null,
  );
  const scrubbingRef = useRef(false);
  const wheelLockRef = useRef(0);

  const [zoom, setZoom] = useState(6);
  const [pan, setPan] = useState({ x: 0, y: 0 });
  const [viewportSize, setViewportSize] = useState({ w: 960, h: 620 });
  const [host, setHost] = useState("https://tilecache.rainviewer.com");
  const [frames, setFrames] = useState<RadarFrame[]>([]);
  const [latestPastIndex, setLatestPastIndex] = useState(0);
  const [frameIndex, setFrameIndex] = useState(0);
  const [isPlaying, setIsPlaying] = useState(false);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState(false);

  const [opacity, setOpacity] = useState(0.78);
  const [layersOpen, setLayersOpen] = useState(false);
  const [cityMenuOpen, setCityMenuOpen] = useState(false);
  const [activeLayer] = useState<WeatherMapLayerId>("precipitation");

  // Reset pan when switching target city
  useEffect(() => {
    setPan({ x: 0, y: 0 });
  }, [location.id]);

  // Measure map viewport dynamically
  useEffect(() => {
    const el = viewportRef.current;
    if (!el) return;
    const updateSize = () => {
      setViewportSize({
        w: el.clientWidth || 960,
        h: el.clientHeight || 620,
      });
    };
    updateSize();
    const ro = new ResizeObserver(updateSize);
    ro.observe(el);
    return () => ro.disconnect();
  }, []);

  const loadTimeline = useCallback(
    async (forceRefresh = false, signal?: AbortSignal) => {
      setLoading(true);
      setLoadError(false);
      try {
        const data = await fetchRadarTimeline({ forceRefresh, signal });
        if (signal?.aborted) return;
        setHost(data.host);
        setFrames(data.frames);
        setLatestPastIndex(data.latestPastIndex);
        setFrameIndex(data.latestPastIndex);
      } catch (err) {
        if ((err as Error).name !== "AbortError") {
          setLoadError(true);
        }
      } finally {
        if (!signal?.aborted) {
          setLoading(false);
        }
      }
    },
    [],
  );

  useEffect(() => {
    const controller = new AbortController();
    void loadTimeline(false, controller.signal);
    return () => controller.abort();
  }, [loadTimeline]);

  // Playback loop
  useEffect(() => {
    if (!isPlaying || frames.length <= 1) return;
    const timer = window.setInterval(() => {
      setFrameIndex((i) => (i + 1) % frames.length);
    }, 700);
    return () => window.clearInterval(timer);
  }, [isPlaying, frames.length]);

  // Keyboard shortcuts: Space to play/pause, Left/Right arrows to step frames
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      const target = e.target as HTMLElement | null;
      if (
        target &&
        (target.tagName === "INPUT" ||
          target.tagName === "TEXTAREA" ||
          target.isContentEditable)
      ) {
        return;
      }
      if (e.code === "Space" && frames.length > 1) {
        e.preventDefault();
        setIsPlaying((v) => !v);
      } else if (e.key === "ArrowLeft" && frames.length > 1) {
        e.preventDefault();
        setIsPlaying(false);
        setFrameIndex((i) => (i - 1 + frames.length) % frames.length);
      } else if (e.key === "ArrowRight" && frames.length > 1) {
        e.preventDefault();
        setIsPlaying(false);
        setFrameIndex((i) => (i + 1) % frames.length);
      } else if (e.key === "Escape") {
        setLayersOpen(false);
        setCityMenuOpen(false);
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [frames.length]);

  // Click-outside to close popovers
  useEffect(() => {
    if (!layersOpen && !cityMenuOpen) return;
    const handlePointerDown = (e: MouseEvent) => {
      const node = e.target as Node;
      if (layersOpen && layersMenuRef.current && !layersMenuRef.current.contains(node)) {
        setLayersOpen(false);
      }
      if (cityMenuOpen && cityMenuRef.current && !cityMenuRef.current.contains(node)) {
        setCityMenuOpen(false);
      }
    };
    document.addEventListener("mousedown", handlePointerDown);
    return () => document.removeEventListener("mousedown", handlePointerDown);
  }, [layersOpen, cityMenuOpen]);

  const currentFrame = frames[frameIndex];

  const tiles = useMemo(
    () =>
      computeVisibleTiles({
        latitude: location.latitude,
        longitude: location.longitude,
        zoom,
        panX: pan.x,
        panY: pan.y,
        viewportWidth: viewportSize.w,
        viewportHeight: viewportSize.h,
      }),
    [location.latitude, location.longitude, zoom, pan.x, pan.y, viewportSize.w, viewportSize.h],
  );

  const radarTiles = useMemo(
    () =>
      computeVisibleTiles({
        latitude: location.latitude,
        longitude: location.longitude,
        zoom,
        panX: pan.x,
        panY: pan.y,
        viewportWidth: viewportSize.w,
        viewportHeight: viewportSize.h,
        maxNativeZoom: RADAR_MAX_NATIVE_ZOOM,
      }),
    [location.latitude, location.longitude, zoom, pan.x, pan.y, viewportSize.w, viewportSize.h],
  );

  // Preload upcoming radar frames for current visible radar tiles to avoid playback flicker
  useEffect(() => {
    if (frames.length <= 1 || radarTiles.list.length === 0) return;
    const nextIdx = (frameIndex + 1) % frames.length;
    const next2Idx = (frameIndex + 2) % frames.length;
    const preloadFrames = [frames[nextIdx], frames[next2Idx]].filter(Boolean);
    const imgs: HTMLImageElement[] = [];

    for (const f of preloadFrames) {
      for (const tile of radarTiles.list) {
        const img = new Image();
        img.src = getRadarTileUrl(host, f.path, radarTiles.tileZoom, tile.wx, tile.ty);
        imgs.push(img);
      }
    }
    return () => {
      imgs.length = 0;
    };
  }, [frames, frameIndex, host, radarTiles.tileZoom, radarTiles.list]);

  const zoomAtPoint = useCallback(
    (delta: 1 | -1, cursorOffsetX = 0, cursorOffsetY = 0) => {
      setZoom((prevZoom) => {
        const nextZoom = Math.max(MIN_ZOOM, Math.min(MAX_ZOOM, prevZoom + delta));
        if (nextZoom === prevZoom) return prevZoom;
        const scale = Math.pow(2, nextZoom - prevZoom);
        setPan((prevPan) => ({
          x: prevPan.x * scale + cursorOffsetX * (1 - scale),
          y: prevPan.y * scale + cursorOffsetY * (1 - scale),
        }));
        return nextZoom;
      });
    },
    [],
  );

  const handleWheel = (e: React.WheelEvent<HTMLDivElement>) => {
    e.preventDefault();
    const now = Date.now();
    if (now - wheelLockRef.current < 110) return;
    wheelLockRef.current = now;

    const rect = e.currentTarget.getBoundingClientRect();
    const offsetX = e.clientX - rect.left - rect.width / 2;
    const offsetY = e.clientY - rect.top - rect.height / 2;
    zoomAtPoint(e.deltaY < 0 ? 1 : -1, offsetX, offsetY);
  };

  const isDarkMap = isDarkBasemapStyle(basemap);
  const hudClass = isDarkMap
    ? "border-white/15 bg-slate-950/72 text-white"
    : "border-slate-900/12 bg-white/84 text-slate-900";
  const hudHover = isDarkMap ? "hover:bg-white/12" : "hover:bg-slate-900/8";

  const activeTimeZone = timeZoneId ?? location.timeZoneId;
  const frameTimeLabel = currentFrame
    ? formatRadarFrameTime(currentFrame.time, isZh, activeTimeZone)
    : "--:--";
  const startTimeLabel = frames[0]
    ? formatRadarFrameTime(frames[0].time, isZh, activeTimeZone)
    : "--:--";
  const nowFrame = frames[latestPastIndex];
  const nowTimeLabel = nowFrame
    ? formatRadarFrameTime(nowFrame.time, isZh, activeTimeZone)
    : "--:--";
  const lastFrame = frames[frames.length - 1];
  const futureMinutes =
    nowFrame && lastFrame && lastFrame.kind === "nowcast"
      ? Math.round((lastFrame.time - nowFrame.time) / 60)
      : 0;

  const isNowcast = currentFrame?.kind === "nowcast";
  const hasMultipleCities = savedLocations.length > 1 && Boolean(onSelectLocation);
  const maxFrameIdx = Math.max(1, frames.length - 1);
  const currentPct = frames.length > 1 ? (frameIndex / maxFrameIdx) * 100 : 100;
  const nowPct =
    frames.length > 1 ? (latestPastIndex / maxFrameIdx) * 100 : 100;

  const updateFrameFromClientX = useCallback(
    (clientX: number) => {
      const el = timelineTrackRef.current;
      if (!el || frames.length <= 1) return;
      const rect = el.getBoundingClientRect();
      if (rect.width <= 0) return;
      const ratio = Math.max(0, Math.min(1, (clientX - rect.left) / rect.width));
      const nextIdx = Math.round(ratio * (frames.length - 1));
      setFrameIndex(nextIdx);
    },
    [frames.length],
  );

  return (
    <div className="relative h-full w-full overflow-hidden bg-slate-950 select-none">
      {/* Full-Window Interactive Map Viewport */}
      <div
        ref={viewportRef}
        onWheel={handleWheel}
        onDoubleClick={(e) => {
          const rect = e.currentTarget.getBoundingClientRect();
          zoomAtPoint(
            1,
            e.clientX - rect.left - rect.width / 2,
            e.clientY - rect.top - rect.height / 2,
          );
        }}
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
        className={`relative h-full w-full cursor-grab overflow-hidden active:cursor-grabbing ${
          isDarkMap ? "bg-[#0d1726]" : "bg-[#d4e4f2]"
        }`}
      >
        {/* Base Map Tiles (shared OSM tiles; switching basemap preset is instant via CSS filter) */}
        {tiles.list.map((tile) => (
          <img
            key={`base:${tile.key}`}
            src={getBaseTileUrl(tiles.tileZoom, tile.wx, tile.ty)}
            alt=""
            draggable={false}
            style={{
              left: `${tile.left}px`,
              top: `${tile.top}px`,
              width: `${tile.size}px`,
              height: `${tile.size}px`,
            }}
            className={`pointer-events-none absolute max-w-none transition-[filter] duration-200 ${getBaseTileFilterClass(basemap)}`}
          />
        ))}

        {/* Radar Overlay Tiles (RainViewer, overzoomed smoothly above Z7) */}
        {activeLayer === "precipitation" &&
          currentFrame &&
          radarTiles.list.map((tile) => (
            <img
              key={`rv:${currentFrame.time}:${tile.key}`}
              src={getRadarTileUrl(
                host,
                currentFrame.path,
                radarTiles.tileZoom,
                tile.wx,
                tile.ty,
              )}
              alt=""
              draggable={false}
              style={{
                left: `${tile.left}px`,
                top: `${tile.top}px`,
                width: `${tile.size}px`,
                height: `${tile.size}px`,
                opacity,
              }}
              className="pointer-events-none absolute max-w-none transition-opacity duration-150"
            />
          ))}

        {/* Active City Pulsing Beacon */}
        <div
          style={{
            left: `${tiles.pinLeft}px`,
            top: `${tiles.pinTop}px`,
          }}
          className="pointer-events-none absolute -translate-x-1/2 -translate-y-1/2"
        >
          <span className="flex h-7 w-7 items-center justify-center rounded-full bg-sky-400/25">
            <span className="h-3 w-3 rounded-full border-2 border-white bg-sky-500 shadow-[0_0_10px_rgba(14,165,233,0.8)]" />
          </span>
        </div>

        {/* Top-Left Floating HUD: Location Switcher & Layer Pill */}
        <div
          onPointerDown={(e) => e.stopPropagation()}
          className="absolute top-10 left-[68px] z-20 flex flex-wrap items-center gap-2"
        >
          {/* City Badge / Switcher */}
          <div ref={cityMenuRef} className="relative">
            <button
              type="button"
              onClick={() => {
                if (!hasMultipleCities) return;
                setCityMenuOpen((v) => !v);
                setLayersOpen(false);
              }}
              className={`flex items-center gap-2 rounded-xl border px-3 py-2 text-xs font-semibold shadow-lg backdrop-blur-xl transition-colors ${hudClass} ${
                hasMultipleCities ? `${hudHover} cursor-pointer` : "cursor-default"
              }`}
            >
              <MapPin className="h-3.5 w-3.5 shrink-0 text-sky-400" />
              <span className="max-w-[180px] truncate">{location.displayName}</span>
              {hasMultipleCities && (
                <ChevronDown
                  className={`h-3.5 w-3.5 opacity-65 transition-transform duration-150 ${
                    cityMenuOpen ? "rotate-180" : ""
                  }`}
                />
              )}
            </button>

            {cityMenuOpen && hasMultipleCities && (
              <div
                className={`animate-dropdown-in absolute top-full left-0 mt-1.5 min-w-[180px] overflow-hidden rounded-xl border p-1 shadow-2xl backdrop-blur-xl ${hudClass}`}
              >
                {savedLocations.map((loc) => {
                  const selected = loc.id === location.id;
                  return (
                    <button
                      key={loc.id}
                      type="button"
                      onClick={() => {
                        onSelectLocation?.(loc);
                        setCityMenuOpen(false);
                      }}
                      className={`flex w-full items-center justify-between gap-2 rounded-lg px-2.5 py-1.5 text-left text-xs transition-colors ${
                        selected
                          ? isDarkMap
                            ? "bg-sky-500/25 font-semibold text-sky-200"
                            : "bg-sky-500/15 font-semibold text-sky-700"
                          : hudHover
                      }`}
                    >
                      <span className="truncate">{loc.displayName}</span>
                      {selected && (
                        <span className="h-1.5 w-1.5 shrink-0 rounded-full bg-sky-400" />
                      )}
                    </button>
                  );
                })}
              </div>
            )}
          </div>

          {/* Active Data Layer Pill (Extensible for future layers) */}
          <div
            className={`flex items-center gap-2 rounded-xl border px-3 py-2 text-xs shadow-lg backdrop-blur-xl ${hudClass}`}
          >
            <CloudRain className="h-3.5 w-3.5 text-sky-400" />
            <span className="font-semibold">
              {t(isZh, "降水雷达", "Precipitation")}
            </span>
            {currentFrame && (
              <span
                className={`rounded-md px-1.5 py-0.5 text-[11px] font-medium ${
                  isNowcast
                    ? isDarkMap
                      ? "bg-violet-500/25 text-violet-200"
                      : "bg-violet-500/15 text-violet-700"
                    : isDarkMap
                      ? "bg-sky-500/25 text-sky-200"
                      : "bg-sky-500/15 text-sky-700"
                }`}
              >
                {isNowcast
                  ? t(isZh, "未来预测", "Forecast")
                  : t(isZh, "实况回波", "Live")}
              </span>
            )}
          </div>
        </div>

        {/* Top-Right Floating HUD: Refresh & Layer/Style Popover */}
        <div
          onPointerDown={(e) => e.stopPropagation()}
          className="absolute top-10 right-3.5 z-30 flex flex-col items-end"
        >
          <div ref={layersMenuRef} className="relative flex items-center gap-1.5">
            <button
              type="button"
              onClick={() => void loadTimeline(true)}
              disabled={loading}
              title={t(isZh, "刷新雷达帧", "Refresh radar")}
              aria-label={t(isZh, "刷新雷达帧", "Refresh radar")}
              className={`flex h-9 w-9 items-center justify-center rounded-xl border shadow-lg backdrop-blur-xl transition-colors disabled:opacity-50 ${hudClass} ${hudHover}`}
            >
              <RefreshCw className={`h-4 w-4 ${loading ? "animate-spin" : ""}`} />
            </button>

            <button
              type="button"
              onClick={() => {
                setLayersOpen((v) => !v);
                setCityMenuOpen(false);
              }}
              title={t(isZh, "底图与图层设置", "Map style & opacity")}
              aria-label={t(isZh, "底图与图层设置", "Map style & opacity")}
              className={`flex h-9 w-9 items-center justify-center rounded-xl border shadow-lg backdrop-blur-xl transition-colors ${hudClass} ${hudHover}`}
            >
              <Layers className="h-4 w-4" />
            </button>

            {layersOpen && (
              <div
                className={`animate-dropdown-in absolute top-full right-0 z-30 mt-2 w-64 space-y-3 rounded-xl border p-3.5 text-xs shadow-2xl backdrop-blur-xl ${hudClass}`}
              >
                <div>
                  <div className="mb-1.5 text-[11px] font-medium opacity-70">
                    {t(isZh, "底图风格", "Basemap")}
                  </div>
                  <div className="grid grid-cols-3 gap-1">
                    {BASEMAP_OPTIONS.map((opt) => {
                      const active = basemap === opt.id;
                      return (
                        <button
                          key={opt.id}
                          type="button"
                          onClick={() => onChangeBasemap(opt.id)}
                          className={`rounded-lg px-2 py-1.5 text-[11px] font-medium transition-colors ${
                            active
                              ? "bg-sky-500 text-white"
                              : isDarkMap
                                ? "bg-white/8 hover:bg-white/14"
                                : "bg-slate-900/6 hover:bg-slate-900/12"
                          }`}
                        >
                          {t(isZh, opt.zh, opt.en)}
                        </button>
                      );
                    })}
                  </div>
                </div>

                <div>
                  <div className="mb-1.5 flex items-center justify-between text-[11px]">
                    <span className="opacity-70">
                      {t(isZh, "回波透明度", "Radar opacity")}
                    </span>
                    <span className="font-semibold tabular-nums">
                      {Math.round(opacity * 100)}%
                    </span>
                  </div>
                  <input
                    type="range"
                    min={0.25}
                    max={1}
                    step={0.05}
                    value={opacity}
                    onChange={(e) => setOpacity(Number(e.target.value))}
                    className="w-full accent-sky-400"
                  />
                </div>

                <div
                  className={`border-t pt-2 text-[10px] opacity-55 ${
                    isDarkMap ? "border-white/10" : "border-slate-900/10"
                  }`}
                >
                  © OpenStreetMap · RainViewer
                </div>
              </div>
            )}
          </div>
        </div>

        {/* Unified Bottom HUD Row: Legend Pill (Left) · Floating Timeline Capsule (Center) · Zoom Controls (Right) */}
        <div className="pointer-events-none absolute right-3.5 bottom-3.5 left-[68px] z-20 flex items-end justify-between gap-3 md:grid md:grid-cols-[minmax(152px,1fr)_minmax(300px,520px)_minmax(152px,1fr)] md:items-end">
          {/* Bottom-Left: Matching Pill Intensity Legend */}
          <div
            onPointerDown={(e) => e.stopPropagation()}
            className="pointer-events-auto hidden justify-self-start md:block"
          >
            <div
              className={`flex h-10 items-center gap-2.5 rounded-full border px-3.5 text-[11px] shadow-lg backdrop-blur-xl ${hudClass}`}
            >
              <span className="opacity-70">{t(isZh, "小雨", "Light")}</span>
              <div
                className="h-1.5 w-20 rounded-full"
                style={{
                  background:
                    "linear-gradient(90deg, #38bdf8 0%, #22c55e 38%, #facc15 65%, #f97316 82%, #ef4444 100%)",
                }}
              />
              <span className="opacity-70">{t(isZh, "暴雨", "Heavy")}</span>
            </div>
          </div>

          {/* Bottom-Center: Apple-Style Compact Floating Timeline Capsule */}
          <div
            onPointerDown={(e) => e.stopPropagation()}
            className="pointer-events-auto min-w-0 flex-1 md:w-full md:justify-self-center"
          >
            <div
              className={`flex items-center gap-3 rounded-full border px-2.5 py-2 shadow-2xl backdrop-blur-xl ${hudClass}`}
            >
              <button
                type="button"
                disabled={frames.length <= 1}
                onClick={() => setIsPlaying((v) => !v)}
                className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-sky-500 text-white shadow-sm transition-all hover:bg-sky-400 active:scale-95 disabled:opacity-40"
                aria-label={
                  isPlaying ? t(isZh, "暂停", "Pause") : t(isZh, "播放", "Play")
                }
                title={
                  isPlaying
                    ? t(isZh, "暂停（空格）", "Pause (Space)")
                    : t(isZh, "播放（空格）", "Play (Space)")
                }
              >
                {isPlaying ? (
                  <Pause className="h-3.5 w-3.5" />
                ) : (
                  <Play className="ml-0.5 h-3.5 w-3.5" />
                )}
              </button>

              {/* Continuous Slim Draggable Scrubber */}
              <div className="min-w-0 flex-1 px-1">
                <div
                  ref={timelineTrackRef}
                  role="slider"
                  tabIndex={0}
                  aria-label={t(isZh, "雷达时间轴", "Radar timeline")}
                  aria-valuemin={0}
                  aria-valuemax={Math.max(0, frames.length - 1)}
                  aria-valuenow={frameIndex}
                  aria-valuetext={frameTimeLabel}
                  onPointerDown={(e) => {
                    e.stopPropagation();
                    if (frames.length <= 1) return;
                    e.currentTarget.setPointerCapture(e.pointerId);
                    scrubbingRef.current = true;
                    setIsPlaying(false);
                    updateFrameFromClientX(e.clientX);
                  }}
                  onPointerMove={(e) => {
                    if (!scrubbingRef.current) return;
                    updateFrameFromClientX(e.clientX);
                  }}
                  onPointerUp={() => {
                    scrubbingRef.current = false;
                  }}
                  onPointerCancel={() => {
                    scrubbingRef.current = false;
                  }}
                  className="group relative flex h-5 cursor-pointer items-center touch-none"
                >
                  <div
                    className={`relative h-1 w-full rounded-full ${
                      isDarkMap ? "bg-white/18" : "bg-slate-900/12"
                    }`}
                  >
                    {/* Past progress fill */}
                    <div
                      className="absolute inset-y-0 left-0 rounded-full bg-sky-500 transition-[width] duration-150"
                      style={{ width: `${Math.min(currentPct, nowPct)}%` }}
                    />
                    {/* Nowcast progress fill */}
                    {currentPct > nowPct && (
                      <div
                        className="absolute inset-y-0 rounded-full bg-violet-500 transition-[left,width] duration-150"
                        style={{
                          left: `${nowPct}%`,
                          width: `${currentPct - nowPct}%`,
                        }}
                      />
                    )}
                    {/* Now tick divider when forecast frames exist */}
                    {futureMinutes > 0 && (
                      <span
                        className={`absolute top-1/2 h-2.5 w-0.5 -translate-x-1/2 -translate-y-1/2 rounded-full ${
                          isDarkMap ? "bg-white/55" : "bg-slate-900/35"
                        }`}
                        style={{ left: `${nowPct}%` }}
                      />
                    )}
                    {/* Draggable Thumb */}
                    {frames.length > 0 && (
                      <span
                        className={`absolute top-1/2 h-3.5 w-3.5 -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-white shadow-md transition-all duration-150 group-hover:scale-110 ${
                          isNowcast ? "bg-violet-500" : "bg-sky-500"
                        }`}
                        style={{ left: `${currentPct}%` }}
                      />
                    )}
                  </div>
                </div>

                <div className="mt-0.5 flex items-center justify-between text-[10px] leading-none opacity-60 tabular-nums">
                  <span>{startTimeLabel}</span>
                  {futureMinutes > 0 ? (
                    <>
                      <span className="font-semibold opacity-95">
                        {t(isZh, `现在 ${nowTimeLabel}`, `Now ${nowTimeLabel}`)}
                      </span>
                      <span>+{futureMinutes}m</span>
                    </>
                  ) : (
                    <span className="font-semibold opacity-95">
                      {t(isZh, `现在 ${nowTimeLabel}`, `Now ${nowTimeLabel}`)}
                    </span>
                  )}
                </div>
              </div>

              {/* Compact Time & Status Badge */}
              <div className="flex shrink-0 items-center gap-1.5 pr-1.5 pl-0.5">
                <span className="text-xs font-semibold tabular-nums">
                  {frameTimeLabel}
                </span>
                <span
                  className={`rounded-full px-2 py-0.5 text-[11px] font-medium ${
                    isNowcast
                      ? isDarkMap
                        ? "bg-violet-500/25 text-violet-200"
                        : "bg-violet-500/15 text-violet-700"
                      : isDarkMap
                        ? "bg-sky-500/20 text-sky-200"
                        : "bg-sky-500/12 text-sky-700"
                  }`}
                >
                  {isNowcast
                    ? t(isZh, "预测", "Forecast")
                    : t(isZh, "实况", "Live")}
                </span>
              </div>
            </div>
          </div>

          {/* Bottom-Right: Zoom & Recenter Controls */}
          <div
            onPointerDown={(e) => e.stopPropagation()}
            className="pointer-events-auto flex shrink-0 flex-col items-end gap-1.5 justify-self-end"
          >
            <div
              className={`rounded-full border px-2 py-0.5 text-[10px] font-semibold tabular-nums backdrop-blur-xl ${hudClass} opacity-80`}
            >
              Z{zoom}
            </div>

            <div
              className={`flex flex-col overflow-hidden rounded-2xl border shadow-lg backdrop-blur-xl ${hudClass}`}
            >
              <button
                type="button"
                disabled={zoom >= MAX_ZOOM}
                onClick={() => zoomAtPoint(1)}
                className={`flex h-8 w-9 items-center justify-center transition-colors disabled:opacity-35 ${hudHover}`}
                aria-label={t(isZh, "放大", "Zoom in")}
                title={t(isZh, "放大", "Zoom in")}
              >
                <Plus className="h-4 w-4" />
              </button>
              <div className="h-px bg-current opacity-15" />
              <button
                type="button"
                disabled={zoom <= MIN_ZOOM}
                onClick={() => zoomAtPoint(-1)}
                className={`flex h-8 w-9 items-center justify-center transition-colors disabled:opacity-35 ${hudHover}`}
                aria-label={t(isZh, "缩小", "Zoom out")}
                title={t(isZh, "缩小", "Zoom out")}
              >
                <Minus className="h-4 w-4" />
              </button>
              <div className="h-px bg-current opacity-15" />
              <button
                type="button"
                onClick={() => setPan({ x: 0, y: 0 })}
                className={`flex h-8 w-9 items-center justify-center transition-colors ${hudHover}`}
                aria-label={t(isZh, "回到城市中心", "Recenter")}
                title={t(isZh, "回到城市中心", "Recenter")}
              >
                <Crosshair className="h-3.5 w-3.5" />
              </button>
            </div>
          </div>
        </div>

        {/* Loading Overlay */}
        {loading && frames.length === 0 && (
          <div className="pointer-events-none absolute inset-0 z-30 flex items-center justify-center bg-slate-950/35 backdrop-blur-[2px]">
            <div className="flex items-center gap-2 rounded-xl border border-white/15 bg-slate-900/90 px-4 py-2.5 text-xs text-white shadow-xl">
              <Loader2 className="h-4 w-4 animate-spin text-sky-400" />
              <span>{t(isZh, "正在加载降水雷达…", "Loading radar…")}</span>
            </div>
          </div>
        )}

        {/* Error Toast */}
        {loadError && !loading && (
          <div
            onPointerDown={(e) => e.stopPropagation()}
            className="absolute top-16 left-1/2 z-30 flex -translate-x-1/2 items-center gap-3 rounded-xl border border-amber-400/35 bg-slate-950/85 px-4 py-2 text-xs text-amber-100 shadow-xl backdrop-blur-xl"
          >
            <span>
              {t(
                isZh,
                "暂时无法加载 RainViewer 雷达数据。",
                "Radar data could not be loaded right now.",
              )}
            </span>
            <button
              type="button"
              onClick={() => void loadTimeline(true)}
              className="rounded-md bg-amber-400/20 px-2 py-0.5 font-semibold text-amber-200 hover:bg-amber-400/30"
            >
              {t(isZh, "重试", "Retry")}
            </button>
          </div>
        )}
      </div>
    </div>
  );
}
