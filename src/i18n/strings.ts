import type { AppLanguage } from "../types/weather";

export function resolveIsZh(language: AppLanguage): boolean {
  if (language === "zh-CN") return true;
  if (language === "en-US") return false;
  if (typeof navigator !== "undefined") {
    return navigator.language.toLowerCase().startsWith("zh");
  }
  return true;
}

export function t(isZh: boolean, zh: string, en: string): string {
  return isZh ? zh : en;
}

export function getAqiMeta(
  aqi: number,
  isZh: boolean,
): { category: string; advice: string } {
  if (aqi <= 50) {
    return {
      category: t(isZh, "优", "Good"),
      advice: t(
        isZh,
        "空气质量令人满意，基本无空气污染，适合各类户外活动。",
        "Air quality is satisfactory with little or no risk.",
      ),
    };
  }
  if (aqi <= 100) {
    return {
      category: t(isZh, "良", "Moderate"),
      advice: t(
        isZh,
        "空气质量可接受，极少数敏感人群应减少户外剧烈活动。",
        "Air quality is acceptable; unusually sensitive individuals should limit prolonged outdoor exertion.",
      ),
    };
  }
  if (aqi <= 150) {
    return {
      category: t(isZh, "轻度污染", "Unhealthy for Sensitive Groups"),
      advice: t(
        isZh,
        "儿童、老年人及呼吸系统疾病患者应减少长时间户外活动。",
        "Sensitive groups should reduce prolonged or heavy outdoor exertion.",
      ),
    };
  }
  if (aqi <= 200) {
    return {
      category: t(isZh, "中度污染", "Unhealthy"),
      advice: t(
        isZh,
        "建议减少户外活动，外出时可佩戴防护口罩。",
        "Everyone may begin to experience health effects; limit outdoor activity.",
      ),
    };
  }
  return {
    category: t(isZh, "重度污染", "Very Unhealthy"),
    advice: t(
      isZh,
      "建议尽量留在室内并关闭门窗，避免户外体力活动。",
      "Avoid all outdoor physical exertion and keep windows closed.",
    ),
  };
}
