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
  standard: "us" | "cn" = "us",
): { category: string; advice: string } {
  if (aqi <= 50) {
    return {
      category:
        standard === "cn"
          ? t(isZh, "优", "Excellent (Level I)")
          : t(isZh, "优", "Good"),
      advice: t(
        isZh,
        "空气质量令人满意，基本无空气污染，适合各类户外活动。",
        "Air quality is satisfactory with little or no risk.",
      ),
    };
  }
  if (aqi <= 100) {
    return {
      category:
        standard === "cn"
          ? t(isZh, "良", "Good (Level II)")
          : t(isZh, "良", "Moderate"),
      advice: t(
        isZh,
        "空气质量可接受，极少数敏感人群应减少户外剧烈活动。",
        "Air quality is acceptable; unusually sensitive individuals should limit prolonged outdoor exertion.",
      ),
    };
  }
  if (aqi <= 150) {
    return {
      category:
        standard === "cn"
          ? t(isZh, "轻度污染", "Lightly Polluted")
          : t(isZh, "轻度污染", "Unhealthy for Sensitive Groups"),
      advice: t(
        isZh,
        "儿童、老年人及呼吸系统疾病患者应减少长时间户外活动。",
        "Sensitive groups should reduce prolonged or heavy outdoor exertion.",
      ),
    };
  }
  if (aqi <= 200) {
    return {
      category:
        standard === "cn"
          ? t(isZh, "中度污染", "Moderately Polluted")
          : t(isZh, "中度污染", "Unhealthy"),
      advice: t(
        isZh,
        "建议减少户外活动，外出时可佩戴防护口罩。",
        "Everyone may begin to experience health effects; limit outdoor activity.",
      ),
    };
  }
  if (aqi <= 300) {
    return {
      category:
        standard === "cn"
          ? t(isZh, "重度污染", "Heavily Polluted")
          : t(isZh, "重度污染", "Very Unhealthy"),
      advice: t(
        isZh,
        "建议尽量留在室内并关闭门窗，避免户外体力活动。",
        "Health alert: avoid prolonged or heavy outdoor exertion and keep windows closed.",
      ),
    };
  }
  return {
    category:
      standard === "cn"
        ? t(isZh, "严重污染", "Severely Polluted")
        : t(isZh, "严重污染", "Hazardous"),
    advice: t(
      isZh,
      "空气质量严重恶化，所有人群应避免一切户外活动。",
      "Health warning of emergency conditions: everyone should avoid all outdoor physical exertion.",
    ),
  };
}
