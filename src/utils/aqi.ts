export interface PollutantInputs {
  pm25?: number;
  pm10?: number;
  o3?: number;
  no2?: number;
  so2?: number;
  coMgM3?: number;
}

const IAQI_LEVELS = [0, 50, 100, 150, 200, 300, 400, 500];

function piecewiseAqi(
  conc: number | undefined,
  cLowHigh: number[],
  iLowHigh: number[] = IAQI_LEVELS,
): number | undefined {
  if (conc === undefined || !Number.isFinite(conc) || conc < 0) {
    return undefined;
  }
  const maxIdx = Math.min(cLowHigh.length, iLowHigh.length) - 1;
  if (conc <= cLowHigh[0]) return iLowHigh[0];
  for (let i = 1; i <= maxIdx; i++) {
    if (conc <= cLowHigh[i]) {
      const cLo = cLowHigh[i - 1];
      const cHi = cLowHigh[i];
      const iLo = iLowHigh[i - 1];
      const iHi = iLowHigh[i];
      return ((iHi - iLo) / (cHi - cLo)) * (conc - cLo) + iLo;
    }
  }
  return iLowHigh[maxIdx];
}

// China HJ 633-2012 AQI breakpoints (μg/m³, CO in mg/m³)
const CN_PM25 = [0, 35, 75, 115, 150, 250, 350, 500];
const CN_PM10 = [0, 50, 150, 250, 350, 420, 500, 600];
const CN_O3 = [0, 160, 200, 300, 400, 800, 1000, 1200];
const CN_NO2 = [0, 100, 200, 700, 1200, 2340, 3090, 3840];
const CN_SO2 = [0, 150, 500, 650, 800, 1600, 2100, 2620];
const CN_CO = [0, 5, 10, 35, 60, 90, 120, 150];

// US EPA AQI breakpoints (PM2.5 2024 update; gases converted from μg/m³ to ppb / ppm)
const US_PM25 = [0, 9.0, 35.4, 55.4, 125.4, 225.4, 325.4, 500.4];
const US_PM10 = [0, 54, 154, 254, 354, 424, 504, 604];
const US_O3_PPB = [0, 54, 70, 85, 105, 200];
const US_NO2_PPB = [0, 53, 100, 360, 649, 1249, 1649, 2049];
const US_SO2_PPB = [0, 35, 75, 185, 304, 604, 804, 1004];
const US_CO_PPM = [0, 4.4, 9.4, 12.4, 15.4, 30.4, 40.4, 50.4];

export function computeCnAqi(p: PollutantInputs): number | undefined {
  const subs = [
    piecewiseAqi(p.pm25, CN_PM25),
    piecewiseAqi(p.pm10, CN_PM10),
    piecewiseAqi(p.o3, CN_O3),
    piecewiseAqi(p.no2, CN_NO2),
    piecewiseAqi(p.so2, CN_SO2),
    piecewiseAqi(p.coMgM3, CN_CO),
  ].filter((v): v is number => v !== undefined);

  if (subs.length === 0) return undefined;
  return Math.round(Math.max(...subs));
}

export function computeUsAqi(p: PollutantInputs): number | undefined {
  const o3Ppb = p.o3 !== undefined ? p.o3 / 1.96 : undefined;
  const no2Ppb = p.no2 !== undefined ? p.no2 / 1.88 : undefined;
  const so2Ppb = p.so2 !== undefined ? p.so2 / 2.62 : undefined;
  const coPpm = p.coMgM3 !== undefined ? p.coMgM3 / 1.145 : undefined;

  const subs = [
    piecewiseAqi(p.pm25, US_PM25),
    piecewiseAqi(p.pm10, US_PM10),
    piecewiseAqi(o3Ppb, US_O3_PPB, [0, 50, 100, 150, 200, 300]),
    piecewiseAqi(no2Ppb, US_NO2_PPB),
    piecewiseAqi(so2Ppb, US_SO2_PPB),
    piecewiseAqi(coPpm, US_CO_PPM),
  ].filter((v): v is number => v !== undefined);

  if (subs.length === 0) return undefined;
  return Math.round(Math.max(...subs));
}
