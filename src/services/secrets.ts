import { invoke } from "@tauri-apps/api/core";
import { logError, logInfo } from "./logger";

export type SecretKeyName = "qweatherApiKey" | "wuPwsApiKey";

const WEB_FALLBACK_PREFIX = "clearsky.secret.";
const writeQueues: Partial<Record<SecretKeyName, Promise<boolean>>> = {};

function isTauriRuntime(): boolean {
  return typeof window !== "undefined" && "__TAURI_INTERNALS__" in window;
}

export async function loadSecret(key: SecretKeyName): Promise<string> {
  if (isTauriRuntime()) {
    try {
      const value = await invoke<string | null>("get_secret", { key });
      logInfo(
        "secrets",
        `Loaded ${key} from keyring (${value ? `len=${value.length}` : "empty"})`,
      );
      return value ?? "";
    } catch (err) {
      logError("secrets", `Failed to load ${key} from keyring`, err);
      return "";
    }
  }

  try {
    return localStorage.getItem(`${WEB_FALLBACK_PREFIX}${key}`) ?? "";
  } catch {
    return "";
  }
}

async function writeSecretNow(key: SecretKeyName, value: string): Promise<boolean> {
  const trimmed = value.trim();
  if (isTauriRuntime()) {
    try {
      if (trimmed.length === 0) {
        await invoke("delete_secret", { key });
        logInfo("secrets", `Deleted ${key} from keyring`);
      } else {
        await invoke("set_secret", { key, value: trimmed });
        logInfo("secrets", `Saved ${key} to keyring (len=${trimmed.length})`);
      }
      return true;
    } catch (err) {
      logError("secrets", `Failed to write ${key} to keyring`, err);
      return false;
    }
  }

  try {
    if (trimmed.length === 0) {
      localStorage.removeItem(`${WEB_FALLBACK_PREFIX}${key}`);
    } else {
      localStorage.setItem(`${WEB_FALLBACK_PREFIX}${key}`, trimmed);
    }
    return true;
  } catch {
    return false;
  }
}

export function saveSecret(key: SecretKeyName, value: string): Promise<boolean> {
  const prev = writeQueues[key] ?? Promise.resolve(true);
  const next = prev.then(
    () => writeSecretNow(key, value),
    () => writeSecretNow(key, value),
  );
  writeQueues[key] = next;
  return next;
}

export async function loadAllSecrets(): Promise<Record<SecretKeyName, string>> {
  const [qweatherApiKey, wuPwsApiKey] = await Promise.all([
    loadSecret("qweatherApiKey"),
    loadSecret("wuPwsApiKey"),
  ]);
  return { qweatherApiKey, wuPwsApiKey };
}
