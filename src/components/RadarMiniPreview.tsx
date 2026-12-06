import { useEffect, useMemo, useRef, useState } from "react";
import { Loader2, Maximize2 } from "lucide-react";
import type { WeatherLocation } from "../types/weather";
import { t } from "../i18n/strings";
import {
  computeVisibleTiles,
  fetchRadarTimeline,
  formatRadarFrameTime,
  getBaseTileFilterClass,
  getBaseTileUrl,
  getRadarTileUrl,
  TILE_SIZE,
  type RadarFrame,
} from "../services/radar";

interface RadarMiniPreviewProps {
  location: WeatherLocation;
  timeZoneId?: string;
  isZh: boolean;
  onOpenFullMap: () => void;
}

const MINI_ZOOM = 6;

export function RadarMiniPreview({
  location,
  timeZoneId,
  isZh,
  onOpenFullMap,
}: RadarMiniPreviewProps) {
  const containerRef = useRef<HTMLDivElement>(null);
  const [size, setSize] = useState({ w: 320, h: 156 });
  const [host, setHost] = useState("https://tilecache.rainviewer.com");
  const [latestFrame, setLatestFrame] = useState<RadarFrame | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const el = containerRef.current;
    if (!el) return;
    const sync = () => {
      setSize({
        w: el.clientWidth || 320,
        h: el.clientHeight || 156,
      });
    };
    sync();
    const ro = new ResizeObserver(sync);
    ro.observe(el);
    return () => ro.disconnect();
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    fetchRadarTimeline({ signal: controller.signal })
      .then((data) => {
        if (controller.signal.aborted) return;
        setHost(data.host);
        setLatestFrame(data.frames[data.latestPastIndex] ?? data.frames[0] ?? null);
      })
      .catch(() => {
        // Silently degrade to basemap preview
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      });
    return () => controller.abort();
  }, [location.id]);

  const tiles = useMemo(
    () =>
      computeVisibleTiles({
        latitude: location.latitude,
        longitude: location.longitude,
        zoom: MINI_ZOOM,
        panX: 0,
        panY: 0,
        viewportWidth: size.w,
        viewportHeight: size.h,
      }),
    [location.latitude, location.longitude, size.w, size.h],
  );

  const timeLabel = latestFrame
    ? formatRadarFrameTime(
        latestFrame.time,
        isZh,
        timeZoneId ?? location.timeZoneId,
      )
    : undefined;

  return (
    <button
      type="button"
      onClick={onOpenFullMap}
      className="group relative block h-40 w-full cursor-pointer overflow-hidden bg-[#0d1726] text-left sm:h-full sm:min-h-[156px]"
      aria-label={t(isZh, "打开完整天气地图", "Open full weather map")}
    >
      <div ref={containerRef} className="pointer-events-none relative h-full w-full">
        {/* Dark OSM Basemap (preserves Chinese labels) */}
        {tiles.list.map((tile) => (
          <img
            key={`mini-base:${tile.key}`}
            src={getBaseTileUrl(MINI_ZOOM, tile.wx, tile.ty)}
            alt=""
            draggable={false}
            style={{
              left: `${tile.left}px`,
              top: `${tile.top}px`,
              width: `${TILE_SIZE}px`,
              height: `${TILE_SIZE}px`,
            }}
            className={`absolute max-w-none ${getBaseTileFilterClass("dark")}`}
          />
        ))}

        {/* Latest Live Radar Frame */}
        {latestFrame &&
          tiles.list.map((tile) => (
            <img
              key={`mini-rv:${latestFrame.time}:${tile.key}`}
              src={getRadarTileUrl(
                host,
                latestFrame.path,
                MINI_ZOOM,
                tile.wx,
                tile.ty,
              )}
              alt=""
              draggable={false}
              style={{
                left: `${tile.left}px`,
                top: `${tile.top}px`,
                width: `${TILE_SIZE}px`,
                height: `${TILE_SIZE}px`,
                opacity: 0.8,
              }}
              className="absolute max-w-none"
            />
          ))}

        {/* City Beacon */}
        <div
          style={{
            left: `${tiles.pinLeft}px`,
            top: `${tiles.pinTop}px`,
          }}
          className="absolute -translate-x-1/2 -translate-y-1/2"
        >
          <span className="flex h-6 w-6 items-center justify-center rounded-full bg-sky-400/30">
            <span className="h-2.5 w-2.5 rounded-full border-2 border-white bg-sky-500 shadow" />
          </span>
        </div>

        {/* Subtle Edge Gradient */}
        <div className="absolute inset-0 bg-gradient-to-t from-slate-950/55 via-transparent to-slate-950/15" />
      </div>

      {/* Live Timestamp Chip */}
      {timeLabel && (
        <div className="pointer-events-none absolute top-2.5 left-2.5 inline-flex items-center gap-1.5 rounded-full border border-white/15 bg-slate-950/68 px-2.5 py-0.5 text-[11px] font-medium text-white backdrop-blur-md">
          <span className="h-1.5 w-1.5 rounded-full bg-sky-400" />
          <span className="tabular-nums">
            {t(isZh, `实况 ${timeLabel}`, `Live ${timeLabel}`)}
          </span>
        </div>
      )}

      {/* Expand CTA Chip */}
      <div className="pointer-events-none absolute right-2.5 bottom-2.5 inline-flex items-center gap-1.5 rounded-full border border-white/20 bg-slate-950/72 px-2.5 py-1 text-[11px] font-semibold text-white backdrop-blur-md transition-colors group-hover:bg-sky-500/90">
        {loading ? (
          <Loader2 className="h-3 w-3 animate-spin" />
        ) : (
          <Maximize2 className="h-3 w-3" />
        )}
        <span>{t(isZh, "进入地图", "Open map")}</span>
      </div>
    </button>
  );
}
