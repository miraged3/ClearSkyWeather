import { invoke } from "@tauri-apps/api/core";

export type LogLevel = "INFO" | "WARN" | "ERROR";

export interface LogEntry {
  timestamp: string;
  level: LogLevel;
  scope: string;
  message: string;
}

const MAX_MEMORY_LOGS = 200;
const memoryLogs: LogEntry[] = [];

function isTauriRuntime(): boolean {
  return typeof window !== "undefined" && "__TAURI_INTERNALS__" in window;
}

function sanitizeText(input: string): string {
  return input.replace(/(apiKey=)[^&\s]+/gi, "$1***");
}

function pushLog(level: LogLevel, scope: string, message: string): void {
  const entry: LogEntry = {
    timestamp: new Date().toISOString(),
    level,
    scope,
    message: sanitizeText(message),
  };

  memoryLogs.push(entry);
  if (memoryLogs.length > MAX_MEMORY_LOGS) {
    memoryLogs.splice(0, memoryLogs.length - MAX_MEMORY_LOGS);
  }

  const line = `[${entry.timestamp}] [${level}] [${scope}] ${entry.message}`;
  if (level === "ERROR") {
    console.error(line);
  } else if (level === "WARN") {
    console.warn(line);
  } else {
    console.info(line);
  }

  if (isTauriRuntime()) {
    void invoke("write_app_log", {
      level,
      scope,
      message: entry.message,
    }).catch(() => {});
  }
}

export function logInfo(scope: string, message: string): void {
  pushLog("INFO", scope, message);
}

export function logWarn(scope: string, message: string): void {
  pushLog("WARN", scope, message);
}

export function logError(scope: string, message: string, err?: unknown): void {
  const detail =
    err instanceof Error
      ? `${err.name}: ${err.message}`
      : err !== undefined
        ? String(err)
        : "";
  pushLog("ERROR", scope, detail ? `${message} (${detail})` : message);
}

export function getRecentClientLogs(): LogEntry[] {
  return [...memoryLogs];
}

export function formatClientLogsText(): string {
  return memoryLogs
    .map((e) => `[${e.timestamp}] [${e.level}] [${e.scope}] ${e.message}`)
    .join("\n");
}
