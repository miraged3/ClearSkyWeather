import { useCallback, useEffect, useRef, useState } from "react";
import { invoke } from "@tauri-apps/api/core";
import { listen } from "@tauri-apps/api/event";
import type {
  AppPreferences,
  WeatherAlert,
  WeatherLocation,
  WeatherSnapshot,
} from "./types/weather";
import {
  extractLegacyStoredData,
  loadActiveLocationId,
  loadPreferences,
  loadSavedLocations,
  saveActiveLocationId,
  savePreferences,
  saveSavedLocations,
} from "./services/preferences";
import {
  clearCustomBackground,
  loadCustomBackground,
  saveCustomBackground,
} from "./services/backgroundStorage";
import { loadAllSecrets, saveSecret } from "./services/secrets";
import { logError, logInfo } from "./services/logger";
import { notifyNewWeatherAlerts } from "./services/notifications";
import {
  getCachedWeather,
  getCachedWeatherEntry,
  getEffectiveProviderId,
  getWeather,
} from "./services/weatherFacade";
import {
  getGeolocationErrorMessage,
  isPlaceholderLocationName,
  locateCurrentCity,
  reverseGeocodeCoordinates,
} from "./services/geolocation";
import {
  formatTemperature,
  getWeatherBackgroundPath,
} from "./utils/formatters";
import { resolveIsZh, t } from "./i18n/strings";
import { BackgroundLayer } from "./components/BackgroundLayer";
import { ShellLayout, type NavTab } from "./components/ShellLayout";
import { HomePage } from "./components/HomePage";
import { WeatherMapPage } from "./components/WeatherMapPage";
import { CitiesPage } from "./components/CitiesPage";
import { SettingsPage } from "./components/SettingsPage";
import { AlertDetailView } from "./components/AlertDetailView";
import { isDarkBasemapStyle, type MapBasemapStyle } from "./services/radar";

const BACKGROUND_REFRESH_INTERVAL_MS = 10 * 60 * 1000;

let storageHydrationPromise: Promise<{
  qweatherApiKey: string;
  wuPwsApiKey: string;
  customBackgroundDataUrl?: string;
}> | null = null;

function hydratePersistentStorageOnce() {
  if (!storageHydrationPromise) {
    storageHydrationPromise = (async () => {
      const legacy = extractLegacyStoredData();
      let migratedOk = true;
      if (legacy.qweatherApiKey) {
        const ok = await saveSecret("qweatherApiKey", legacy.qweatherApiKey);
        if (!ok) migratedOk = false;
      }
      if (legacy.wuPwsApiKey) {
        const ok = await saveSecret("wuPwsApiKey", legacy.wuPwsApiKey);
        if (!ok) migratedOk = false;
      }
      if (legacy.customBackgroundDataUrl) {
        await saveCustomBackground(legacy.customBackgroundDataUrl);
      }
      if (
        migratedOk &&
        (legacy.qweatherApiKey ||
          legacy.wuPwsApiKey ||
          legacy.customBackgroundDataUrl)
      ) {
        savePreferences(loadPreferences());
      }

      const [secrets, customBg] = await Promise.all([
        loadAllSecrets(),
        loadCustomBackground(),
      ]);

      logInfo(
        "startup",
        `Storage hydrated (qwKeyLen=${secrets.qweatherApiKey.length}, pwsKeyLen=${secrets.wuPwsApiKey.length}, hasCustomBg=${Boolean(customBg)})`,
      );

      return {
        qweatherApiKey: secrets.qweatherApiKey || legacy.qweatherApiKey || "",
        wuPwsApiKey: secrets.wuPwsApiKey || legacy.wuPwsApiKey || "",
        customBackgroundDataUrl: customBg ?? legacy.customBackgroundDataUrl,
      };
    })();
  }
  return storageHydrationPromise;
}

function isTauriRuntime(): boolean {
  return typeof window !== "undefined" && "__TAURI_INTERNALS__" in window;
}

