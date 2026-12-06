import { useEffect, useRef, useState, type ChangeEvent, type ReactNode } from "react";
import { createPortal } from "react-dom";
import { invoke } from "@tauri-apps/api/core";
import {
  Bell,
  Check,
  ChevronDown,
  ChevronRight,
  Cloud,
  Eye,
  EyeOff,
  Gauge,
  Globe,
  Image as ImageIcon,
  Info,
  Minimize2,
  Power,
  Radio,
  RefreshCw,
  RotateCcw,
  SlidersHorizontal,
  Sparkles,
  SunMoon,
  Thermometer,
  Umbrella,
  Upload,
  Wind,
} from "lucide-react";
import type {
  AppLanguage,
  AppPreferences,
  AppTheme,
  PrecipitationUnit,
  PressureUnit,
  TemperatureUnit,
  WeatherProviderId,
  WindSpeedUnit,
} from "../types/weather";
import { normalizeQWeatherHost } from "../services/qweather";
import { requestNotificationAccess } from "../services/notifications";
import { t } from "../i18n/strings";
import { AboutPage } from "./AboutPage";
import { BackgroundCropModal } from "./BackgroundCropModal";

function isTauriRuntime(): boolean {
  return typeof window !== "undefined" && "__TAURI_INTERNALS__" in window;
}

interface SettingsPageProps {
  preferences: AppPreferences;
  isZh: boolean;
  isLightText: boolean;
  currentBackgroundUrl: string;
  onUpdatePreferences: (patch: Partial<AppPreferences>) => void;
}

