# 第三方资源与服务说明 / Third-Party Notices

## Meteocons

本项目使用 Meteocons 的填充风格静态 SVG 与 Lottie 天气图标。

- 作者：Bas Milius
- 项目：<https://github.com/basmilius/meteocons>
- 许可：MIT

图标与动画资源存放在 `public/assets/meteocons/`，通过 `lottie-web`（MIT License）在前端渲染。

## Open-Meteo

本项目默认通过 Open-Meteo 获取天气预报、空气质量和地理搜索数据。

- 项目：<https://open-meteo.com/>
- 数据许可：Creative Commons Attribution 4.0 International（CC BY 4.0）
- 许可说明：<https://open-meteo.com/en/license>
- 空气质量数据来源：Copernicus Atmosphere Monitoring Service（CAMS）
- 地理数据来源：GeoNames

应用界面会在展示 Open-Meteo 天气数据时提供来源链接。本项目对供应商响应进行了字段映射、双语描述转换和本地缓存处理。

## BigDataCloud

本项目使用 BigDataCloud 客户端反向地理编码 API，将用户授权后由设备取得的坐标解析为城市和地方名称。

- 项目：<https://www.bigdatacloud.com/>
- 免费 API：<https://www.bigdatacloud.com/free-api>
- 合理使用说明：<https://www.bigdatacloud.com/docs/article/why-is-reverse-geocoding-api-free>

请求由用户设备直接发出，不用于服务端或批量查询。

## OpenStreetMap Nominatim & Map Tiles

当 BigDataCloud 反向地理编码不可用时，本项目使用 OpenStreetMap Nominatim 作为备用反向地理编码服务；在降水雷达弹窗中使用 OpenStreetMap 标准地图瓦片作为底图。

- 数据版权：© OpenStreetMap contributors
- 数据许可：Open Database License（ODbL 1.0）
- 版权与使用说明：<https://www.openstreetmap.org/copyright>

## RainViewer

当用户打开降水雷达视图时，本项目通过 RainViewer Public API 获取实时降水雷达时间帧与瓦片图层。

- 官网：<https://www.rainviewer.com/>
- API 说明：<https://www.rainviewer.com/api.html>

## 和风天气 / QWeather

用户在设置中主动配置 API Host 与 API Key 后，可通过和风天气获取实况、预报、中国标准空气质量与天气灾害预警。

- 官网：<https://www.qweather.com/>
- 服务条款：<https://dev.qweather.com/docs/terms/tos/>

## Weather Underground (PWS)

用户在设置中主动配置 Weather Underground API Key 后，可发现附近个人气象站（PWS）并叠加站点实测数据。

- 官网：<https://www.wunderground.com/>
- 隐私政策：<https://www.wunderground.com/privacy-policy>

## 主要开源框架与库

- **Tauri**（Apache-2.0 / MIT）：<https://v2.tauri.app/>
- **React**（MIT）：<https://react.dev/>
- **Tailwind CSS**（MIT）：<https://tailwindcss.com/>
- **Lucide Icons**（ISC）：<https://lucide.dev/>
- **lottie-web**（MIT）：<https://github.com/airbnb/lottie-web>
