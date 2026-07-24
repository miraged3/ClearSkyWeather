# 第三方资源说明

## Meteocons

本项目使用 Meteocons 的填充风格静态 SVG 和 Lottie 天气图标。

- 作者：Bas Milius
- 项目：https://github.com/basmilius/meteocons
- 版本：`@meteocons/svg-static` 0.1.0、`@meteocons/lottie` 0.1.0
- 许可：MIT

完整许可文本随图标资源保存在 `src/ClearSky.Weather/Assets/Meteocons/LICENSE.txt`。

实时天气动画使用 Windows Community Toolkit 的 Lottie-Windows 渲染；对应 NuGet 包的许可信息随依赖包提供。

## Open-Meteo

本项目通过 Open-Meteo 获取天气预报、空气质量和地理搜索数据。

- 项目：https://open-meteo.com/
- 数据许可：Creative Commons Attribution 4.0 International（CC BY 4.0）
- 许可说明：https://open-meteo.com/en/license
- 空气质量数据来源：Copernicus Atmosphere Monitoring Service（CAMS）
- 地理数据来源：GeoNames

应用界面会在展示 Open-Meteo 天气数据时提供来源链接。本项目对供应商响应进行了字段映射、中文描述转换和缓存处理。

## BigDataCloud

本项目使用 BigDataCloud 免费客户端反向地理编码 API，将用户授权后由设备实时取得的坐标解析为城市和地方名称。

- 项目：https://www.bigdatacloud.com/
- 免费 API：https://www.bigdatacloud.com/free-api
- 合理使用说明：https://www.bigdatacloud.com/docs/article/why-is-reverse-geocoding-api-free

请求由用户设备直接发出，不用于服务端、批量或第三方坐标查询。BigDataCloud 会结合请求 IP 与坐标的匿名信号改善其定位数据；应用仅保存返回的显示地名和用户设备定位记录。