export function SettingsPage({
  preferences,
  isZh,
  isLightText,
  currentBackgroundUrl,
  onUpdatePreferences,
}: SettingsPageProps) {
  const [pendingCropUrl, setPendingCropUrl] = useState<string | null>(null);
  const [uploadError, setUploadError] = useState<string | null>(null);
  const [showApiKey, setShowApiKey] = useState(false);
  const [showPwsKey, setShowPwsKey] = useState(false);
  const [showAbout, setShowAbout] = useState(false);
  const [autostartEnabled, setAutostartEnabled] = useState(false);
  const [autostartBusy, setAutostartBusy] = useState(false);
  const inTauri = isTauriRuntime();

  useEffect(() => {
    if (!inTauri) return;
    void invoke<boolean>("get_autostart_enabled")
      .then((enabled) => setAutostartEnabled(Boolean(enabled)))
      .catch(() => {});
  }, [inTauri]);

  const handleToggleAutostart = async (next: boolean) => {
    if (!inTauri || autostartBusy) return;
    setAutostartBusy(true);
    try {
      const actual = await invoke<boolean>("set_autostart_enabled", {
        enabled: next,
      });
      setAutostartEnabled(Boolean(actual));
    } catch {
      // Ignore autostart toggle failure
    } finally {
      setAutostartBusy(false);
    }
  };

  const handleBackgroundUpload = (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    e.target.value = "";
    if (!file) return;
    setUploadError(null);
    const MAX_BYTES = 15 * 1024 * 1024;
    if (file.size > MAX_BYTES) {
      setUploadError(
        t(
          isZh,
          "图片文件过大，请选择 15 MB 以内的图片。",
          "Image file is too large. Choose an image under 15 MB.",
        ),
      );
      return;
    }
    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === "string") {
        setPendingCropUrl(reader.result);
      }
    };
    reader.onerror = () => {
      setUploadError(
        t(
          isZh,
          "无法读取所选图片，请更换文件重试。",
          "Could not read the selected image.",
        ),
      );
    };
    reader.readAsDataURL(file);
  };

  const surfaceClass = isLightText
    ? "border-white/15 bg-slate-950/35 divide-white/10"
    : "border-slate-900/12 bg-white/60 divide-slate-900/10";

  const badgeClass = isLightText
    ? "bg-white/10 text-white/90"
    : "bg-slate-900/8 text-slate-800";

  const buttonClass = isLightText
    ? "border-white/15 bg-white/10 text-white hover:bg-white/18"
    : "border-slate-900/15 bg-slate-900/8 text-slate-900 hover:bg-slate-900/14";

  if (showAbout) {
    return (
      <AboutPage
        isZh={isZh}
        isLightText={isLightText}
        onBack={() => setShowAbout(false)}
      />
    );
  }

  return (
    <div className="mx-auto flex w-full max-w-3xl flex-col space-y-7">
      {/* Header */}
      <div>
        <h1 className="text-3xl font-semibold tracking-tight">
          {t(isZh, "设置", "Settings")}
        </h1>
      </div>

      {/* Display & Units */}
      <SettingsCard
        icon={<SlidersHorizontal className="h-3.5 w-3.5" />}
        title={t(isZh, "显示与单位", "Display & Units")}
        surfaceClass={surfaceClass}
      >
        <SettingItem
          icon={<Globe className="h-4 w-4" />}
          badgeClass={badgeClass}
          label={t(isZh, "应用语言", "App language")}
        >
          <SelectDropdown<AppLanguage>
            value={preferences.language}
            isLightText={isLightText}
            onChange={(language) => onUpdatePreferences({ language })}
            options={[
              { value: "system", label: t(isZh, "跟随系统", "System") },
              { value: "zh-CN", label: "简体中文" },
              { value: "en-US", label: "English" },
            ]}
          />
        </SettingItem>

        <SettingItem
          icon={<Thermometer className="h-4 w-4" />}
          badgeClass={badgeClass}
          label={t(isZh, "温度单位", "Temperature unit")}
        >
          <SegmentedControl<TemperatureUnit>
            value={preferences.temperatureUnit}
            isLightText={isLightText}
            onChange={(temperatureUnit) =>
              onUpdatePreferences({ temperatureUnit })
            }
            options={[
              { value: "celsius", label: "°C" },
              { value: "fahrenheit", label: "°F" },
            ]}
          />
        </SettingItem>

        <SettingItem
          icon={<Gauge className="h-4 w-4" />}
          badgeClass={badgeClass}
          label={t(isZh, "气压单位", "Pressure unit")}
        >
          <SegmentedControl<PressureUnit>
            value={preferences.pressureUnit}
            isLightText={isLightText}
            onChange={(pressureUnit) => onUpdatePreferences({ pressureUnit })}
            options={[
              { value: "hpa", label: "hPa" },
              { value: "inhg", label: "inHg" },
              { value: "both", label: "hPa · inHg" },
            ]}
          />
        </SettingItem>

        <SettingItem
          icon={<Wind className="h-4 w-4" />}
          badgeClass={badgeClass}
          label={t(isZh, "风速单位", "Wind speed unit")}
        >
          <SegmentedControl<WindSpeedUnit>
            value={preferences.windSpeedUnit}
            isLightText={isLightText}
            onChange={(windSpeedUnit) => onUpdatePreferences({ windSpeedUnit })}
            options={[
              { value: "kmh", label: "km/h" },
              { value: "ms", label: "m/s" },
              { value: "mph", label: "mph" },
              { value: "bft", label: t(isZh, "风级", "Bft") },
            ]}
          />
        </SettingItem>

        <SettingItem
          icon={<Umbrella className="h-4 w-4" />}
          badgeClass={badgeClass}
          label={t(isZh, "降水量单位", "Precipitation unit")}
        >
          <SegmentedControl<PrecipitationUnit>
            value={preferences.precipitationUnit}
            isLightText={isLightText}
            onChange={(precipitationUnit) =>
              onUpdatePreferences({ precipitationUnit })
            }
            options={[
              { value: "mm", label: "mm" },
              { value: "in", label: "in" },
            ]}
          />
        </SettingItem>
      </SettingsCard>

      {/* Appearance */}
      <SettingsCard
        icon={<ImageIcon className="h-3.5 w-3.5" />}
        title={t(isZh, "外观与背景", "Appearance")}
        surfaceClass={surfaceClass}
      >
        <SettingItem
          icon={<SunMoon className="h-4 w-4" />}
          badgeClass={badgeClass}
          label={t(isZh, "主题模式", "Theme")}
        >
          <SegmentedControl<AppTheme>
            value={preferences.theme}
            isLightText={isLightText}
            onChange={(theme) => onUpdatePreferences({ theme })}
            options={[
              { value: "system", label: t(isZh, "自适应", "Auto") },
              { value: "light", label: t(isZh, "浅色", "Light") },
              { value: "dark", label: t(isZh, "深色", "Dark") },
            ]}
          />
        </SettingItem>
        <SettingItem
          icon={<ImageIcon className="h-4 w-4" />}
          badgeClass={badgeClass}
          label={t(isZh, "背景图片", "Background image")}
        >
          <div className="flex flex-wrap items-center gap-3">
            <div
              className={`h-12 w-20 overflow-hidden rounded-lg ring-1 ${
                isLightText ? "ring-white/20" : "ring-slate-900/15"
              }`}
            >
              <img
                src={currentBackgroundUrl}
                alt=""
                className="h-full w-full object-cover"
              />
            </div>

            <label
              className={`inline-flex cursor-pointer items-center gap-1.5 rounded-lg border px-3 py-2 text-xs font-semibold transition-colors ${buttonClass}`}
            >
              <Upload className="h-3.5 w-3.5" />
              <span>{t(isZh, "选择图片", "Choose")}</span>
              <input
                type="file"
                accept="image/png,image/jpeg,image/webp"
                onChange={handleBackgroundUpload}
                className="hidden"
              />
            </label>

            {preferences.customBackgroundDataUrl && (
              <button
                type="button"
                onClick={() =>
                  onUpdatePreferences({ customBackgroundDataUrl: undefined })
                }
                className={`inline-flex items-center gap-1.5 rounded-lg border px-3 py-2 text-xs font-semibold transition-colors ${buttonClass}`}
              >
                <RotateCcw className="h-3.5 w-3.5" />
                <span>{t(isZh, "恢复默认", "Reset")}</span>
              </button>
            )}
          </div>
          {uploadError && (
            <p className="mt-2 text-[11px] text-amber-300">{uploadError}</p>
          )}
        </SettingItem>

        <SettingItem
          icon={<Sparkles className="h-4 w-4" />}
          badgeClass={badgeClass}
          label={t(isZh, "动态天气背景", "Dynamic weather effects")}
        >
          <ToggleSwitch
            checked={preferences.weatherAnimationsEnabled}
            isLightText={isLightText}
            label={t(isZh, "动态天气背景", "Dynamic weather effects")}
            onChange={(weatherAnimationsEnabled) =>
              onUpdatePreferences({ weatherAnimationsEnabled })
            }
          />
        </SettingItem>
      </SettingsCard>

      {/* Updates */}
      <SettingsCard
        icon={<RefreshCw className="h-3.5 w-3.5" />}
        title={t(isZh, "更新行为", "Updates")}
        surfaceClass={surfaceClass}
      >
        <SettingItem
          icon={<RefreshCw className="h-4 w-4" />}
          badgeClass={badgeClass}
          label={t(isZh, "启动时更新天气", "Update weather on startup")}
        >
          <ToggleSwitch
            checked={preferences.refreshOnStartup}
            isLightText={isLightText}
            label={t(isZh, "启动时更新天气", "Update weather on startup")}
            onChange={(refreshOnStartup) =>
              onUpdatePreferences({ refreshOnStartup })
            }
          />
        </SettingItem>

        <SettingItem
          icon={<Bell className="h-4 w-4" />}
          badgeClass={badgeClass}
          label={t(isZh, "气象预警通知", "Weather alert notifications")}
          description={t(
            isZh,
            "获取当前城市新气象预警时发送系统通知（需和风天气）。",
            "Send a system notification when new weather alerts arrive (QWeather).",
          )}
        >
          <ToggleSwitch
            checked={preferences.alertNotificationsEnabled}
            isLightText={isLightText}
            label={t(isZh, "气象预警通知", "Weather alert notifications")}
            onChange={(enabled) => {
              if (enabled) {
                void requestNotificationAccess().then((granted) => {
                  onUpdatePreferences({ alertNotificationsEnabled: granted });
                });
              } else {
                onUpdatePreferences({ alertNotificationsEnabled: false });
              }
            }}
          />
        </SettingItem>

        <SettingItem
          icon={<Minimize2 className="h-4 w-4" />}
          badgeClass={badgeClass}
          label={t(isZh, "关闭窗口时最小化到托盘", "Minimize to tray on close")}
        >
          <ToggleSwitch
            checked={preferences.minimizeToTray}
            isLightText={isLightText}
            label={t(
              isZh,
              "关闭窗口时最小化到托盘",
              "Minimize to tray on close",
            )}
            onChange={(minimizeToTray) =>
              onUpdatePreferences({ minimizeToTray })
            }
          />
        </SettingItem>

        {inTauri && (
          <SettingItem
            icon={<Power className="h-4 w-4" />}
            badgeClass={badgeClass}
            label={t(isZh, "开机自动启动", "Launch at startup")}
            description={t(
              isZh,
              "开机后静默启动并驻留系统托盘。",
              "Start silently in the system tray when you sign in.",
            )}
          >
            <ToggleSwitch
              checked={autostartEnabled}
              isLightText={isLightText}
              label={t(isZh, "开机自动启动", "Launch at startup")}
              onChange={(next) => void handleToggleAutostart(next)}
            />
          </SettingItem>
        )}
      </SettingsCard>

      {/* Weather Service */}
      {(() => {
        const providers: Array<{
          id: WeatherProviderId;
          label: string;
          badge: string;
          summary: string;
          requiresConfig: boolean;
        }> = [
          {
            id: "open-meteo",
            label: "Open-Meteo",
            badge: t(isZh, "免费 · 免密钥", "Free · No key"),
            summary: t(
              isZh,
              "免费开源气象服务，包含实况、预报与空气质量。",
              "Free open weather data with forecasts and AQI.",
            ),
            requiresConfig: false,
          },
          {
            id: "qweather",
            label: t(isZh, "和风天气", "QWeather"),
            badge: t(isZh, "支持预警 · 需密钥", "Alerts · API key"),
            summary: t(
              isZh,
              "高精度实况、空气质量与气象灾害预警。",
              "High-precision weather, AQI, and weather alerts.",
            ),
            requiresConfig: true,
          },
        ];

        const activeProvider =
          providers.find((p) => p.id === preferences.providerId) ?? providers[0];
        const isQWeatherConfigured =
          Boolean(normalizeQWeatherHost(preferences.qweatherHost)) &&
          preferences.qweatherApiKey.trim().length > 0;

        return (
          <SettingsCard
            icon={<Cloud className="h-3.5 w-3.5" />}
            title={t(isZh, "天气服务", "Weather Service")}
            surfaceClass={surfaceClass}
          >
            <SettingItem
              icon={<Cloud className="h-4 w-4" />}
              badgeClass={badgeClass}
              label={t(isZh, "数据来源", "Data source")}
            >
              <div className="flex flex-wrap items-center gap-2.5">
                <span
                  className={`rounded-full px-2.5 py-0.5 text-[11px] font-semibold ${
                    !activeProvider.requiresConfig || isQWeatherConfigured
                      ? isLightText
                        ? "bg-emerald-500/20 text-emerald-300"
                        : "bg-emerald-600/15 text-emerald-800"
                      : isLightText
                        ? "bg-amber-500/20 text-amber-300"
                        : "bg-amber-600/15 text-amber-800"
                  }`}
                >
                  {!activeProvider.requiresConfig
                    ? t(isZh, "免费可用", "Ready")
                    : isQWeatherConfigured
                      ? t(isZh, "已配置", "Configured")
                      : t(isZh, "需配置", "Setup required")}
                </span>

                <SelectDropdown<WeatherProviderId>
                  value={preferences.providerId}
                  isLightText={isLightText}
                  onChange={(providerId) => onUpdatePreferences({ providerId })}
                  options={providers.map((p) => ({
                    value: p.id,
                    label: p.label,
                    description: p.badge,
                  }))}
                />
              </div>
            </SettingItem>

            {preferences.providerId === "qweather" && (
              <div className="grid grid-cols-1 gap-4 p-4 sm:grid-cols-2 sm:px-5">
                <div>
                  <label className="block text-xs font-semibold opacity-80">
                    {t(isZh, "服务地址 (API Host)", "Service address (API Host)")}
                  </label>
                  <input
                    type="text"
                    value={preferences.qweatherHost}
                    onChange={(e) =>
                      onUpdatePreferences({ qweatherHost: e.target.value })
                    }
                    placeholder="https://abc123.qweatherapi.com"
                    className={`mt-1.5 w-full rounded-xl border px-3 py-2 text-xs outline-none ${
                      isLightText
                        ? "border-white/15 bg-white/10 text-white placeholder-white/45 focus:border-sky-400"
                        : "border-slate-900/15 bg-white/80 text-slate-900 placeholder-slate-400 focus:border-sky-500"
                    }`}
                  />
                  {preferences.qweatherHost.trim() &&
                    !normalizeQWeatherHost(preferences.qweatherHost) && (
                      <p className="mt-1 text-[11px] text-amber-300">
                        {t(
                          isZh,
                          "请输入有效的 HTTPS 服务地址。",
                          "Enter a valid HTTPS service host.",
                        )}
                      </p>
                    )}
                </div>

                <div>
                  <label className="block text-xs font-semibold opacity-80">
                    {t(isZh, "访问密钥 (API Key)", "API Key")}
                  </label>
                  <div className="relative mt-1.5">
                    <input
                      type={showApiKey ? "text" : "password"}
                      value={preferences.qweatherApiKey}
                      onChange={(e) =>
                        onUpdatePreferences({ qweatherApiKey: e.target.value })
                      }
                      placeholder={t(isZh, "输入访问密钥", "Enter API key")}
                      className={`w-full rounded-xl border py-2 pr-9 pl-3 text-xs outline-none ${
                        isLightText
                          ? "border-white/15 bg-white/10 text-white placeholder-white/45 focus:border-sky-400"
                          : "border-slate-900/15 bg-white/80 text-slate-900 placeholder-slate-400 focus:border-sky-500"
                      }`}
                    />
                    <button
                      type="button"
                      onClick={() => setShowApiKey((v) => !v)}
                      className="absolute top-1/2 right-2.5 -translate-y-1/2 opacity-65 hover:opacity-100"
                      aria-label="Toggle API Key visibility"
                    >
                      {showApiKey ? (
                        <EyeOff className="h-3.5 w-3.5" />
                      ) : (
                        <Eye className="h-3.5 w-3.5" />
                      )}
                    </button>
                  </div>
                </div>
              </div>
            )}
          </SettingsCard>
        );
      })()}

      {/* PWS (Weather Underground) */}
      <SettingsCard
        icon={<Radio className="h-3.5 w-3.5" />}
        title={t(isZh, "个人气象站 (PWS)", "Personal Weather Station (PWS)")}
        surfaceClass={surfaceClass}
      >
        <SettingItem
          icon={<Radio className="h-4 w-4" />}
          badgeClass={badgeClass}
          label="Weather Underground API Key"
        >
          <div className="relative w-full sm:w-64">
            <input
              type={showPwsKey ? "text" : "password"}
              value={preferences.wuPwsApiKey}
              onChange={(e) =>
                onUpdatePreferences({ wuPwsApiKey: e.target.value })
              }
              placeholder={t(isZh, "可选 · 用于读取绑定站点实况", "Optional · for bound PWS")}
              className={`w-full rounded-xl border py-2 pr-9 pl-3 text-xs outline-none ${
                isLightText
                  ? "border-white/15 bg-white/10 text-white placeholder-white/45 focus:border-sky-400"
                  : "border-slate-900/15 bg-white/80 text-slate-900 placeholder-slate-400 focus:border-sky-500"
              }`}
            />
            <button
              type="button"
              onClick={() => setShowPwsKey((v) => !v)}
              className="absolute top-1/2 right-2.5 -translate-y-1/2 opacity-65 hover:opacity-100"
              aria-label="Toggle PWS API Key visibility"
            >
              {showPwsKey ? (
                <EyeOff className="h-3.5 w-3.5" />
              ) : (
                <Eye className="h-3.5 w-3.5" />
              )}
            </button>
          </div>
        </SettingItem>
      </SettingsCard>

      {/* About */}
      <SettingsCard
        icon={<Info className="h-3.5 w-3.5" />}
        title={t(isZh, "关于", "About")}
        surfaceClass={surfaceClass}
      >
        <button
          type="button"
          onClick={() => setShowAbout(true)}
          className={`flex w-full items-center justify-between gap-4 p-4 text-left transition-colors sm:px-5 ${
            isLightText ? "hover:bg-white/8" : "hover:bg-slate-900/5"
          }`}
        >
          <div className="flex items-center gap-3.5">
            <img
              src="/assets/app-icon.png"
              alt=""
              className="h-11 w-11 rounded-xl shadow-sm"
            />
            <div>
              <div className="flex items-center gap-2">
                <span className="text-sm font-semibold">
                  {t(isZh, "晴空天气", "ClearSky Weather")}
                </span>
                <span
                  className={`rounded-full px-2 py-0.5 text-[11px] font-medium ${badgeClass}`}
                >
                  v{__APP_VERSION__}
                </span>
              </div>
              <div className="mt-0.5 text-xs opacity-75">
                {t(
                  isZh,
                  "应用信息、数据服务与许可",
                  "App info, data services & licenses",
                )}
              </div>
            </div>
          </div>

          <ChevronRight className="h-4 w-4 shrink-0 opacity-60" />
        </button>
      </SettingsCard>

      {pendingCropUrl && (
        <BackgroundCropModal
          imageDataUrl={pendingCropUrl}
          isZh={isZh}
          onCancel={() => setPendingCropUrl(null)}
          onApply={(croppedDataUrl) => {
            onUpdatePreferences({ customBackgroundDataUrl: croppedDataUrl });
            setPendingCropUrl(null);
          }}
        />
      )}
    </div>
  );
}

