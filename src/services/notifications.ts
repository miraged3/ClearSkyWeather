import { invoke } from "@tauri-apps/api/core";
import type { WeatherAlert } from "../types/weather";
import { t } from "../i18n/strings";

const NOTIFIED_ALERTS_KEY = "clearsky.notifiedAlerts.v1";
const ALERT_MEMORY_TTL_MS = 48 * 60 * 60 * 1000;

function isTauriRuntime(): boolean {
  return typeof window !== "undefined" && "__TAURI_INTERNALS__" in window;
}

function readNotifiedMap(): Record<string, number> {
  try {
    const raw = localStorage.getItem(NOTIFIED_ALERTS_KEY);
    if (!raw) return {};
    const parsed = JSON.parse(raw) as Record<string, number>;
    const now = Date.now();
    const cleaned: Record<string, number> = {};
    for (const [id, ts] of Object.entries(parsed)) {
      if (typeof ts === "number" && now - ts < ALERT_MEMORY_TTL_MS) {
        cleaned[id] = ts;
      }
    }
    return cleaned;
  } catch {
    return {};
  }
}

function writeNotifiedMap(map: Record<string, number>): void {
  try {
    localStorage.setItem(NOTIFIED_ALERTS_KEY, JSON.stringify(map));
  } catch {
    // Ignore quota errors
  }
}

export async function requestNotificationAccess(): Promise<boolean> {
  if (isTauriRuntime()) {
    return true;
  }
  if (typeof Notification === "undefined") {
    return false;
  }
  if (Notification.permission === "granted") {
    return true;
  }
  if (Notification.permission === "denied") {
    return false;
  }
  try {
    const perm = await Notification.requestPermission();
    return perm === "granted";
  } catch {
    return false;
  }
}

export async function notifyNewWeatherAlerts(
  locationName: string,
  alerts: WeatherAlert[] | undefined,
  isZh: boolean,
): Promise<void> {
  if (!alerts || alerts.length === 0) return;

  const notified = readNotifiedMap();
  const unseen = alerts.filter((a) => !(a.id in notified));
  if (unseen.length === 0) return;

  const now = Date.now();
  for (const alert of unseen) {
    notified[alert.id] = now;
  }
  writeNotifiedMap(notified);

  const primary = unseen[0];
  const title =
    unseen.length > 1
      ? t(
          isZh,
          `${locationName} · ${unseen.length} 条气象预警`,
          `${locationName} · ${unseen.length} Weather Alerts`,
        )
      : `${locationName} · ${primary.eventName}`;
  const body = primary.headline || primary.description.slice(0, 120);

  if (isTauriRuntime()) {
    try {
      await invoke("send_weather_notification", { title, body });
    } catch {
      // Ignore notification delivery errors
    }
    return;
  }

  if (
    typeof Notification !== "undefined" &&
    Notification.permission === "granted"
  ) {
    try {
      new Notification(title, { body });
    } catch {
      // Ignore browser notification errors
    }
  }
}
