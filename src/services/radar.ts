export interface RadarFrame {
  time: number;
  path: string;
  kind: "past" | "nowcast";
}

export interface RadarTimelineData {
  host: string;
  frames: RadarFrame[];
  latestPastIndex: number;
  fetchedAt: number;
}

export type MapBasemapStyle = "dark" | "muted" | "standard";

export const TILE_SIZE = 256;
export const MIN_ZOOM = 3;
export const MAX_ZOOM = 10;
/** RainViewer public API supports native radar tiles up to Z7; higher zooms smoothly overzoom Z7 tiles. */
export const RADAR_MAX_NATIVE_ZOOM = 7;

const RADAR_CACHE_TTL_MS = 3 * 60 * 1000;

let cachedTimeline: RadarTimelineData | null = null;
let inFlightPromise: Promise<RadarTimelineData> | null = null;

export function lonToTileX(lon: number, zoom: number): number {
  return ((lon + 180) / 360) * Math.pow(2, zoom);
}

export function latToTileY(lat: number, zoom: number): number {
  const clampedLat = Math.max(-85.0511, Math.min(85.0511, lat));
  const rad = (clampedLat * Math.PI) / 180;
  return (
    ((1 - Math.log(Math.tan(rad) + 1 / Math.cos(rad)) / Math.PI) / 2) *
    Math.pow(2, zoom)
  );
}

export interface VisibleTile {
  key: string;
  wx: number;
  ty: number;
  left: number;
  top: number;
  size: number;
}

export function computeVisibleTiles(params: {
  latitude: number;
  longitude: number;
  zoom: number;
  panX: number;
  panY: number;
  viewportWidth: number;
  viewportHeight: number;
  maxNativeZoom?: number;
}): {
  list: VisibleTile[];
  tileZoom: number;
  pinLeft: number;
  pinTop: number;
} {
  const {
    latitude,
    longitude,
    zoom,
    panX,
    panY,
    viewportWidth,
    viewportHeight,
    maxNativeZoom,
  } = params;

  const tileZoom =
    maxNativeZoom !== undefined ? Math.min(zoom, maxNativeZoom) : zoom;
  const overzoomScale = Math.pow(2, zoom - tileZoom);
  const renderedTileSize = TILE_SIZE * overzoomScale;

  const baseTileX = lonToTileX(longitude, tileZoom);
  const baseTileY = latToTileY(latitude, tileZoom);
  const centerTileX = baseTileX - panX / renderedTileSize;
  const centerTileY = baseTileY - panY / renderedTileSize;

  const halfCols = viewportWidth / (2 * renderedTileSize);
  const halfRows = viewportHeight / (2 * renderedTileSize);
  const minX = Math.floor(centerTileX - halfCols);
  const maxX = Math.floor(centerTileX + halfCols);
  const minY = Math.floor(centerTileY - halfRows);
  const maxY = Math.floor(centerTileY + halfRows);

  const n = Math.pow(2, tileZoom);
  const list: VisibleTile[] = [];

  for (let tx = minX; tx <= maxX; tx++) {
    for (let ty = minY; ty <= maxY; ty++) {
      if (ty < 0 || ty >= n) continue;
      const wx = ((tx % n) + n) % n;
      list.push({
        key: `${tileZoom}:${tx}:${ty}`,
        wx,
        ty,
        left: (tx - centerTileX) * renderedTileSize + viewportWidth / 2,
        top: (ty - centerTileY) * renderedTileSize + viewportHeight / 2,
        size: renderedTileSize,
      });
    }
  }

  const pinLeft = (baseTileX - centerTileX) * renderedTileSize + viewportWidth / 2;
  const pinTop = (baseTileY - centerTileY) * renderedTileSize + viewportHeight / 2;

  return { list, tileZoom, pinLeft, pinTop };
}

export function getBaseTileUrl(zoom: number, x: number, y: number): string {
  return `https://tile.openstreetmap.org/${zoom}/${x}/${y}.png`;
}

export function getBaseTileFilterClass(style: MapBasemapStyle): string {
  if (style === "dark") {
    return "invert hue-rotate-180 brightness-[0.84] contrast-[0.95] saturate-[0.32]";
  }
  if (style === "muted") {
    return "grayscale-[0.82] brightness-[1.03] contrast-[0.92]";
  }
  return "brightness-[0.95] contrast-[1.02]";
}

export function isDarkBasemapStyle(style: MapBasemapStyle): boolean {
  return style === "dark";
}

export function getRadarTileUrl(
  host: string,
  framePath: string,
  zoom: number,
  x: number,
  y: number,
): string {
  const safeZoom = Math.min(zoom, RADAR_MAX_NATIVE_ZOOM);
  return `${host}${framePath}/${TILE_SIZE}/${safeZoom}/${x}/${y}/2/1_1.png`;
}

export async function fetchRadarTimeline(options?: {
  forceRefresh?: boolean;
  signal?: AbortSignal;
}): Promise<RadarTimelineData> {
  const forceRefresh = Boolean(options?.forceRefresh);
  const now = Date.now();

  if (
    !forceRefresh &&
    cachedTimeline &&
    now - cachedTimeline.fetchedAt < RADAR_CACHE_TTL_MS
  ) {
    return cachedTimeline;
  }

  if (!forceRefresh && inFlightPromise) {
    return inFlightPromise;
  }

  const req = fetch("https://api.rainviewer.com/public/weather-maps.json", {
    signal: options?.signal,
  })
    .then((res) => {
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      return res.json() as Promise<{
        host?: string;
        radar?: {
          past?: Array<{ time: number; path: string }>;
          nowcast?: Array<{ time: number; path: string }>;
        };
      }>;
    })
    .then((data) => {
      const host = data.host || "https://tilecache.rainviewer.com";
      const past: RadarFrame[] = (data.radar?.past ?? [])
        .slice(-8)
        .map((f) => ({ ...f, kind: "past" }));
      const nowcast: RadarFrame[] = (data.radar?.nowcast ?? [])
        .slice(0, 4)
        .map((f) => ({ ...f, kind: "nowcast" }));
      const frames = [...past, ...nowcast];
      const result: RadarTimelineData = {
        host,
        frames,
        latestPastIndex: Math.max(0, past.length - 1),
        fetchedAt: Date.now(),
      };
      cachedTimeline = result;
      return result;
    })
    .finally(() => {
      if (inFlightPromise === req) {
        inFlightPromise = null;
      }
    });

  inFlightPromise = req;
  return req;
}

export function formatRadarFrameTime(
  unixSeconds: number,
  isZh: boolean,
  timeZoneId?: string,
): string {
  try {
    return new Date(unixSeconds * 1000).toLocaleTimeString(
      isZh ? "zh-CN" : "en-US",
      {
        hour: "2-digit",
        minute: "2-digit",
        hour12: false,
        timeZone: timeZoneId && timeZoneId !== "auto" ? timeZoneId : undefined,
      },
    );
  } catch {
    return new Date(unixSeconds * 1000).toLocaleTimeString(
      isZh ? "zh-CN" : "en-US",
      { hour: "2-digit", minute: "2-digit", hour12: false },
    );
  }
}