function SettingsCard({
  icon,
  title,
  surfaceClass,
  children,
}: {
  icon: ReactNode;
  title: string;
  surfaceClass: string;
  children: ReactNode;
}) {
  return (
    <section className="space-y-2.5">
      <div className="flex items-center gap-2 px-1 text-xs font-semibold tracking-wider uppercase opacity-75">
        {icon}
        <h2>{title}</h2>
      </div>
      <div
        className={`divide-y rounded-2xl border backdrop-blur-xl ${surfaceClass}`}
      >
        {children}
      </div>
    </section>
  );
}

function SettingItem({
  icon,
  badgeClass,
  label,
  description,
  children,
}: {
  icon: ReactNode;
  badgeClass: string;
  label: string;
  description?: string;
  children: ReactNode;
}) {
  return (
    <div className="flex flex-col justify-between gap-3.5 p-4 sm:flex-row sm:items-center sm:px-5">
      <div className={`flex gap-3 ${description ? "items-start" : "items-center"}`}>
        <div
          className={`flex h-8 w-8 shrink-0 items-center justify-center rounded-lg ${badgeClass} ${
            description ? "mt-0.5" : ""
          }`}
        >
          {icon}
        </div>
        <div className="min-w-0">
          <div className="text-sm font-semibold">{label}</div>
          {description && (
            <div className="mt-0.5 text-xs opacity-75">{description}</div>
          )}
        </div>
      </div>
      <div className="shrink-0 pl-11 sm:pl-0">{children}</div>
    </div>
  );
}

