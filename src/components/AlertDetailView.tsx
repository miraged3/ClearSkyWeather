import { ArrowLeft } from "lucide-react";
import type { WeatherAlert, WeatherAlertSeverity } from "../types/weather";
import { getAlertIconPath } from "../utils/formatters";
import { t } from "../i18n/strings";

interface AlertDetailViewProps {
  alert: WeatherAlert;
  isZh: boolean;
  isLightText: boolean;
  onBack: () => void;
}

function getSeverityBadge(
  severity: WeatherAlertSeverity,
  isZh: boolean,
  isLightText: boolean,
) {
  switch (severity) {
    case "extreme":
      return {
        label: t(isZh, "特别严重预警", "Extreme alert"),
        cls: isLightText
          ? "bg-red-500/25 text-red-200 border-red-400/40"
          : "bg-red-500/15 text-red-800 border-red-600/35",
      };
    case "severe":
      return {
        label: t(isZh, "严重预警", "Severe alert"),
        cls: isLightText
          ? "bg-orange-500/25 text-orange-200 border-orange-400/40"
          : "bg-orange-500/15 text-orange-800 border-orange-600/35",
      };
    case "moderate":
      return {
        label: t(isZh, "较重预警", "Moderate alert"),
        cls: isLightText
          ? "bg-amber-500/25 text-amber-200 border-amber-400/40"
          : "bg-amber-500/15 text-amber-800 border-amber-600/35",
      };
    case "minor":
      return {
        label: t(isZh, "一般预警", "Minor alert"),
        cls: isLightText
          ? "bg-sky-500/25 text-sky-200 border-sky-400/40"
          : "bg-sky-500/15 text-sky-800 border-sky-600/35",
      };
    default:
      return {
        label: t(isZh, "天气预警", "Weather alert"),
        cls: isLightText
          ? "bg-white/15 text-white border-white/25"
          : "bg-slate-900/10 text-slate-900 border-slate-900/20",
      };
  }
}

export function AlertDetailView({
  alert,
  isZh,
  isLightText,
  onBack,
}: AlertDetailViewProps) {
  const badge = getSeverityBadge(alert.severity, isZh, isLightText);
  const iconPath = getAlertIconPath(alert);
  const cardSurface = isLightText
    ? "border-white/15 bg-slate-950/40"
    : "border-slate-900/12 bg-white/65";

  return (
    <div className="animate-page-enter mx-auto flex w-full max-w-3xl flex-col space-y-6">
      <button
        type="button"
        onClick={onBack}
        className={`inline-flex w-fit items-center gap-2 rounded-lg px-2 py-1 text-sm font-semibold opacity-80 transition-opacity hover:opacity-100 ${
          isLightText ? "hover:bg-white/10" : "hover:bg-slate-900/8"
        }`}
      >
        <ArrowLeft className="h-4 w-4" />
        <span>{t(isZh, "返回天气", "Back to weather")}</span>
      </button>

      <div className="space-y-3">
        <span
          className={`inline-flex items-center gap-2 rounded-full border px-3 py-1 text-xs font-semibold ${badge.cls}`}
        >
          <img src={iconPath} alt="" className="h-4 w-4 shrink-0" />
          <span>{badge.label}</span>
        </span>
        <h1 className="text-2xl font-semibold tracking-tight md:text-3xl">
          {alert.headline}
        </h1>
      </div>

      <div className={`space-y-5 rounded-2xl border p-5 backdrop-blur-xl ${cardSurface}`}>
        <div className="grid grid-cols-1 gap-4 border-b border-current/15 pb-4 sm:grid-cols-2">
          {alert.senderName && (
            <div>
              <div className="text-[11px] uppercase tracking-wider opacity-65">
                {t(isZh, "发布机构", "Issued by")}
              </div>
              <div className="mt-0.5 text-sm font-semibold">{alert.senderName}</div>
            </div>
          )}
          <div>
            <div className="text-[11px] uppercase tracking-wider opacity-65">
              {t(isZh, "发布时间", "Issued at")}
            </div>
            <div className="mt-0.5 text-sm font-semibold">
              {alert.issuedAt.replace("T", " ").slice(0, 16)}
            </div>
          </div>
          {alert.expiresAt && (
            <div>
              <div className="text-[11px] uppercase tracking-wider opacity-65">
                {t(isZh, "有效期至", "Expires at")}
              </div>
              <div className="mt-0.5 text-sm font-semibold">
                {alert.expiresAt.replace("T", " ").slice(0, 16)}
              </div>
            </div>
          )}
        </div>

        <div>
          <h2 className="text-xs font-semibold uppercase tracking-wider opacity-70">
            {t(isZh, "预警说明", "Alert details")}
          </h2>
          <p className="mt-2 whitespace-pre-line text-sm leading-relaxed opacity-95">
            {alert.description}
          </p>
        </div>

        {alert.instruction && (
          <div>
            <h2 className="text-xs font-semibold uppercase tracking-wider opacity-70">
              {t(isZh, "防御指南", "Safety guidance")}
            </h2>
            <p className="mt-2 whitespace-pre-line text-sm leading-relaxed opacity-95">
              {alert.instruction}
            </p>
          </div>
        )}
      </div>
    </div>
  );
}
