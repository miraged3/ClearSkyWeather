import { useEffect, useState } from "react";
import { invoke } from "@tauri-apps/api/core";
import {
  ArrowLeft,
  Copy,
  ExternalLink,
  FileText,
  Globe,
  Loader2,
  RefreshCw,
  ShieldCheck,
  Terminal,
} from "lucide-react";
import { formatClientLogsText } from "../services/logger";
import { t } from "../i18n/strings";

function compareSemver(a: string, b: string): number {
  const pa = a.replace(/^v/i, "").split(".").map((n) => Number(n) || 0);
  const pb = b.replace(/^v/i, "").split(".").map((n) => Number(n) || 0);
  const len = Math.max(pa.length, pb.length);
  for (let i = 0; i < len; i++) {
    const diff = (pa[i] ?? 0) - (pb[i] ?? 0);
    if (diff !== 0) return diff;
  }
  return 0;
}

interface AboutPageProps {
  isZh: boolean;
  isLightText: boolean;
  onBack: () => void;
}

export function AboutPage({ isZh, isLightText, onBack }: AboutPageProps) {
  const [logPath, setLogPath] = useState<string>("");
  const [copiedLogs, setCopiedLogs] = useState(false);
  const [showLogs, setShowLogs] = useState(false);
  const [updateChecking, setUpdateChecking] = useState(false);
  const [updateResult, setUpdateResult] = useState<{
    status: "latest" | "available" | "error";
    latestVersion?: string;
    releaseUrl?: string;
  } | null>(null);

  const handleCheckUpdate = async () => {
    setUpdateChecking(true);
    setUpdateResult(null);
    try {
      const res = await fetch(
        "https://api.github.com/repos/miraged3/ClearSkyWeather/releases/latest",
      );
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      const data = (await res.json()) as {
        tag_name?: string;
        html_url?: string;
      };
      const tag = (data.tag_name ?? "").replace(/^v/i, "").trim();
      if (!tag) throw new Error("Missing tag");
      if (compareSemver(tag, __APP_VERSION__) > 0) {
        setUpdateResult({
          status: "available",
          latestVersion: tag,
          releaseUrl:
            data.html_url ??
            "https://github.com/miraged3/ClearSkyWeather/releases",
        });
      } else {
        setUpdateResult({ status: "latest", latestVersion: tag });
      }
    } catch {
      setUpdateResult({ status: "error" });
    } finally {
      setUpdateChecking(false);
    }
  };

  useEffect(() => {
    if (typeof window !== "undefined" && "__TAURI_INTERNALS__" in window) {
      void invoke<string>("get_app_log_path")
        .then((p) => setLogPath(p))
        .catch(() => {});
    }
  }, []);

  const handleCopyLogs = async () => {
    try {
      await navigator.clipboard.writeText(formatClientLogsText() || "(empty)");
      setCopiedLogs(true);
      window.setTimeout(() => setCopiedLogs(false), 2000);
    } catch {
      // Ignore clipboard errors
    }
  };
  const surfaceClass = isLightText
    ? "border-white/15 bg-slate-950/35 divide-white/10"
    : "border-slate-900/12 bg-white/60 divide-slate-900/10";

  const buttonClass = isLightText
    ? "border-white/15 bg-white/10 text-white hover:bg-white/18"
    : "border-slate-900/15 bg-slate-900/8 text-slate-900 hover:bg-slate-900/14";

  const linkClass = isLightText
    ? "inline-flex items-center gap-1.5 text-xs font-medium text-sky-200 transition-colors hover:text-white"
    : "inline-flex items-center gap-1.5 text-xs font-medium text-sky-700 transition-colors hover:text-sky-900";

  const services = [
    {
      name: "Open-Meteo",
      description: t(
        isZh,
        "提供天气预报和空气质量数据。",
        "Provides weather forecast and air quality data.",
      ),
      label: "open-meteo.com",
      url: "https://open-meteo.com/",
    },
    {
      name: t(isZh, "和风天气", "QWeather"),
      description: t(
        isZh,
        "用户可选的天气、空气质量与天气预警服务。",
        "Optional weather, air quality, and weather alert service.",
      ),
      label: "qweather.com",
      url: "https://www.qweather.com/",
    },
    {
      name: "Weather Underground (PWS)",
      description: t(
        isZh,
        "用户可选的个人气象站实测数据服务。",
        "Optional personal weather station observation service.",
      ),
      label: "wunderground.com",
      url: "https://www.wunderground.com/",
    },
    {
      name: "BigDataCloud",
      description: t(
        isZh,
        "将设备位置解析为城市或地区名称。",
        "Resolves device coordinates into city or locality names.",
      ),
      label: "bigdatacloud.com",
      url: "https://www.bigdatacloud.com/",
    },
    {
      name: "OpenStreetMap Nominatim & Tiles",
      description: t(
        isZh,
        "备用反向地理编码与降水雷达底图瓦片（© OpenStreetMap contributors）。",
        "Fallback reverse geocoding and radar map tiles (© OpenStreetMap contributors).",
      ),
      label: "openstreetmap.org/copyright",
      url: "https://www.openstreetmap.org/copyright",
    },
    {
      name: "RainViewer",
      description: t(
        isZh,
        "实时降水雷达回波图层服务。",
        "Live precipitation radar tile service.",
      ),
      label: "rainviewer.com",
      url: "https://www.rainviewer.com/",
    },
  ];

  const legalLinks = [
    {
      label: t(isZh, "隐私声明", "Privacy Policy"),
      url: "https://github.com/miraged3/ClearSkyWeather/blob/main/docs/privacy-policy.md",
    },
    {
      label: t(isZh, "MIT 开源许可证", "MIT License"),
      url: "https://github.com/miraged3/ClearSkyWeather/blob/main/LICENSE",
    },
    {
      label: t(isZh, "第三方许可与声明", "Third-Party Notices"),
      url: "https://github.com/miraged3/ClearSkyWeather/blob/main/docs/third-party-notices.md",
    },
    {
      label: t(isZh, "反馈问题", "Report an Issue"),
      url: "https://github.com/miraged3/ClearSkyWeather/issues",
    },
    {
      label: t(isZh, "项目主页", "Project Homepage"),
      url: "https://github.com/miraged3/ClearSkyWeather",
    },
  ];

  return (
    <div className="animate-page-enter mx-auto flex w-full max-w-3xl flex-col space-y-6 pb-8">
      {/* Back Button */}
      <div>
        <button
          type="button"
          onClick={onBack}
          className={`inline-flex items-center gap-2 rounded-lg border px-3 py-1.5 text-xs font-semibold backdrop-blur-md transition-colors ${buttonClass}`}
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          <span>{t(isZh, "返回设置", "Back to Settings")}</span>
        </button>
      </div>

      {/* App Header */}
      <div className={`rounded-2xl border p-5 backdrop-blur-xl ${surfaceClass}`}>
        <div className="flex flex-col gap-5 sm:flex-row sm:items-start">
          <img
            src="/assets/app-icon.png"
            alt=""
            className="h-20 w-20 shrink-0 rounded-2xl shadow-md"
          />
          <div className="min-w-0 flex-1 space-y-1.5">
            <h1 className="text-2xl font-semibold tracking-tight">
              {t(isZh, "晴空天气", "ClearSky Weather")}
            </h1>
            <p className="text-xs opacity-75">
              {t(
                isZh,
                "简洁、轻量的桌面天气应用。",
                "A clean, lightweight desktop weather app.",
              )}
            </p>
            <div className="pt-1 text-xs opacity-75">
              {t(isZh, "版本", "Version")} {__APP_VERSION__} ·{" "}
              {t(isZh, "发布者", "Publisher")} {t(isZh, "米来吉", "Mirage")}
            </div>
            <div className="flex flex-wrap items-center gap-3 pt-1">
              <a
                href="https://apps.microsoft.com/detail/9NMK8SVTNKPK"
                target="_blank"
                rel="noreferrer"
                className={linkClass}
              >
                <span>
                  {t(isZh, "在 Microsoft Store 中查看", "View in Microsoft Store")}
                </span>
                <ExternalLink className="h-3 w-3 opacity-80" />
              </a>

              <button
                type="button"
                disabled={updateChecking}
                onClick={() => void handleCheckUpdate()}
                className={`inline-flex items-center gap-1.5 rounded-lg border px-2.5 py-1 text-xs font-semibold transition-colors disabled:opacity-50 ${buttonClass}`}
              >
                {updateChecking ? (
                  <Loader2 className="h-3 w-3 animate-spin" />
                ) : (
                  <RefreshCw className="h-3 w-3" />
                )}
                <span>{t(isZh, "检查更新", "Check for updates")}</span>
              </button>
            </div>

            {updateResult && (
              <div className="pt-1 text-xs">
                {updateResult.status === "latest" && (
                  <span className="opacity-80">
                    {t(
                      isZh,
                      `当前已是最新版本 (v${__APP_VERSION__})。`,
                      `You're up to date (v${__APP_VERSION__}).`,
                    )}
                  </span>
                )}
                {updateResult.status === "available" && (
                  <span className="inline-flex flex-wrap items-center gap-2">
                    <span>
                      {t(
                        isZh,
                        `发现新版本 v${updateResult.latestVersion}！`,
                        `New version v${updateResult.latestVersion} is available!`,
                      )}
                    </span>
                    {updateResult.releaseUrl && (
                      <a
                        href={updateResult.releaseUrl}
                        target="_blank"
                        rel="noreferrer"
                        className={linkClass}
                      >
                        <span>{t(isZh, "前往下载", "View release")}</span>
                        <ExternalLink className="h-3 w-3" />
                      </a>
                    )}
                  </span>
                )}
                {updateResult.status === "error" && (
                  <span className="opacity-75">
                    {t(
                      isZh,
                      "暂时无法检查更新，请稍后重试。",
                      "Could not check for updates right now.",
                    )}
                  </span>
                )}
              </div>
            )}
          </div>
        </div>
      </div>

      {/* Data Services */}
      <section className="space-y-2.5">
        <div className="flex items-center gap-2 px-1 text-xs font-semibold tracking-wider uppercase opacity-75">
          <Globe className="h-3.5 w-3.5" />
          <h2>{t(isZh, "数据服务", "Data Services")}</h2>
        </div>
        <div className={`divide-y rounded-2xl border backdrop-blur-xl ${surfaceClass}`}>
          <div className="px-4 py-3 text-xs opacity-75 sm:px-5">
            {t(
              isZh,
              "晴空天气会根据你的设置使用以下服务。",
              "ClearSky Weather uses the following services depending on your settings.",
            )}
          </div>
          {services.map((svc) => (
            <div
              key={svc.name}
              className="flex flex-col justify-between gap-2 p-4 sm:flex-row sm:items-center sm:px-5"
            >
              <div>
                <div className="text-sm font-semibold">{svc.name}</div>
                <div className="mt-0.5 text-xs opacity-75">{svc.description}</div>
              </div>
              <a
                href={svc.url}
                target="_blank"
                rel="noreferrer"
                className={linkClass}
              >
                <span>{svc.label}</span>
                <ExternalLink className="h-3 w-3 opacity-80" />
              </a>
            </div>
          ))}
        </div>
      </section>

      {/* Privacy, Licensing & Support */}
      <section className="space-y-2.5">
        <div className="flex items-center gap-2 px-1 text-xs font-semibold tracking-wider uppercase opacity-75">
          <ShieldCheck className="h-3.5 w-3.5" />
          <h2>{t(isZh, "隐私、许可与支持", "Privacy, Licensing & Support")}</h2>
        </div>
        <div className={`divide-y rounded-2xl border backdrop-blur-xl ${surfaceClass}`}>
          {legalLinks.map((item) => (
            <a
              key={item.url}
              href={item.url}
              target="_blank"
              rel="noreferrer"
              className={`flex items-center justify-between px-4 py-3.5 text-sm font-medium transition-colors sm:px-5 ${
                isLightText ? "hover:bg-white/8" : "hover:bg-slate-900/5"
              }`}
            >
              <span>{item.label}</span>
              <ExternalLink className="h-3.5 w-3.5 opacity-60" />
            </a>
          ))}
        </div>
      </section>

      {/* Diagnostics & Logs */}
      <section className="space-y-2.5">
        <div className="flex items-center gap-2 px-1 text-xs font-semibold tracking-wider uppercase opacity-75">
          <Terminal className="h-3.5 w-3.5" />
          <h2>{t(isZh, "诊断日志", "Diagnostics & Logs")}</h2>
        </div>
        <div className={`space-y-3 rounded-2xl border p-4 backdrop-blur-xl sm:px-5 ${surfaceClass}`}>
          {logPath && (
            <div className="text-xs opacity-75">
              <span>{t(isZh, "日志文件：", "Log file: ")}</span>
              <code className="break-all select-text">{logPath}</code>
            </div>
          )}
          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={() => setShowLogs((v) => !v)}
              className={`inline-flex items-center gap-1.5 rounded-lg border px-3 py-1.5 text-xs font-semibold transition-colors ${buttonClass}`}
            >
              <span>
                {showLogs
                  ? t(isZh, "隐藏实时日志", "Hide live logs")
                  : t(isZh, "查看实时日志", "View live logs")}
              </span>
            </button>
            <button
              type="button"
              onClick={() => void handleCopyLogs()}
              className={`inline-flex items-center gap-1.5 rounded-lg border px-3 py-1.5 text-xs font-semibold transition-colors ${buttonClass}`}
            >
              <Copy className="h-3.5 w-3.5" />
              <span>
                {copiedLogs
                  ? t(isZh, "已复制", "Copied")
                  : t(isZh, "复制日志", "Copy logs")}
              </span>
            </button>
          </div>
          {showLogs && (
            <pre className="max-h-56 overflow-auto rounded-xl bg-black/40 p-3 text-[11px] leading-relaxed text-slate-100 select-text">
              {formatClientLogsText() ||
                t(isZh, "暂无日志记录。", "No logs recorded yet.")}
            </pre>
          )}
        </div>
      </section>

      {/* Weather Disclaimer */}
      <div className={`rounded-2xl border p-4 backdrop-blur-xl sm:px-5 ${surfaceClass}`}>
        <div className="flex items-start gap-2.5">
          <FileText className="mt-0.5 h-4 w-4 shrink-0 opacity-75" />
          <div>
            <div className="text-xs font-semibold">
              {t(isZh, "天气信息说明", "Weather Disclaimer")}
            </div>
            <p className="mt-1 text-xs leading-relaxed opacity-75">
              {t(
                isZh,
                "天气和预警信息可能存在延迟或误差，请以当地主管部门发布的信息为准。",
                "Weather and alert data may be delayed or inaccurate. Please refer to official local authorities.",
              )}
            </p>
          </div>
        </div>
      </div>
    </div>
  );
}