function upsertLocationList(
  prev: WeatherLocation[],
  loc: WeatherLocation,
): { next: WeatherLocation[]; resolvedLoc: WeatherLocation; replacedId?: string } {
  if (loc.isDeviceLocation) {
    const existingIdx = prev.findIndex((item) => item.isDeviceLocation);
    if (existingIdx !== -1) {
      const existing = prev[existingIdx];
      const merged: WeatherLocation = {
        ...loc,
        pwsStationId: loc.pwsStationId ?? existing.pwsStationId,
        pwsStationName: loc.pwsStationName ?? existing.pwsStationName,
      };
      const next = prev.map((item, idx) => (idx === existingIdx ? merged : item));
      return {
        next,
        resolvedLoc: merged,
        replacedId: existing.id !== loc.id ? existing.id : undefined,
      };
    }
    return { next: [loc, ...prev], resolvedLoc: loc };
  }

  const exists = prev.some((item) => item.id === loc.id);
  if (exists) {
    let resolvedLoc = loc;
    const next = prev.map((item) => {
      if (item.id !== loc.id) return item;
      resolvedLoc = {
        ...item,
        displayName: loc.displayName,
        administrativeArea: loc.administrativeArea ?? item.administrativeArea,
        country: loc.country ?? item.country,
        providerLocationId: loc.providerLocationId ?? item.providerLocationId,
        isDeviceLocation: loc.isDeviceLocation ?? item.isDeviceLocation,
      };
      return resolvedLoc;
    });
    return { next, resolvedLoc };
  }

  return { next: [loc, ...prev], resolvedLoc: loc };
}

