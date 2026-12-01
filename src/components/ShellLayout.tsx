import { useState, type ReactNode } from "react";
import { CloudSun, MapPin, Menu, Minus, Settings, Square, X } from "lucide-react";
import { getCurrentWindow } from "@tauri-apps/api/window";
import { t } from "../i18n/strings";

export type NavTab = "home" | "cities" | "settings";

interface ShellLayoutProps {
  activeTab: NavTab;
  onNavigate: (tab: NavTab) => void;
  isZh: boolean;
  isLightText: boolean;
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
  children,
}: ShellLayoutProps) {
  const [paneOpen, setPaneOpen] = useState(false);
  const inTauri = isTauriRuntime();

  const textTone = isLightText
    ? "text-white text-shadow-overlay"
    : "text-slate-900 text-shadow-overlay-dark";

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

  const navItems: Array<{ id: NavTab; label: string; icon: ReactNode }> = [
    { id: "home", label: t(isZh, "天气", "Weather"), icon: <CloudSun className="h-4 w-4" /> },
    { id: "cities", label: t(isZh, "城市", "Cities"), icon: <MapPin className="h-4 w-4" /> },
  ];

  return (
    <div className={`relative z-10 flex h-screen flex-col overflow-hidden ${textTone}`}>
      {/* Custom Title Bar */}
      <header
        data-tauri-drag-region
        className="flex h-8 shrink-0 items-center justify-between pl-3 select-none"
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
              className="flex h-8 w-11 items-center justify-center transition-colors hover:bg-white/10"
              aria-label="Minimize"
            >
              <Minus className="h-3.5 w-3.5" />
            </button>
            <button
              type="button"
              onClick={() => void handleWindowAction("maximize")}
              className="flex h-8 w-11 items-center justify-center transition-colors hover:bg-white/10"
              aria-label="Maximize"
            >
              <Square className="h-3 w-3" />
            </button>
            <button
              type="button"
              onClick={() => void handleWindowAction("close")}
              className="flex h-8 w-11 items-center justify-center transition-colors hover:bg-red-500/80 hover:text-white"
              aria-label="Close"
            >
              <X className="h-3.5 w-3.5" />
            </button>
          </div>
        )}
      </header>

      <div className="flex min-h-0 flex-1">
        {/* Collapsible Navigation Rail */}
        <aside
          className={`flex shrink-0 flex-col justify-between overflow-hidden py-2 transition-[width,background-color] duration-200 ease-out ${
            paneOpen
              ? "w-48 bg-black/25 backdrop-blur-md"
              : "w-12 bg-transparent"
          }`}
        >
          <div className="flex flex-col gap-1 px-1.5">
            <button
              type="button"
              onClick={() => setPaneOpen((v) => !v)}
              className="flex h-9 w-9 items-center justify-center rounded-md transition-colors hover:bg-white/12"
              aria-label={t(isZh, "切换导航栏", "Toggle navigation")}
            >
              <Menu className="h-4 w-4" />
            </button>

            {navItems.map((item) => {
              const active = activeTab === item.id;
              return (
                <button
                  key={item.id}
                  type="button"
                  onClick={() => onNavigate(item.id)}
                  className={`relative flex h-9 items-center gap-3 rounded-md px-2.5 text-sm font-medium transition-colors ${
                    active ? "bg-white/16" : "hover:bg-white/10"
                  }`}
                >
                  {active && (
                    <span className="absolute top-2 bottom-2 left-0 w-[3px] rounded-full bg-current" />
                  )}
                  <span className="shrink-0">{item.icon}</span>
                  {paneOpen && <span className="truncate">{item.label}</span>}
                </button>
              );
            })}
          </div>

          <div className="px-1.5">
            <button
              type="button"
              onClick={() => onNavigate("settings")}
              className={`relative flex h-9 w-full items-center gap-3 rounded-md px-2.5 text-sm font-medium transition-colors ${
                activeTab === "settings" ? "bg-white/16" : "hover:bg-white/10"
              }`}
            >
              {activeTab === "settings" && (
                <span className="absolute top-2 bottom-2 left-0 w-[3px] rounded-full bg-current" />
              )}
              <Settings className="h-4 w-4 shrink-0" />
              {paneOpen && (
                <span className="truncate">{t(isZh, "设置", "Settings")}</span>
              )}
            </button>
          </div>
        </aside>

        {/* Main Content */}
        <main className="min-w-0 flex-1 overflow-y-auto">
          <div
            key={activeTab}
            className="animate-page-enter mx-auto w-full max-w-[1120px] px-5 pt-6 pb-12 md:px-10 md:pt-9 md:pb-16"
          >
            {children}
          </div>
        </main>
      </div>
    </div>
  );
}
