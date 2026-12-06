import { useCallback, useEffect, useRef, useState } from "react";
import {
  ArrowDown,
  ArrowUp,
  Check,
  CheckSquare,
  Droplets,
  Gauge,
  GripVertical,
  Loader2,
  Navigation,
  Radio,
  RefreshCw,
  Search,
  Trash2,
  Wind,
} from "lucide-react";
import type {
  AppPreferences,
  WeatherLocation,
  WeatherSnapshot,
} from "../types/weather";
import {
  getCachedWeather,
  getWeather,
  searchCities,
} from "../services/weatherFacade";
import {
  getGeolocationErrorMessage,
  locateCurrentCity,
} from "../services/geolocation";
import { PwsStationModal } from "./PwsStationModal";
import {
  formatPressure,
  formatTemperature,
  formatTemperatureRange,
  formatWindSpeed,
  getWeatherIconPath,
} from "../utils/formatters";
import { t } from "../i18n/strings";

interface CitiesPageProps {
  savedLocations: WeatherLocation[];
  activeLocationId: string;
  preferences: AppPreferences;
  isZh: boolean;
  isLightText: boolean;
  focusSearchTrigger?: number;
  onSelectLocation: (location: WeatherLocation) => void;
  onAddAndSelectLocation: (location: WeatherLocation) => void;
  onRemoveLocation: (id: string) => void;
  onRemoveLocations: (ids: string[]) => void;
  onReorderLocations: (next: WeatherLocation[]) => void;
  onUpdateLocationPws: (
    locationId: string,
    stationId?: string,
    stationName?: string,
  ) => void;
}

interface CityRowState {
  snapshot: WeatherSnapshot | null;
  isLoading: boolean;
  error: boolean;
}