function SelectDropdown<T extends string>({
  value,
  options,
  isLightText,
  onChange,
}: {
  value: T;
  options: Array<{ value: T; label: string; description?: string }>;
  isLightText: boolean;
  onChange: (value: T) => void;
}) {
  const [open, setOpen] = useState(false);
  const [menuPos, setMenuPos] = useState({ top: 0, right: 0, minWidth: 160 });
  const rootRef = useRef<HTMLDivElement>(null);
  const menuRef = useRef<HTMLDivElement>(null);
  const selected = options.find((opt) => opt.value === value) ?? options[0];

  useEffect(() => {
    if (!open) return;

    const updatePos = () => {
      const rect = rootRef.current?.getBoundingClientRect();
      if (!rect) return;
      setMenuPos({
        top: rect.bottom + 6,
        right: window.innerWidth - rect.right,
        minWidth: Math.max(rect.width, 160),
      });
    };
    updatePos();

    const onMouseDown = (e: MouseEvent) => {
      const target = e.target as Node;
      if (
        rootRef.current &&
        !rootRef.current.contains(target) &&
        (!menuRef.current || !menuRef.current.contains(target))
      ) {
        setOpen(false);
      }
    };
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        setOpen(false);
      }
    };
    document.addEventListener("mousedown", onMouseDown);
    document.addEventListener("keydown", onKeyDown);
    window.addEventListener("resize", updatePos);
    window.addEventListener("scroll", updatePos, true);
    return () => {
      document.removeEventListener("mousedown", onMouseDown);
      document.removeEventListener("keydown", onKeyDown);
      window.removeEventListener("resize", updatePos);
      window.removeEventListener("scroll", updatePos, true);
    };
  }, [open]);

  const triggerClass = isLightText
    ? "border-white/15 bg-white/10 text-white hover:bg-white/16"
    : "border-slate-900/15 bg-slate-900/8 text-slate-900 hover:bg-slate-900/14";

  const menuClass = isLightText
    ? "border-white/15 bg-slate-900/95 text-white"
    : "border-slate-900/12 bg-white/95 text-slate-900";

  const itemHoverClass = isLightText
    ? "hover:bg-white/12"
    : "hover:bg-slate-900/8";

  const itemActiveClass = isLightText ? "bg-white/16" : "bg-slate-900/10";

  return (
    <div ref={rootRef} className="relative inline-block min-w-[180px]">
      <button
        type="button"
        aria-haspopup="listbox"
        aria-expanded={open}
        onClick={() => setOpen((v) => !v)}
        className={`flex w-full items-center justify-between gap-3 rounded-xl border px-3.5 py-2 text-xs font-semibold transition-colors ${triggerClass}`}
      >
        <span className="truncate">{selected?.label}</span>
        <ChevronDown
          className={`h-3.5 w-3.5 shrink-0 opacity-75 transition-transform duration-150 ${
            open ? "rotate-180" : ""
          }`}
        />
      </button>

      {open &&
        createPortal(
          <div
            ref={menuRef}
            role="listbox"
            style={{
              top: `${menuPos.top}px`,
              right: `${menuPos.right}px`,
              minWidth: `${menuPos.minWidth}px`,
            }}
            className={`animate-dropdown-in fixed z-50 max-h-72 overflow-y-auto rounded-xl border p-1 shadow-2xl backdrop-blur-xl ${menuClass}`}
          >
            {options.map((opt) => {
              const active = opt.value === value;
              return (
                <button
                  key={opt.value}
                  type="button"
                  role="option"
                  aria-selected={active}
                  onClick={() => {
                    onChange(opt.value);
                    setOpen(false);
                  }}
                  className={`flex w-full items-center justify-between gap-3 rounded-lg px-3 py-2 text-left text-xs transition-colors ${
                    active ? itemActiveClass : itemHoverClass
                  }`}
                >
                  <div className="min-w-0">
                    <div className="truncate font-semibold">{opt.label}</div>
                    {opt.description && (
                      <div className="mt-0.5 truncate text-[10px] opacity-65">
                        {opt.description}
                      </div>
                    )}
                  </div>
                  {active && <Check className="h-3.5 w-3.5 shrink-0" />}
                </button>
              );
            })}
          </div>,
          document.body,
        )}
    </div>
  );
}

