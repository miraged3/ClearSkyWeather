import { useEffect, useRef, useState, type ReactNode } from "react";
import { CloudSun, Map, MapPin, Menu, Minus, Settings, Square, X } from "lucide-react";
import { getCurrentWindow } from "@tauri-apps/api/window";
import { t } from "../i18n/strings";

export type NavTab = "home" | "map" | "cities" | "settings";

interface ShellLayoutProps {
  activeTab: NavTab;
  onNavigate: (tab: NavTab) => void;
  isZh: boolean;
  isLightText: boolean;
  isDarkMap?: boolean;
  children: ReactNode;
}

function isTauriRuntime(): boolean {
  return typeof window !== "undefined" && "__TAURI_INTERNALS__" in window;
}

export function ShellLayout({
  activeTab,
  onNavigate,
  isZh,
  isLightText,
  isDarkMap = true,
  children,
}: ShellLayoutProps) {
  const [paneOpen, setPaneOpen] = useState(false);
  const [isMaximized, setIsMaximized] = useState(false);
  const asideRef = useRef<HTMLElement>(null);
  const inTauri = isTauriRuntime();

  useEffect(() => {
    if (!inTauri) return;
    let unlisten: (() => void) | undefined;
    let disposed = false;

    const syncMaximized = async () => {
      try {
        const win = getCurrentWindow();
        const max = await win.isMaximized();
        if (!disposed) setIsMaximized(max);
        unlisten = await win.onResized(async () => {
          try {
            const next = await win.isMaximized();
            if (!disposed) setIsMaximized(next);
          } catch {
            // Ignore resize check failure
          }
        });
      } catch {
        // Ignore outside Tauri runtime
      }
    };

    void syncMaximized();
    return () => {
      disposed = true;
      unlisten?.();
    };
  }, [inTauri]);

  useEffect(() => {
    if (!paneOpen) return;

    const handleMouseDown = (e: MouseEvent) => {
      if (asideRef.current && !asideRef.current.contains(e.target as Node)) {
        setPaneOpen(false);
      }
    };

    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        setPaneOpen(false);
      }
    };

    document.addEventListener("mousedown", handleMouseDown);
    document.addEventListener("keydown", handleKeyDown);
    return () => {
      document.removeEventListener("mousedown", handleMouseDown);
      document.removeEventListener("keydown", handleKeyDown);
    };
  }, [paneOpen]);

  const isMapTab = activeTab === "map";
  const effectiveLightText = isMapTab ? isDarkMap : isLightText;

  const textTone = effectiveLightText
    ? "text-white text-shadow-overlay"
    : "text-slate-900 text-shadow-overlay-dark";

  const titleBtnHover = effectiveLightText ? "hover:bg-white/12" : "hover:bg-slate-900/8";

  const handleWindowAction = async (action: "minimize" | "maximize" | "close") => {
    if (!inTauri) return;
    try {
      const win = getCurrentWindow();
      if (action === "minimize") await win.minimize();
      else if (action === "maximize") await win.toggleMaximize();
      else await win.close();
    } catch {
      // Ignore outside Tauri runtime
    }
  };

  const handleSelectTab = (tab: NavTab) => {
    onNavigate(tab);
    setPaneOpen(false);
  };

  const navItems: Array<{ id: NavTab; label: string; icon: ReactNode }> = [
    { id: "home", label: t(isZh, "天气", "Weather"), icon: <CloudSun className="h-4 w-4" /> },
    { id: "map", label: t(isZh, "地图", "Map"), icon: <Map className="h-4 w-4" /> },
    { id: "cities", label: t(isZh, "城市", "Cities"), icon: <MapPin className="h-4 w-4" /> },
  ];

  const asideSurface = paneOpen
    ? effectiveLightText
      ? isMapTab
        ? "w-40 border-white/15 bg-slate-950/78 backdrop-blur-xl shadow-2xl"
        : "w-40 border-white/18 bg-slate-950/42 backdrop-blur-xl shadow-2xl"
      : isMapTab
        ? "w-40 border-slate-900/12 bg-white/88 backdrop-blur-xl shadow-2xl"
        : "w-40 border-slate-900/12 bg-white/68 backdrop-blur-xl shadow-2xl"
    : isMapTab
      ? effectiveLightText
        ? "w-[46px] border-white/15 bg-slate-950/72 backdrop-blur-xl shadow-lg"
        : "w-[46px] border-slate-900/12 bg-white/84 backdrop-blur-xl shadow-lg"
      : "w-[46px] border-transparent bg-transparent shadow-none";

  const navBtnActive = effectiveLightText ? "bg-white/16" : "bg-slate-900/10";
  const navBtnHover = effectiveLightText ? "hover:bg-white/10" : "hover:bg-slate-900/6";
  const activePillColor = effectiveLightText ? "bg-sky-300" : "bg-sky-600";
  const dividerColor =
    paneOpen || isMapTab
      ? effectiveLightText
        ? "border-white/12"
        : "border-slate-900/10"
      : "border-transparent";

  return (
    <div className={`relative z-10 flex h-screen flex-col overflow-hidden ${textTone}`}>
      {/* Full-window map background layer */}
      {isMapTab && (
        <main className="animate-page-enter absolute inset-0 z-0 overflow-hidden">
          {children}
        </main>
      )}

      {/* Custom Title Bar */}
      <header
        data-tauri-drag-region
        className={`relative z-20 flex h-8 shrink-0 items-center justify-between pl-3 select-none transition-colors ${
          isMapTab
            ? effectiveLightText
              ? "bg-gradient-to-b from-slate-950/65 via-slate-950/30 to-transparent"
              : "bg-gradient-to-b from-white/80 via-white/40 to-transparent"
            : ""
        }`}
      >
        <div className="flex items-center gap-2">
          <img src="/assets/app-icon.png" alt="" className="h-4 w-4 rounded-sm" />
          <span className="text-xs font-medium opacity-90">
            {t(isZh, "晴空天气", "ClearSky Weather")}
          </span>
        </div>

        {inTauri && (
          <div className="flex items-center">
            <button
              type="button"
              onClick={() => void handleWindowAction("minimize")}
              className={`flex h-8 w-11 items-center justify-center transition-colors ${titleBtnHover}`}
              aria-label={t(isZh, "最小化", "Minimize")}
              title={t(isZh, "最小化", "Minimize")}
            >
              <Minus className="h-3.5 w-3.5" />
            </button>
            <button
              type="button"
              onClick={() => void handleWindowAction("maximize")}
              className={`flex h-8 w-11 items-center justify-center transition-colors ${titleBtnHover}`}
              aria-label={
                isMaximized
                  ? t(isZh, "向下还原", "Restore")
                  : t(isZh, "最大化", "Maximize")
              }
              title={
                isMaximized
                  ? t(isZh, "向下还原", "Restore")
                  : t(isZh, "最大化", "Maximize")
              }
            >
              {isMaximized ? (
                <svg
                  className="h-3 w-3"
                  viewBox="0 0 12 12"
                  fill="none"
                  stroke="currentColor"
                  strokeWidth="1.2"
                  aria-hidden="true"
                >
                  <rect x="2" y="4" width="6" height="6" rx="0.6" />
                  <path d="M4 4V2.6a.6.6 0 0 1 .6-.6H9.4a.6.6 0 0 1 .6.6v4.8a.6.6 0 0 1-.6.6H8" />
                </svg>
              ) : (
                <Square className="h-3 w-3" />
              )}
            </button>
            <button
              type="button"
              onClick={() => void handleWindowAction("close")}
              className="flex h-8 w-11 items-center justify-center transition-colors hover:bg-red-500/80 hover:text-white"
              aria-label={t(isZh, "关闭", "Close")}
              title={t(isZh, "关闭", "Close")}
            >
              <X className="h-3.5 w-3.5" />
            </button>
          </div>
        )}
      </header>

      <div
        className={`relative flex min-h-0 flex-1 ${
          isMapTab ? "pointer-events-none" : ""
        }`}
      >
        {/* Fixed rail spacer keeps <main> width & layout completely stable */}
        {!isMapTab && <div className="w-12 shrink-0" aria-hidden="true" />}

        {/* Floating Frosted-Glass Navigation Overlay */}
        <aside
          ref={asideRef}
          aria-label={t(isZh, "主导航", "Primary navigation")}
          className={`pointer-events-auto absolute z-30 flex flex-col justify-between overflow-hidden rounded-2xl border px-1.5 py-2 transition-[width,background-color,border-color,box-shadow] duration-200 ease-out motion-reduce:transition-none ${
            isMapTab ? "top-2 bottom-3.5 left-2.5" : "top-1 bottom-2.5 left-1.5"
          } ${asideSurface}`}
        >
          <div className="flex flex-col gap-1">
            <button
              type="button"
              onClick={() => setPaneOpen((v) => !v)}
              aria-expanded={paneOpen}
              aria-label={t(isZh, "切换导航栏", "Toggle navigation")}
              title={t(isZh, "切换导航栏", "Toggle navigation")}
              className={`relative flex h-9 w-full items-center rounded-xl transition-colors motion-reduce:transition-none ${navBtnHover}`}
            >
              <span className="flex h-9 w-8 shrink-0 items-center justify-center">
                <Menu className="h-4 w-4" />
              </span>
            </button>

            {navItems.map((item) => {
              const active = activeTab === item.id;
              return (
                <button
                  key={item.id}
                  type="button"
                  onClick={() => handleSelectTab(item.id)}
                  title={!paneOpen ? item.label : undefined}
                  aria-label={item.label}
                  className={`relative flex h-9 w-full items-center rounded-xl text-sm font-medium transition-colors motion-reduce:transition-none ${
                    active ? navBtnActive : navBtnHover
                  }`}
                >
                  {active && (
                    <span
                      className={`absolute top-1/2 left-0.5 h-4 w-[3px] -translate-y-1/2 rounded-full ${activePillColor}`}
                    />
                  )}
                  <span className="flex h-9 w-8 shrink-0 items-center justify-center">
                    {item.icon}
                  </span>
                  <span
                    aria-hidden={!paneOpen}
                    className={`pr-3 whitespace-nowrap transition-all duration-150 motion-reduce:transition-none ${
                      paneOpen
                        ? "translate-x-0 opacity-100"
                        : "pointer-events-none -translate-x-1 opacity-0"
                    }`}
                  >
                    {item.label}
                  </span>
                </button>
              );
            })}
          </div>

          <div
            className={`mt-2 border-t pt-2 transition-colors duration-200 motion-reduce:transition-none ${dividerColor}`}
          >
            <button
              type="button"
              onClick={() => handleSelectTab("settings")}
              title={!paneOpen ? t(isZh, "设置", "Settings") : undefined}
              aria-label={t(isZh, "设置", "Settings")}
              className={`relative flex h-9 w-full items-center rounded-xl text-sm font-medium transition-colors motion-reduce:transition-none ${
                activeTab === "settings" ? navBtnActive : navBtnHover
              }`}
            >
              {activeTab === "settings" && (
                <span
                  className={`absolute top-1/2 left-0.5 h-4 w-[3px] -translate-y-1/2 rounded-full ${activePillColor}`}
                />
              )}
              <span className="flex h-9 w-8 shrink-0 items-center justify-center">
                <Settings className="h-4 w-4" />
              </span>
              <span
                aria-hidden={!paneOpen}
                className={`pr-3 whitespace-nowrap transition-all duration-150 motion-reduce:transition-none ${
                  paneOpen
                    ? "translate-x-0 opacity-100"
                    : "pointer-events-none -translate-x-1 opacity-0"
                }`}
              >
                {t(isZh, "设置", "Settings")}
              </span>
            </button>
          </div>
        </aside>

        {/* Main Content (non-map pages) */}
        {!isMapTab && (
          <main className="min-w-0 flex-1 overflow-y-auto">
            <div
              key={activeTab}
              className="animate-page-enter mx-auto w-full max-w-[1120px] px-5 pt-6 pb-12 md:px-10 md:pt-9 md:pb-16"
            >
              {children}
            </div>
          </main>
        )}
      </div>
    </div>
  );
}
