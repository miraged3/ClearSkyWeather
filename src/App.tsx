import { useCallback, useEffect, useState } from "react";
import { invoke } from "@tauri-apps/api/core";
import type {
  AppPreferences,
  WeatherAlert,
  WeatherLocation,
  WeatherSnapshot,
} from "./types/weather";
import {
  loadActiveLocationId,
  loadPreferences,
  loadSavedLocations,
  saveActiveLocationId,
  savePreferences,
  saveSavedLocations,
} from "./services/preferences";
import {
  getCachedWeather,
  getEffectiveProviderId,
  getWeather,
} from "./services/weatherFacade";
import {
  isPlaceholderLocationName,
  reverseGeocodeCoordinates,
} from "./services/geolocation";
import { getWeatherBackgroundPath } from "./utils/formatters";
import { resolveIsZh, t } from "./i18n/strings";
import { BackgroundLayer } from "./components/BackgroundLayer";
import { ShellLayout, type NavTab } from "./components/ShellLayout";
import { HomePage } from "./components/HomePage";
import { CitiesPage } from "./components/CitiesPage";
import { SettingsPage } from "./components/SettingsPage";
import { AlertDetailView } from "./components/AlertDetailView";

export function App() {
  const [preferences, setPreferences] = useState<AppPreferences>(() =>
    loadPreferences(),
  );
  const [savedLocations, setSavedLocations] = useState<WeatherLocation[]>(() =>
    loadSavedLocations(),
  );
  const [activeLocationId, setActiveLocationId] = useState<string>(() =>
    loadActiveLocationId(),
  );
  const [activeTab, setActiveTab] = useState<NavTab>("home");
  const [selectedAlert, setSelectedAlert] = useState<WeatherAlert | null>(null);
  const [snapshot, setSnapshot] = useState<WeatherSnapshot | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [isStale, setIsStale] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [isLightText, setIsLightText] = useState(true);
  const [homeRefreshKey, setHomeRefreshKey] = useState(0);

  const isZh = resolveIsZh(preferences.language);
  const activeLocation =
    savedLocations.find((l) => l.id === activeLocationId) ?? savedLocations[0];
  const effectiveProvider = getEffectiveProviderId(preferences);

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
      forceRefresh = false,
      signal?: AbortSignal,
    ) => {
      const cached = getCachedWeather(loc, preferences);
      if (cached) {
        setSnapshot(cached);
      }

      if (forceRefresh) {
        void resolvePendingLocationName(loc, signal);
      }

      setIsLoading(true);
      setError(null);
      try {
        const res = await getWeather(loc, preferences, isZh, {
          forceRefresh,
          signal,
        });
        setSnapshot(res.snapshot);
        setIsStale(res.isStale);
        if (forceRefresh) {
          setHomeRefreshKey((n) => n + 1);
        }
      } catch (err) {
        if ((err as Error).name !== "AbortError") {
          setIsStale(false);
          setError(
            t(
              isZh,
              "天气暂时无法更新，请稍后重试。",
              "Weather could not be updated. Please try again later.",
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
    if (!activeLocation) return;
    const cached = getCachedWeather(activeLocation, preferences);
    if (cached) {
      setSnapshot(cached);
    }
    if (!preferences.refreshOnStartup && cached) {
      return;
    }
    const controller = new AbortController();
    void loadWeather(activeLocation, false, controller.signal);
    return () => controller.abort();
  }, [activeLocation, effectiveProvider, isZh]);

  const updatePreferences = (patch: Partial<AppPreferences>) => {
    setPreferences((prev) => {
      const next = { ...prev, ...patch };
      savePreferences(next);
      return next;
    });
  };

  useEffect(() => {
    if (typeof window !== "undefined" && "__TAURI_INTERNALS__" in window) {
      void invoke("set_minimize_to_tray", {
        enabled: preferences.minimizeToTray,
      }).catch(() => {});
    }
  }, [preferences.minimizeToTray]);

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

  const handleAddAndSelectLocation = (loc: WeatherLocation) => {
    setSavedLocations((prev) => {
      const exists = prev.some((item) => item.id === loc.id);
      const next = exists
        ? prev.map((item) =>
            item.id === loc.id
              ? {
                  ...item,
                  displayName: loc.displayName,
                  administrativeArea:
                    loc.administrativeArea ?? item.administrativeArea,
                  country: loc.country ?? item.country,
                  isDeviceLocation: loc.isDeviceLocation ?? item.isDeviceLocation,
                }
              : item,
          )
        : [loc, ...prev];
      saveSavedLocations(next);
      return next;
    });
    handleSelectLocation(loc);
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
        condition={snapshot?.current.condition}
        isDay={snapshot?.current.isDay ?? true}
        windSpeedKmh={snapshot?.current.windSpeedKmh}
        precipitationMm={snapshot?.current.precipitationMm}
        cloudCoverPercent={snapshot?.current.cloudCoverPercent}
        animationsEnabled={preferences.weatherAnimationsEnabled}
        onContrastChange={setIsLightText}
      />
      <ShellLayout
        activeTab={activeTab}
        onNavigate={handleNavigate}
        isZh={isZh}
        isLightText={isLightText}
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
              refreshKey={homeRefreshKey}
              onRefresh={() => void loadWeather(activeLocation, true)}
              onToggleDailyView={(dailyView) => updatePreferences({ dailyView })}
              onSelectAlert={setSelectedAlert}
            />
          )
        )}
        {activeTab === "cities" && (
          <CitiesPage
            savedLocations={savedLocations}
            activeLocationId={activeLocation.id}
            preferences={preferences}
            isZh={isZh}
            isLightText={isLightText}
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