function SegmentedControl<T extends string>({
  value,
  options,
  isLightText,
  onChange,
}: {
  value: T;
  options: Array<{ value: T; label: string }>;
  isLightText: boolean;
  onChange: (value: T) => void;
}) {
  const trackClass = isLightText
    ? "bg-white/10 border-white/10"
    : "bg-slate-900/8 border-slate-900/10";
  const activeClass = isLightText
    ? "bg-white/22 text-white shadow-sm"
    : "bg-white text-slate-900 shadow-sm";
  const inactiveClass = isLightText
    ? "text-white/75 hover:text-white"
    : "text-slate-700 hover:text-slate-950";

  return (
    <div
      role="radiogroup"
      className={`inline-flex rounded-xl border p-1 ${trackClass}`}
    >
      {options.map((opt) => {
        const active = opt.value === value;
        return (
          <button
            key={opt.value}
            type="button"
            role="radio"
            aria-checked={active}
            onClick={() => onChange(opt.value)}
            className={`rounded-lg px-3 py-1.5 text-xs font-semibold transition-all active:scale-[0.97] ${
              active ? activeClass : inactiveClass
            }`}
          >
            {opt.label}
          </button>
        );
      })}
    </div>
  );
}

function ToggleSwitch({
  checked,
  isLightText,
  label,
  onChange,
}: {
  checked: boolean;
  isLightText: boolean;
  label: string;
  onChange: (checked: boolean) => void;
}) {
  const trackClass = checked
    ? "bg-sky-500 border-sky-400"
    : isLightText
      ? "bg-white/15 border-white/25"
      : "bg-slate-900/15 border-slate-900/20";

  return (
    <button
      type="button"
      role="switch"
      aria-checked={checked}
      aria-label={label}
      onClick={() => onChange(!checked)}
      className={`relative inline-flex h-6 w-11 shrink-0 cursor-pointer items-center rounded-full border transition-colors ${trackClass}`}
    >
      <span
        className={`inline-block h-4 w-4 transform rounded-full bg-white shadow transition-transform ${
          checked ? "translate-x-5.5" : "translate-x-1"
        }`}
      />
    </button>
  );
}