export function CitiesPage({
  savedLocations,
  activeLocationId,
  preferences,
  isZh,
  isLightText,
  focusSearchTrigger = 0,
  onSelectLocation,
  onAddAndSelectLocation,
  onRemoveLocation,
  onRemoveLocations,
  onReorderLocations,
  onUpdateLocationPws,
}: CitiesPageProps) {
  const [query, setQuery] = useState("");
  const [results, setResults] = useState<WeatherLocation[]>([]);
  const [isSearching, setIsSearching] = useState(false);
  const [dropdownOpen, setDropdownOpen] = useState(false);
  const [hasSearched, setHasSearched] = useState(false);
  const searchBoxRef = useRef<HTMLDivElement>(null);
  const searchInputRef = useRef<HTMLInputElement>(null);
  const [isLocating, setIsLocating] = useState(false);
  const [status, setStatus] = useState("");
  const [isRefreshingAll, setIsRefreshingAll] = useState(false);
  const [isManaging, setIsManaging] = useState(false);
  const [selectedIds, setSelectedIds] = useState<Set<string>>(() => new Set());
  const [draggedId, setDraggedId] = useState<string | null>(null);
  const [dragOverId, setDragOverId] = useState<string | null>(null);
  const [editingPwsLocation, setEditingPwsLocation] =
    useState<WeatherLocation | null>(null);
  const [rows, setRows] = useState<Record<string, CityRowState>>(() => {
    const initial: Record<string, CityRowState> = {};
    for (const loc of savedLocations) {
      initial[loc.id] = {
        snapshot: getCachedWeather(loc, preferences, isZh),
        isLoading: true,
        error: false,
      };
    }
    return initial;
  });

  useEffect(() => {
    if (savedLocations.length <= 1 && isManaging) {
      setIsManaging(false);
      setSelectedIds(new Set());
    }
  }, [savedLocations.length, isManaging]);

  const loadAll = useCallback(
    async (forceRefresh: boolean, signal?: AbortSignal) => {
      if (forceRefresh) setIsRefreshingAll(true);
      await Promise.all(
        savedLocations.map(async (loc) => {
          setRows((prev) => ({
            ...prev,
            [loc.id]: {
              snapshot:
                prev[loc.id]?.snapshot ??
                getCachedWeather(loc, preferences, isZh),
              isLoading: true,
              error: false,
            },
          }));
          try {
            const res = await getWeather(loc, preferences, isZh, {
              forceRefresh,
              signal,
            });
            setRows((prev) => ({
              ...prev,
              [loc.id]: {
                snapshot: res.snapshot,
                isLoading: false,
                error: false,
              },
            }));
          } catch {
            if (!signal?.aborted) {
              setRows((prev) => ({
                ...prev,
                [loc.id]: {
                  snapshot: prev[loc.id]?.snapshot ?? null,
                  isLoading: false,
                  error: true,
                },
              }));
            }
          }
        }),
      );
      if (!signal?.aborted) setIsRefreshingAll(false);
    },
    [savedLocations, preferences, isZh],
  );

  useEffect(() => {
    const controller = new AbortController();
    void loadAll(false, controller.signal);
    return () => controller.abort();
  }, [loadAll]);

  useEffect(() => {
    if (focusSearchTrigger > 0) {
      searchInputRef.current?.focus();
    }
  }, [focusSearchTrigger]);

  useEffect(() => {
    const handleOutside = (e: MouseEvent) => {
      if (
        searchBoxRef.current &&
        !searchBoxRef.current.contains(e.target as Node)
      ) {
        setDropdownOpen(false);
      }
    };
    document.addEventListener("mousedown", handleOutside);
    return () => document.removeEventListener("mousedown", handleOutside);
  }, []);

  useEffect(() => {
    const keyword = query.trim();
    if (!keyword) {
      setResults([]);
      setHasSearched(false);
      setIsSearching(false);
      setDropdownOpen(false);
      return;
    }

    let cancelled = false;
    setIsSearching(true);
    setDropdownOpen(true);

    const timer = window.setTimeout(() => {
      void (async () => {
        try {
          const items = await searchCities(keyword, preferences, isZh);
          if (!cancelled) {
            setResults(items);
            setHasSearched(true);
          }
        } catch {
          if (!cancelled) {
            setResults([]);
            setHasSearched(true);
          }
        } finally {
          if (!cancelled) {
            setIsSearching(false);
          }
        }
      })();
    }, 300);

    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [query, preferences, isZh]);

  const handleSearch = async (e: React.FormEvent) => {
    e.preventDefault();
    const keyword = query.trim();
    if (!keyword) return;
    setIsSearching(true);
    setDropdownOpen(true);
    setStatus("");
    try {
      const items = await searchCities(keyword, preferences, isZh);
      setResults(items);
      setHasSearched(true);
    } catch {
      setStatus(
        t(
          isZh,
          "城市搜索暂时不可用，请稍后重试。",
          "City search is unavailable. Please try again later.",
        ),
      );
    } finally {
      setIsSearching(false);
    }
  };

  const handleUseCurrentLocation = async () => {
    setIsLocating(true);
    setStatus("");
    try {
      const loc = await locateCurrentCity(isZh);
      onAddAndSelectLocation(loc);
    } catch (err) {
      setStatus(getGeolocationErrorMessage(err, isZh));
    } finally {
      setIsLocating(false);
    }
  };

  const toggleSelect = (id: string) => {
    setSelectedIds((prev) => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  };

  const allSelected =
    savedLocations.length > 0 && selectedIds.size === savedLocations.length;
  const cannotDeleteAll =
    selectedIds.size > 0 && selectedIds.size >= savedLocations.length;

  const handleToggleSelectAll = () => {
    if (allSelected) {
      setSelectedIds(new Set());
    } else {
      setSelectedIds(new Set(savedLocations.map((l) => l.id)));
    }
  };

  const handleDeleteSelected = () => {
    if (selectedIds.size === 0 || cannotDeleteAll) return;
    onRemoveLocations(Array.from(selectedIds));
    setSelectedIds(new Set());
  };

  const handleMove = (index: number, delta: -1 | 1) => {
    const target = index + delta;
    if (target < 0 || target >= savedLocations.length) return;
    const next = [...savedLocations];
    const [item] = next.splice(index, 1);
    next.splice(target, 0, item);
    onReorderLocations(next);
  };

  const handleDropReorder = (targetId: string) => {
    if (!draggedId || draggedId === targetId) return;
    const fromIdx = savedLocations.findIndex((l) => l.id === draggedId);
    const toIdx = savedLocations.findIndex((l) => l.id === targetId);
    if (fromIdx === -1 || toIdx === -1) return;
    const next = [...savedLocations];
    const [moved] = next.splice(fromIdx, 1);
    next.splice(toIdx, 0, moved);
    onReorderLocations(next);
    setDraggedId(null);
    setDragOverId(null);
  };

  const cardSurface = isLightText
    ? "border-white/15 bg-slate-950/35 divide-white/10"
    : "border-slate-900/12 bg-white/60 divide-slate-900/10";

  const rowHover = isLightText ? "hover:bg-white/10" : "hover:bg-slate-900/6";

  const pillClass = isLightText
    ? "bg-white/12 text-white/90"
    : "bg-slate-900/10 text-slate-800";

  const toolbarBtnClass = isLightText
    ? "border-white/15 bg-white/10 text-white hover:bg-white/16"
    : "border-slate-900/15 bg-white/65 text-slate-900 hover:bg-white/85";

  return (
    <div className="flex flex-col space-y-6">
      {/* Compact Header & Toolbar */}
      <div className="flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
        <div className="flex items-center gap-2.5">
          <h1 className="text-3xl font-semibold tracking-tight">
            {t(isZh, "城市", "Cities")}
          </h1>
          <span
            className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ${pillClass}`}
          >
            {savedLocations.length}
          </span>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          {/* Search Input */}
          <div ref={searchBoxRef} className="relative w-full sm:w-60">
            <form onSubmit={(e) => void handleSearch(e)}>
              <div
                className={`flex items-center rounded-xl border px-3 py-2 backdrop-blur-md ${
                  isLightText
                    ? "border-white/15 bg-slate-950/45 text-white"
                    : "border-slate-900/15 bg-white/75 text-slate-900"
                }`}
              >
                <Search className="mr-2 h-3.5 w-3.5 shrink-0 opacity-70" />
                <input
                  ref={searchInputRef}
                  type="text"
                  value={query}
                  onFocus={() => {
                    if (query.trim()) setDropdownOpen(true);
                  }}
                  onKeyDown={(e) => {
                    if (e.key === "Escape") setDropdownOpen(false);
                  }}
                  onChange={(e) => setQuery(e.target.value)}
                  placeholder={t(isZh, "搜索城市", "Search cities")}
                  className="w-full bg-transparent text-xs placeholder-current/55 outline-none"
                />
                {isSearching && (
                  <Loader2 className="ml-1.5 h-3.5 w-3.5 shrink-0 animate-spin opacity-70" />
                )}
              </div>
            </form>

            {dropdownOpen && query.trim().length > 0 && (
              <div className="animate-dropdown-in absolute right-0 left-0 z-50 mt-1.5 max-h-64 overflow-y-auto rounded-xl border border-white/15 bg-slate-900/95 p-1 text-white shadow-2xl backdrop-blur-xl">
                {results.length > 0 ? (
                  results.map((item) => (
                    <button
                      key={item.id}
                      type="button"
                      onClick={() => {
                        onAddAndSelectLocation(item);
                        setResults([]);
                        setHasSearched(false);
                        setDropdownOpen(false);
                        setQuery("");
                      }}
                      className="flex w-full flex-col rounded-lg px-3 py-2 text-left transition-colors hover:bg-white/10"
                    >
                      <span className="text-xs font-semibold">
                        {item.displayName}
                      </span>
                      <span className="text-[11px] text-white/65">
                        {[item.administrativeArea, item.country]
                          .filter(Boolean)
                          .join(" · ")}
                      </span>
                    </button>
                  ))
                ) : isSearching ? (
                  <div className="flex items-center gap-2 px-3 py-2.5 text-xs text-white/70">
                    <Loader2 className="h-3.5 w-3.5 animate-spin" />
                    <span>{t(isZh, "正在搜索…", "Searching…")}</span>
                  </div>
                ) : hasSearched ? (
                  <div className="px-3 py-2.5 text-xs text-white/65">
                    {t(isZh, "没有找到匹配的城市", "No matching cities")}
                  </div>
                ) : null}
              </div>
            )}
          </div>

          {/* Locate Me */}
          <button
            type="button"
            disabled={isLocating}
            onClick={() => void handleUseCurrentLocation()}
            className={`inline-flex items-center gap-1.5 rounded-xl border px-3 py-2 text-xs font-semibold backdrop-blur-md transition-colors disabled:opacity-50 ${toolbarBtnClass}`}
          >
            {isLocating ? (
              <Loader2 className="h-3.5 w-3.5 animate-spin" />
            ) : (
              <Navigation className="h-3.5 w-3.5" />
            )}
            <span>
              {isLocating
                ? t(isZh, "定位中…", "Locating…")
                : t(isZh, "定位", "Locate")}
            </span>
          </button>

          {/* Refresh All */}
          <button
            type="button"
            disabled={isRefreshingAll}
            onClick={() => void loadAll(true)}
            className={`inline-flex items-center gap-1.5 rounded-xl border px-3 py-2 text-xs font-semibold backdrop-blur-md transition-colors disabled:opacity-50 ${toolbarBtnClass}`}
          >
            <RefreshCw
              className={`h-3.5 w-3.5 ${isRefreshingAll ? "animate-spin" : ""}`}
            />
            <span>{t(isZh, "全部刷新", "Refresh all")}</span>
          </button>

          {/* Batch Manage Toggle */}
          {savedLocations.length > 1 && (
            <button
              type="button"
              onClick={() => {
                setIsManaging((v) => !v);
                setSelectedIds(new Set());
              }}
              className={`inline-flex items-center gap-1.5 rounded-xl border px-3 py-2 text-xs font-semibold backdrop-blur-md transition-colors ${
                isManaging
                  ? "border-sky-400/75 bg-sky-500/25 text-white"
                  : toolbarBtnClass
              }`}
            >
              <CheckSquare className="h-3.5 w-3.5" />
              <span>
                {isManaging
                  ? t(isZh, "完成", "Done")
                  : t(isZh, "管理", "Manage")}
              </span>
            </button>
          )}
        </div>
      </div>

      {(isSearching || status) && (
        <div className="text-xs opacity-85">
          {isSearching ? t(isZh, "正在搜索城市…", "Searching cities…") : status}
        </div>
      )}

      {/* Batch Action Bar */}
      {isManaging && (
        <div
          className={`animate-fade-up flex flex-wrap items-center justify-between gap-3 rounded-2xl border px-4 py-3 backdrop-blur-xl sm:px-5 ${cardSurface}`}
        >
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={handleToggleSelectAll}
              className={`rounded-lg border px-3 py-1.5 text-xs font-semibold transition-colors ${toolbarBtnClass}`}
            >
              {allSelected
                ? t(isZh, "取消全选", "Deselect all")
                : t(isZh, "全选", "Select all")}
            </button>
            <span className="text-xs font-medium opacity-80">
              {t(
                isZh,
                `已选 ${selectedIds.size} 项`,
                `${selectedIds.size} selected`,
              )}
            </span>
            {cannotDeleteAll && (
              <span className="text-xs text-amber-300">
                {t(isZh, "至少保留 1 个城市", "Keep at least 1 city")}
              </span>
            )}
          </div>

          <button
            type="button"
            disabled={selectedIds.size === 0 || cannotDeleteAll}
            onClick={handleDeleteSelected}
            className="inline-flex items-center gap-1.5 rounded-lg border border-red-400/40 bg-red-500/25 px-3 py-1.5 text-xs font-semibold text-red-100 transition-colors hover:bg-red-500/40 disabled:opacity-40"
          >
            <Trash2 className="h-3.5 w-3.5" />
            <span>{t(isZh, "删除所选", "Delete selected")}</span>
          </button>
        </div>
      )}

      {/* Live Weather List */}
      <div
        className={`divide-y overflow-hidden rounded-2xl border backdrop-blur-xl ${cardSurface}`}
      >
        {savedLocations.map((loc, index) => {
          const state = rows[loc.id];
          const snap = state?.snapshot;
          const current = snap?.current;
          const today = snap?.daily[0];
          const isCurrent = loc.id === activeLocationId;
          const isSelected = selectedIds.has(loc.id);
          const isDropTarget = dragOverId === loc.id && draggedId !== loc.id;

          return (
            <div
              key={loc.id}
              draggable={isManaging}
              onDragStart={(e) => {
                if (!isManaging) return;
                setDraggedId(loc.id);
                e.dataTransfer.effectAllowed = "move";
                e.dataTransfer.setData("text/plain", loc.id);
              }}
              onDragOver={(e) => {
                if (!isManaging || !draggedId || draggedId === loc.id) return;
                e.preventDefault();
                e.dataTransfer.dropEffect = "move";
                setDragOverId(loc.id);
              }}
              onDragLeave={() => {
                if (dragOverId === loc.id) setDragOverId(null);
              }}
              onDrop={(e) => {
                if (!isManaging) return;
                e.preventDefault();
                handleDropReorder(loc.id);
              }}
              onDragEnd={() => {
                setDraggedId(null);
                setDragOverId(null);
              }}
              style={{ animationDelay: `${index * 35}ms` }}
              className={`animate-fade-up flex items-center justify-between gap-2 px-4 py-3.5 transition-colors sm:px-5 ${rowHover} ${
                isDropTarget
                  ? isLightText
                    ? "bg-sky-400/15 ring-1 ring-inset ring-sky-300/60"
                    : "bg-sky-500/12 ring-1 ring-inset ring-sky-600/50"
                  : ""
              } ${draggedId === loc.id ? "opacity-55" : ""}`}
            >
              <button
                type="button"
                onClick={() =>
                  isManaging ? toggleSelect(loc.id) : onSelectLocation(loc)
                }
                className="flex min-w-0 flex-1 items-center justify-between gap-4 text-left"
              >
                {/* Left: Drag handle + Checkbox (when managing) + City & Condition */}
                <div className="flex min-w-0 flex-1 items-center gap-3">
                  {isManaging && (
                    <>
                      <GripVertical
                        className="h-4 w-4 shrink-0 cursor-grab opacity-55 active:cursor-grabbing"
                        aria-hidden="true"
                      />
                      <span
                        className={`flex h-5 w-5 shrink-0 items-center justify-center rounded-md border transition-colors ${
                          isSelected
                            ? "border-sky-400 bg-sky-500 text-white"
                            : isLightText
                              ? "border-white/30 bg-white/5"
                              : "border-slate-900/25 bg-white/50"
                        }`}
                      >
                        {isSelected && <Check className="h-3.5 w-3.5" />}
                      </span>
                    </>
                  )}

                  <div className="min-w-0 flex-1">
                    <div className="flex items-center gap-2">
                      <span className="truncate text-base font-semibold">
                        {loc.displayName}
                      </span>
                      {loc.isDeviceLocation && (
                        <Navigation className="h-3.5 w-3.5 shrink-0 opacity-75" />
                      )}
                      {isCurrent && (
                        <span
                          className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[10px] font-semibold ${pillClass}`}
                        >
                          <Check className="h-2.5 w-2.5" />
                          {t(isZh, "当前", "Active")}
                        </span>
                      )}
                      {loc.pwsStationId && (
                        <span
                          className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[10px] font-semibold ${pillClass}`}
                          title={loc.pwsStationName ?? loc.pwsStationId}
                        >
                          <Radio className="h-2.5 w-2.5" />
                          {loc.pwsStationId}
                        </span>
                      )}
                    </div>
                    <div className="mt-0.5 flex flex-wrap items-center gap-x-2 gap-y-0.5 text-xs opacity-75">
                      <span>
                        {current
                          ? current.description
                          : state?.error
                            ? t(isZh, "天气暂不可用", "Unavailable")
                            : t(isZh, "正在更新…", "Updating…")}
                      </span>
                      {current && (
                        <span>· {current.observedAt.slice(11, 16)}</span>
                      )}
                    </div>
                  </div>
                </div>

                {/* Middle: Compact Current Metrics */}
                {current && (
                  <div className="hidden items-center gap-5 text-xs opacity-80 md:flex">
                    <span
                      className="inline-flex items-center gap-1"
                      title={t(isZh, "湿度", "Humidity")}
                    >
                      <Droplets className="h-3.5 w-3.5 opacity-70" />
                      {current.humidityPercent}%
                    </span>
                    {current.windSpeedKmh !== undefined && (
                      <span
                        className="inline-flex items-center gap-1"
                        title={t(isZh, "风速", "Wind")}
                      >
                        <Wind className="h-3.5 w-3.5 opacity-70" />
                        {formatWindSpeed(
                          current.windSpeedKmh,
                          preferences.windSpeedUnit,
                          isZh,
                        )}
                      </span>
                    )}
                    {current.pressureHpa !== undefined && (
                      <span
                        className="inline-flex items-center gap-1"
                        title={t(isZh, "气压", "Pressure")}
                      >
                        <Gauge className="h-3.5 w-3.5 opacity-70" />
                        {formatPressure(
                          current.pressureHpa,
                          preferences.pressureUnit,
                        )}
                      </span>
                    )}
                  </div>
                )}

                {/* Right: Icon + Temp + Hi/Lo */}
                <div className="flex shrink-0 items-center gap-3">
                  {current && (
                    <img
                      src={getWeatherIconPath(current.condition, current.isDay)}
                      alt={current.description}
                      className="h-9 w-9"
                    />
                  )}
                  <div className="w-20 text-right">
                    <div className="text-2xl leading-none font-semibold">
                      {current
                        ? formatTemperature(
                            current.temperatureCelsius,
                            preferences.temperatureUnit,
                          )
                        : "--°"}
                    </div>
                    {today && (
                      <div className="mt-1 text-[11px] opacity-70">
                        {formatTemperatureRange(
                          today.minTempCelsius,
                          today.maxTempCelsius,
                          preferences.temperatureUnit,
                        )}
                      </div>
                    )}
                  </div>
                </div>
              </button>

              {isManaging ? (
                <div className="ml-1 flex shrink-0 items-center gap-1">
                  <button
                    type="button"
                    disabled={index === 0}
                    onClick={() => handleMove(index, -1)}
                    className="flex h-8 w-8 items-center justify-center rounded-lg opacity-70 transition-opacity hover:bg-white/10 hover:opacity-100 disabled:opacity-25"
                    aria-label={t(isZh, "上移", "Move up")}
                    title={t(isZh, "上移", "Move up")}
                  >
                    <ArrowUp className="h-3.5 w-3.5" />
                  </button>
                  <button
                    type="button"
                    disabled={index === savedLocations.length - 1}
                    onClick={() => handleMove(index, 1)}
                    className="flex h-8 w-8 items-center justify-center rounded-lg opacity-70 transition-opacity hover:bg-white/10 hover:opacity-100 disabled:opacity-25"
                    aria-label={t(isZh, "下移", "Move down")}
                    title={t(isZh, "下移", "Move down")}
                  >
                    <ArrowDown className="h-3.5 w-3.5" />
                  </button>
                </div>
              ) : (Boolean(preferences.wuPwsApiKey.trim()) ||
                  Boolean(loc.pwsStationId) ||
                  savedLocations.length > 1) ? (
                <div className="ml-1 flex shrink-0 items-center gap-1">
                  {(Boolean(preferences.wuPwsApiKey.trim()) ||
                    Boolean(loc.pwsStationId)) && (
                    <button
                      type="button"
                      onClick={() => setEditingPwsLocation(loc)}
                      className={`flex h-8 w-8 items-center justify-center rounded-lg transition-opacity hover:bg-white/10 ${
                        loc.pwsStationId
                          ? "text-sky-300 opacity-95"
                          : "opacity-55 hover:opacity-100"
                      }`}
                      aria-label={t(isZh, "选择 PWS 气象站", "Select PWS station")}
                      title={t(isZh, "个人气象站 (PWS)", "PWS Station")}
                    >
                      <Radio className="h-3.5 w-3.5" />
                    </button>
                  )}
                  {savedLocations.length > 1 && (
                    <button
                      type="button"
                      onClick={() => onRemoveLocation(loc.id)}
                      className="flex h-8 w-8 items-center justify-center rounded-lg opacity-55 transition-opacity hover:bg-white/10 hover:opacity-100"
                      aria-label={t(isZh, "移除已保存城市", "Remove saved city")}
                      title={t(isZh, "移除", "Remove")}
                    >
                      <Trash2 className="h-3.5 w-3.5" />
                    </button>
                  )}
                </div>
              ) : null}
            </div>
          );
        })}
      </div>

      {editingPwsLocation && (
        <PwsStationModal
          location={editingPwsLocation}
          wuPwsApiKey={preferences.wuPwsApiKey}
          isZh={isZh}
          onCancel={() => setEditingPwsLocation(null)}
          onSave={(stationId, stationName) => {
            onUpdateLocationPws(editingPwsLocation.id, stationId, stationName);
            setEditingPwsLocation(null);
          }}
        />
      )}
    </div>
  );
}
