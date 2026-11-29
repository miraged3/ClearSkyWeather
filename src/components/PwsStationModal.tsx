import { useEffect, useState } from "react";
import { createPortal } from "react-dom";
import { Loader2, Radio, X } from "lucide-react";
import type { WeatherLocation } from "../types/weather";
import {
  fetchNearbyPwsStations,
  normalizePwsStationId,
  type NearbyPwsStation,
} from "../services/pws";
import { t } from "../i18n/strings";

interface PwsStationModalProps {
  location: WeatherLocation;
  wuPwsApiKey: string;
  isZh: boolean;
  onCancel: () => void;
  onSave: (stationId?: string, stationName?: string) => void;
}

export function PwsStationModal({
  location,
  wuPwsApiKey,
  isZh,
  onCancel,
  onSave,
}: PwsStationModalProps) {
  const [stationInput, setStationInput] = useState(
    location.pwsStationId ?? "",
  );
  const [nearby, setNearby] = useState<NearbyPwsStation[]>([]);
  const [loadingNearby, setLoadingNearby] = useState(false);
  const [nearbyError, setNearbyError] = useState("");
  const [validationError, setValidationError] = useState("");

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") onCancel();
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [onCancel]);

  useEffect(() => {
    const apiKey = wuPwsApiKey.trim();
    if (!apiKey) return;

    const controller = new AbortController();
    setLoadingNearby(true);
    setNearbyError("");

    fetchNearbyPwsStations(
      location.latitude,
      location.longitude,
      apiKey,
      controller.signal,
    )
      .then((stations) => {
        setNearby(stations);
      })
      .catch((err) => {
        if ((err as Error).name !== "AbortError") {
          setNearbyError(
            t(
              isZh,
              "无法获取附近 PWS 站点，可手动输入站点 ID。",
              "Could not load nearby PWS stations. You can enter a station ID manually.",
            ),
          );
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoadingNearby(false);
        }
      });

    return () => controller.abort();
  }, [location.latitude, location.longitude, wuPwsApiKey, isZh]);

  const handleSave = (e: React.FormEvent) => {
    e.preventDefault();
    const trimmed = stationInput.trim();
    if (!trimmed) {
      onSave(undefined, undefined);
      return;
    }

    const normalized = normalizePwsStationId(trimmed);
    if (!normalized) {
      setValidationError(
        t(
          isZh,
          "请输入有效的站点 ID。",
          "Enter a valid station ID.",
        ),
      );
      return;
    }

    const match = nearby.find((s) => s.stationId === normalized);
    onSave(normalized, match?.neighborhood);
  };

  return createPortal(
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 p-4 backdrop-blur-sm">
      <div className="animate-modal-in w-full max-w-md rounded-2xl border border-white/15 bg-slate-900/95 p-5 text-white shadow-2xl backdrop-blur-xl">
        <div className="flex items-start justify-between gap-4">
          <div className="flex items-center gap-2.5">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-sky-500/20 text-sky-300">
              <Radio className="h-4 w-4" />
            </div>
            <div>
              <h2 className="text-base font-semibold">
                {t(
                  isZh,
                  `${location.displayName} · 个人气象站`,
                  `${location.displayName} · PWS Station`,
                )}
              </h2>
            </div>
          </div>
          <button
            type="button"
            onClick={onCancel}
            className="rounded-lg p-1.5 text-white/70 transition-colors hover:bg-white/10 hover:text-white"
            aria-label={t(isZh, "关闭", "Close")}
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        <form onSubmit={handleSave} className="mt-4 space-y-3">
          <div>
            <label className="block text-xs font-semibold text-white/80">
              {t(isZh, "PWS 站点 ID", "PWS Station ID")}
            </label>
            <input
              type="text"
              value={stationInput}
              onChange={(e) => {
                setStationInput(e.target.value);
                setValidationError("");
              }}
              placeholder={t(isZh, "输入站点 ID", "Enter station ID")}
              className="mt-1.5 w-full rounded-xl border border-white/15 bg-white/10 px-3 py-2 text-xs text-white uppercase placeholder-white/45 placeholder:normal-case outline-none focus:border-sky-400"
            />
            {validationError && (
              <p className="mt-1 text-[11px] text-amber-300">{validationError}</p>
            )}
          </div>

          {/* Nearby PWS List */}
          <div className="space-y-1.5">
            <div className="text-xs font-semibold text-white/75">
              {t(isZh, "附近 PWS 站点", "Nearby PWS stations")}
            </div>

            {!wuPwsApiKey.trim() ? (
              <p className="rounded-xl border border-white/10 bg-white/5 px-3 py-2.5 text-[11px] text-white/70">
                {t(
                  isZh,
                  "在「设置 → 天气服务」填入 Weather Underground API Key 后即可自动发现附近站点并获取实测数据。",
                  "Add a Weather Underground API key in Settings → Weather Service to discover nearby stations and fetch observations.",
                )}
              </p>
            ) : loadingNearby ? (
              <div className="flex items-center gap-2 py-3 text-xs text-white/70">
                <Loader2 className="h-3.5 w-3.5 animate-spin" />
                <span>{t(isZh, "正在搜索附近站点…", "Searching nearby stations…")}</span>
              </div>
            ) : nearbyError ? (
              <p className="text-[11px] text-amber-300">{nearbyError}</p>
            ) : nearby.length === 0 ? (
              <p className="text-[11px] text-white/60">
                {t(isZh, "附近暂无可用站点。", "No nearby stations found.")}
              </p>
            ) : (
              <div className="max-h-48 divide-y divide-white/10 overflow-y-auto rounded-xl border border-white/15 bg-white/5">
                {nearby.map((station) => (
                  <button
                    key={station.stationId}
                    type="button"
                    onClick={() => onSave(station.stationId, station.neighborhood)}
                    className="flex w-full items-center justify-between gap-2 px-3 py-2 text-left text-xs transition-colors hover:bg-white/10"
                  >
                    <div className="min-w-0">
                      <div className="font-semibold text-sky-300">
                        {station.stationId}
                      </div>
                      {station.neighborhood && (
                        <div className="truncate text-[11px] text-white/70">
                          {station.neighborhood}
                        </div>
                      )}
                    </div>
                    {station.distanceKm !== undefined && (
                      <span className="shrink-0 text-[11px] text-white/60">
                        {station.distanceKm.toFixed(1)} km
                      </span>
                    )}
                  </button>
                ))}
              </div>
            )}
          </div>

          <div className="flex items-center justify-between gap-2 pt-2">
            {location.pwsStationId ? (
              <button
                type="button"
                onClick={() => onSave(undefined, undefined)}
                className="rounded-xl border border-red-400/35 bg-red-500/20 px-3 py-2 text-xs font-semibold text-red-100 transition-colors hover:bg-red-500/35"
              >
                {t(isZh, "解除绑定", "Unbind")}
              </button>
            ) : (
              <span />
            )}

            <div className="flex items-center gap-2">
              <button
                type="button"
                onClick={onCancel}
                className="rounded-xl border border-white/15 bg-white/8 px-3.5 py-2 text-xs font-semibold transition-colors hover:bg-white/15"
              >
                {t(isZh, "取消", "Cancel")}
              </button>
              <button
                type="submit"
                className="rounded-xl bg-sky-500 px-3.5 py-2 text-xs font-semibold text-white transition-colors hover:bg-sky-400"
              >
                {t(isZh, "保存", "Save")}
              </button>
            </div>
          </div>
        </form>
      </div>
    </div>,
    document.body,
  );
}