export function App() {
  const [preferences, setPreferences] = useState<AppPreferences>(() =>
    loadPreferences(),
  );
  const isZh = resolveIsZh(preferences.language);
  const [savedLocations, setSavedLocations] = useState<WeatherLocation[]>(() =>
    loadSavedLocations(resolveIsZh(loadPreferences().language)),
  );
  const [activeLocationId, setActiveLocationId] = useState<string>(() =>
    loadActiveLocationId(resolveIsZh(loadPreferences().language)),
  );
  const [storageReady, setStorageReady] = useState(false);
  const [activeTab, setActiveTab] = useState<NavTab>("home");
  const [selectedAlert, setSelectedAlert] = useState<WeatherAlert | null>(null);
  const [snapshot, setSnapshot] = useState<WeatherSnapshot | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [isStale, setIsStale] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [isLightText, setIsLightText] = useState(true);
  const [mapBasemap, setMapBasemap] = useState<MapBasemapStyle>("dark");
  const [homeRefreshKey, setHomeRefreshKey] = useState(0);
  const [citySearchFocusKey, setCitySearchFocusKey] = useState(0);

  const hasCompletedStartupRef = useRef(false);
  const prevCredSigRef = useRef<string | null>(null);

  const activeLocation =
    savedLocations.find((l) => l.id === activeLocationId) ?? savedLocations[0];
  const effectiveProvider = getEffectiveProviderId(preferences);

  // Hydrate secrets (OS credential vault) & custom background (IndexedDB), and migrate legacy localStorage data
  useEffect(() => {
    let cancelled = false;
    void hydratePersistentStorageOnce().then((hydrated) => {
      if (!cancelled) {
        setPreferences((prev) => ({
          ...prev,
          qweatherApiKey: hydrated.qweatherApiKey || prev.qweatherApiKey,
          wuPwsApiKey: hydrated.wuPwsApiKey || prev.wuPwsApiKey,
          customBackgroundDataUrl:
            hydrated.customBackgroundDataUrl ?? prev.customBackgroundDataUrl,
        }));
        setStorageReady(true);
      }
    });

    return () => {
      cancelled = true;
    };
  }, []);

  const resolvePendingLocationName = useCallback(
    async (loc: WeatherLocation, signal?: AbortSignal) => {
      if (!loc.isDeviceLocation || !isPlaceholderLocationName(loc.displayName)) {
        return;
      }

      const resolved = await reverseGeocodeCoordinates(
        loc.latitude,
        loc.longitude,
        isZh,
        signal,
      );
      if (signal?.aborted || !resolved) return;

      setSavedLocations((prev) => {
        let changed = false;
        const next = prev.map((item) => {
          if (
            item.id === loc.id &&
            isPlaceholderLocationName(item.displayName)
          ) {
            changed = true;
            return {
              ...item,
              displayName: resolved.displayName,
              administrativeArea:
                resolved.administrativeArea ?? item.administrativeArea,
              country: resolved.country ?? item.country,
            };
          }
          return item;
        });
        if (changed) {
          saveSavedLocations(next);
          return next;
        }
        return prev;
      });
    },
    [isZh],
  );

  const loadWeather = useCallback(
    async (
      loc: WeatherLocation,
      options?: {
        forceRefresh?: boolean;
        refreshDeviceLocation?: boolean;
        signal?: AbortSignal;
      },
    ) => {
      const forceRefresh = Boolean(options?.forceRefresh);
      const signal = options?.signal;
      let targetLoc = loc;

      if (options?.refreshDeviceLocation && loc.isDeviceLocation) {
        setIsLoading(true);
        setError(null);
        try {
          const freshLoc = await locateCurrentCity(isZh);
          if (signal?.aborted) return;
          setSavedLocations((prev) => {
            const { next, resolvedLoc } = upsertLocationList(prev, freshLoc);
            targetLoc = resolvedLoc;
            saveSavedLocations(next);
            return next;
          });
          setActiveLocationId(freshLoc.id);
          saveActiveLocationId(freshLoc.id);
          targetLoc = {
            ...freshLoc,
            pwsStationId: freshLoc.pwsStationId ?? loc.pwsStationId,
            pwsStationName: freshLoc.pwsStationName ?? loc.pwsStationName,
          };
        } catch (geoErr) {
          if (!signal?.aborted) {
            setIsLoading(false);
            setIsStale(false);
            setError(getGeolocationErrorMessage(geoErr, isZh));
          }
          return;
        }
      }

      const cachedEntry = getCachedWeatherEntry(targetLoc, preferences, isZh);
      if (!forceRefresh && cachedEntry) {
        setSnapshot(cachedEntry.snapshot);
      }

      if (forceRefresh) {
        void resolvePendingLocationName(targetLoc, signal);
      }

      setIsLoading(true);
      setError(null);
      try {
        const res = await getWeather(targetLoc, preferences, isZh, {
          forceRefresh,
          signal,
        });
        if (signal?.aborted) return;
        setSnapshot(res.snapshot);
        setIsStale(res.isStale);

        if (
          preferences.alertNotificationsEnabled &&
          res.snapshot.alerts &&
          res.snapshot.alerts.length > 0
        ) {
          void notifyNewWeatherAlerts(
            res.snapshot.location.displayName,
            res.snapshot.alerts,
            isZh,
          );
        }

        if (
          res.snapshot.timeZoneId &&
          res.snapshot.timeZoneId !== "auto" &&
          targetLoc.timeZoneId === "auto"
        ) {
          setSavedLocations((prev) => {
            let changed = false;
            const next = prev.map((item) => {
              if (item.id === targetLoc.id && item.timeZoneId === "auto") {
                changed = true;
                return { ...item, timeZoneId: res.snapshot.timeZoneId! };
              }
              return item;
            });
            if (changed) saveSavedLocations(next);
            return changed ? next : prev;
          });
        }

        if (forceRefresh) {
          setHomeRefreshKey((n) => n + 1);
        }
      } catch (err) {
        if ((err as Error).name !== "AbortError") {
          logError("app", `loadWeather failed for ${targetLoc.displayName}`, err);
          setIsStale(false);
          const detail = err instanceof Error && err.message ? ` (${err.message})` : "";
          setError(
            t(
              isZh,
              `天气暂时无法更新，请稍后重试。${detail}`,
              `Weather could not be updated. Please try again later.${detail}`,
            ),
          );
        }
      } finally {
        if (!signal?.aborted) {
          setIsLoading(false);
        }
      }
    },
    [isZh, preferences, resolvePendingLocationName],
  );

  useEffect(() => {
    if (
      !activeLocation ||
      !activeLocation.isDeviceLocation ||
      !isPlaceholderLocationName(activeLocation.displayName)
    ) {
      return;
    }
    const controller = new AbortController();
    void resolvePendingLocationName(activeLocation, controller.signal);
    return () => controller.abort();
  }, [
    activeLocation?.id,
    activeLocation?.isDeviceLocation,
    activeLocation?.displayName,
    activeLocation?.latitude,
    activeLocation?.longitude,
    resolvePendingLocationName,
  ]);

  useEffect(() => {
    if (!storageReady || !activeLocation) return;

    const credSig = [
      effectiveProvider,
      preferences.qweatherHost.trim(),
      preferences.qweatherApiKey.trim(),
      preferences.wuPwsApiKey.trim(),
      activeLocation.pwsStationId ?? "",
    ].join("|");
    const credsChanged =
      prevCredSigRef.current !== null && prevCredSigRef.current !== credSig;
    prevCredSigRef.current = credSig;

    const cachedEntry = getCachedWeatherEntry(activeLocation, preferences, isZh);
    setError(null);
    setIsStale(false);
    setSnapshot(cachedEntry && !credsChanged ? cachedEntry.snapshot : null);

    const isInitialStartup = !hasCompletedStartupRef.current;
    hasCompletedStartupRef.current = true;

    if (isInitialStartup && !preferences.refreshOnStartup && cachedEntry) {
      return;
    }

    if (!credsChanged && cachedEntry?.isFresh) {
      return;
    }

    const controller = new AbortController();
    if (credsChanged) {
      const timer = window.setTimeout(() => {
        void loadWeather(activeLocation, {
          forceRefresh: true,
          signal: controller.signal,
        });
      }, 350);
      return () => {
        window.clearTimeout(timer);
        controller.abort();
      };
    }

    void loadWeather(activeLocation, {
      forceRefresh: false,
      signal: controller.signal,
    });
    return () => controller.abort();
  }, [
    storageReady,
    activeLocation,
    effectiveProvider,
    isZh,
    preferences.qweatherHost,
    preferences.qweatherApiKey,
    preferences.wuPwsApiKey,
    preferences.refreshOnStartup,
  ]);

  // Periodic background refresh & visibility-wake refresh when minimized to tray
  useEffect(() => {
    if (!storageReady || !activeLocation) return;

    const refreshIfExpired = () => {
      if (document.visibilityState !== "visible") return;
      const fresh = getCachedWeather(activeLocation, preferences, isZh);
      if (!fresh) {
        void loadWeather(activeLocation);
      }
    };

    const timer = window.setInterval(() => {
      void loadWeather(activeLocation);
    }, BACKGROUND_REFRESH_INTERVAL_MS);

    document.addEventListener("visibilitychange", refreshIfExpired);
    return () => {
      window.clearInterval(timer);
      document.removeEventListener("visibilitychange", refreshIfExpired);
    };
  }, [storageReady, activeLocation, preferences, isZh, loadWeather]);

  // Global keyboard shortcuts (F5 / Ctrl+R -> refresh, Ctrl+F -> city search)
  useEffect(() => {
    const handleRefreshShortcut = () => {
      if (!activeLocation) return;
      setSelectedAlert(null);
      setActiveTab("home");
      void loadWeather(activeLocation, {
        forceRefresh: true,
        refreshDeviceLocation: Boolean(activeLocation.isDeviceLocation),
      });
    };

    const handleSearchShortcut = () => {
      setSelectedAlert(null);
      setActiveTab("cities");
      setCitySearchFocusKey((n) => n + 1);
    };

    window.addEventListener("clearsky:refresh", handleRefreshShortcut);
    window.addEventListener("clearsky:search", handleSearchShortcut);
    return () => {
      window.removeEventListener("clearsky:refresh", handleRefreshShortcut);
      window.removeEventListener("clearsky:search", handleSearchShortcut);
    };
  }, [activeLocation, loadWeather]);

  const updatePreferences = (patch: Partial<AppPreferences>) => {
    setPreferences((prev) => {
      const next = { ...prev, ...patch };
      savePreferences(next);
      return next;
    });

    if ("qweatherApiKey" in patch) {
      void saveSecret("qweatherApiKey", patch.qweatherApiKey ?? "");
    }
    if ("wuPwsApiKey" in patch) {
      void saveSecret("wuPwsApiKey", patch.wuPwsApiKey ?? "");
    }
    if ("customBackgroundDataUrl" in patch) {
      if (patch.customBackgroundDataUrl) {
        void saveCustomBackground(patch.customBackgroundDataUrl);
      } else {
        void clearCustomBackground();
      }
    }
  };

  useEffect(() => {
    if (isTauriRuntime()) {
      void invoke("set_minimize_to_tray", {
        enabled: preferences.minimizeToTray,
      }).catch(() => {});
    }
  }, [preferences.minimizeToTray]);

  useEffect(() => {
    if (!isTauriRuntime()) return;

    const cityName = activeLocation?.displayName ?? t(isZh, "晴空天气", "ClearSky Weather");
    const tooltip = snapshot
      ? `${cityName} · ${formatTemperature(snapshot.current.temperatureCelsius, preferences.temperatureUnit)} ${snapshot.current.description}`
      : isZh
        ? "晴空天气"
        : "ClearSky Weather";

    const cities = savedLocations.map((loc) => {
      const cachedSnap =
        loc.id === activeLocation?.id && snapshot
          ? snapshot
          : getCachedWeather(loc, preferences, isZh);
      const label = cachedSnap
        ? `${loc.displayName} · ${formatTemperature(cachedSnap.current.temperatureCelsius, preferences.temperatureUnit)}`
        : loc.displayName;
      return { id: loc.id, label };
    });

    void invoke("update_tray_weather", {
      isZh,
      tooltip,
      cities,
      activeCityId: activeLocation?.id ?? "",
    }).catch(() => {});
  }, [
    isZh,
    snapshot,
    savedLocations,
    activeLocation?.id,
    activeLocation?.displayName,
    preferences,
  ]);

  useEffect(() => {
    if (!isTauriRuntime()) return;
    let unlistenRefresh: (() => void) | undefined;
    let unlistenSelectCity: (() => void) | undefined;
    let disposed = false;

    void (async () => {
      const u1 = await listen("tray:refresh", () => {
        if (!activeLocation) return;
        void loadWeather(activeLocation, {
          forceRefresh: true,
          refreshDeviceLocation: Boolean(activeLocation.isDeviceLocation),
        });
      });
      if (disposed) {
        u1();
        return;
      }
      unlistenRefresh = u1;

      const u2 = await listen<string>("tray:select-city", (event) => {
        const target = savedLocations.find((l) => l.id === event.payload);
        if (target) {
          setActiveLocationId(target.id);
          saveActiveLocationId(target.id);
          setSelectedAlert(null);
        }
      });
      if (disposed) {
        u2();
        return;
      }
      unlistenSelectCity = u2;
    })();

    return () => {
      disposed = true;
      unlistenRefresh?.();
      unlistenSelectCity?.();
    };
  }, [activeLocation, savedLocations, loadWeather]);

  const handleNavigate = (tab: NavTab) => {
    setSelectedAlert(null);
    setActiveTab(tab);
  };

  const handleSelectLocation = (loc: WeatherLocation) => {
    setActiveLocationId(loc.id);
    saveActiveLocationId(loc.id);
    setSelectedAlert(null);
    setActiveTab("home");
  };

  const handleSelectMapLocation = (loc: WeatherLocation) => {
    setActiveLocationId(loc.id);
    saveActiveLocationId(loc.id);
    setSelectedAlert(null);
  };

  const handleAddAndSelectLocation = (loc: WeatherLocation) => {
    let targetLoc = loc;
    setSavedLocations((prev) => {
      const { next, resolvedLoc } = upsertLocationList(prev, loc);
      targetLoc = resolvedLoc;
      saveSavedLocations(next);
      return next;
    });
    handleSelectLocation(targetLoc);
  };

  const handleRemoveLocation = (id: string) => {
    setSavedLocations((prev) => {
      const next = prev.filter((item) => item.id !== id);
      if (next.length === 0) return prev;
      saveSavedLocations(next);
      if (id === activeLocationId) {
        setActiveLocationId(next[0].id);
        saveActiveLocationId(next[0].id);
      }
      return next;
    });
  };

  const handleRemoveLocations = (ids: string[]) => {
    const idSet = new Set(ids);
    setSavedLocations((prev) => {
      const next = prev.filter((item) => !idSet.has(item.id));
      if (next.length === 0) return prev;
      saveSavedLocations(next);
      if (idSet.has(activeLocationId)) {
        setActiveLocationId(next[0].id);
        saveActiveLocationId(next[0].id);
      }
      return next;
    });
  };

  const handleReorderLocations = (next: WeatherLocation[]) => {
    if (next.length === 0) return;
    setSavedLocations(next);
    saveSavedLocations(next);
  };

  const handleUpdateLocationPws = (
    locationId: string,
    stationId?: string,
    stationName?: string,
  ) => {
    setSavedLocations((prev) => {
      const next = prev.map((item) =>
        item.id === locationId
          ? { ...item, pwsStationId: stationId, pwsStationName: stationName }
          : item,
      );
      saveSavedLocations(next);
      return next;
    });
  };

  const backgroundUrl =
    preferences.customBackgroundDataUrl ??
    (snapshot
      ? getWeatherBackgroundPath(
          snapshot.current.condition,
          snapshot.current.isDay,
          preferences.weatherAnimationsEnabled,
        )
      : "/assets/sky-background.jpg");

  return (
    <>
      <BackgroundLayer
        imageUrl={backgroundUrl}
        theme={preferences.theme}
        condition={snapshot?.current.condition}
        isDay={snapshot?.current.isDay ?? true}
        windSpeedKmh={snapshot?.current.windSpeedKmh}
        precipitationMm={snapshot?.current.precipitationMm}
        cloudCoverPercent={snapshot?.current.cloudCoverPercent}
        animationsEnabled={
          preferences.weatherAnimationsEnabled && activeTab !== "map"
        }
        onContrastChange={setIsLightText}
      />
      <ShellLayout
        activeTab={activeTab}
        onNavigate={handleNavigate}
        isZh={isZh}
        isLightText={isLightText}
        isDarkMap={isDarkBasemapStyle(mapBasemap)}
      >
        {activeTab === "home" && activeLocation && (
          selectedAlert ? (
            <AlertDetailView
              alert={selectedAlert}
              isZh={isZh}
              isLightText={isLightText}
              onBack={() => setSelectedAlert(null)}
            />
          ) : (
            <HomePage
              location={activeLocation}
              snapshot={snapshot}
              preferences={preferences}
              isLoading={isLoading}
              isStale={isStale}
              error={error}
              isZh={isZh}
              isLightText={isLightText}
              refreshKey={homeRefreshKey}
              onRefresh={() =>
                void loadWeather(activeLocation, {
                  forceRefresh: true,
                  refreshDeviceLocation: Boolean(activeLocation.isDeviceLocation),
                })
              }
              onToggleDailyView={(dailyView) => updatePreferences({ dailyView })}
              onChangeAqiStandard={(aqiStandard) =>
                updatePreferences({ aqiStandard })
              }
              onSelectAlert={setSelectedAlert}
              onOpenMap={() => handleNavigate("map")}
            />
          )
        )}
        {activeTab === "map" && activeLocation && (
          <WeatherMapPage
            location={activeLocation}
            savedLocations={savedLocations}
            timeZoneId={snapshot?.timeZoneId}
            isZh={isZh}
            basemap={mapBasemap}
            onChangeBasemap={setMapBasemap}
            onSelectLocation={handleSelectMapLocation}
          />
        )}
        {activeTab === "cities" && (
          <CitiesPage
            savedLocations={savedLocations}
            activeLocationId={activeLocation.id}
            preferences={preferences}
            isZh={isZh}
            isLightText={isLightText}
            focusSearchTrigger={citySearchFocusKey}
            onSelectLocation={handleSelectLocation}
            onAddAndSelectLocation={handleAddAndSelectLocation}
            onRemoveLocation={handleRemoveLocation}
            onRemoveLocations={handleRemoveLocations}
            onReorderLocations={handleReorderLocations}
            onUpdateLocationPws={handleUpdateLocationPws}
          />
        )}
        {activeTab === "settings" && (
          <SettingsPage
            preferences={preferences}
            isZh={isZh}
            isLightText={isLightText}
            currentBackgroundUrl={backgroundUrl}
            onUpdatePreferences={updatePreferences}
          />
        )}
      </ShellLayout>
    </>
  );
}
