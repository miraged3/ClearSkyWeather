# 晴空天气隐私声明 / ClearSky Weather Privacy Policy

生效日期：2026 年 7 月 24 日

最后更新：2026 年 12 月 6 日

运营者与发布者：Mirage

本隐私声明适用于 Windows 应用“晴空天气”（英文名：ClearSky Weather，以下简称“本应用”），说明本应用访问、使用、存储和传输信息的方式。

## 1. 概要

本应用无需注册账户，不包含广告，也未集成由 Mirage 运营的分析、用户画像或遥测服务。Mirage 不运营用于接收本应用用户数据的服务器，不出售或出租用户信息。

为了提供城市搜索、定位天气、天气预报、空气质量、个人气象站实测与天气预警等功能，本应用会从用户设备直接连接第三方天气及地理服务。相关服务可能收到搜索关键词、地理坐标、语言设置、IP 地址及完成请求所必需的技术信息。

## 2. 本应用处理的信息

### 2.1 手动选择的城市

当用户搜索城市时，本应用会将用户输入的城市关键词和应用语言发送给当前选择的天气服务，以返回匹配地点。用户选择的城市名称、坐标、时区、可选的个人气象站绑定信息及当前城市状态会保存在设备上的应用专属本地存储中。

### 2.2 设备位置

本应用仅在用户主动触发定位（如点击“定位”或在当前位置页面刷新）并由系统授予位置权限后，通过 Windows 位置服务访问设备坐标。若用户未开启或拒绝位置权限，本应用不会回退至第三方 IP 定位服务，而会在界面提示用户开启位置权限或手动搜索城市。获取的坐标仅用于：

- 通过 BigDataCloud（备用：OpenStreetMap Nominatim）将坐标解析为城市或地区名称；
- 向当前选择的天气服务（或用户主动触发时的个人气象站发现接口）请求该位置的天气、空气质量与预警信息；
- 在设备本地保存当前地点，以便恢复城市选择和显示缓存。

用户可随时改用手动选择的城市，或在 Windows 的位置隐私设置中撤销本应用的位置权限。

### 2.3 天气数据、缓存与通知

本应用会在设备本地缓存天气实况、预报、空气质量、天气预警与数据来源信息，缓存按服务商、地点、语言及绑定站点区分，默认有效期为 10 分钟，用于提高启动与切换速度并支持断网兜底显示。

气象预警通知默认关闭。用户在设置中开启该功能后，本应用会在后台定时刷新或更新天气获取新预警时，记录已通知的预警标识（避免重复打扰）并通过 Windows 系统通知展示预警内容。用户可随时在设置中关闭预警通知。

### 2.4 应用设置

本应用会在设备本地保存应用语言、温度/气压/风速/降水量单位、主题模式、预报视图模式、背景动画开关、启动刷新设置、预警通知开关、最小化到托盘偏好、窗口大小与位置、开机自启状态以及天气服务选择。

### 2.5 第三方服务凭据（和风天气 / Weather Underground）

如果用户主动配置可选的和风天气（QWeather）或 Weather Underground 个人气象站（PWS）服务，本应用会在本地保存用户提供的和风 API Host，并将和风天气 API Key 与 Weather Underground API Key 存入 **Windows 凭据管理器（Credential Manager）**。这些凭据仅用于向用户配置的服务端进行身份验证。用户可在设置中清空对应密钥，以从凭据管理器中删除。

### 2.6 自定义背景图片

本应用只访问用户通过系统文件选择器主动选择的图片。裁切后的图片副本保存在设备本地的应用专属 IndexedDB 存储中，仅用于显示应用背景，不会由本应用上传给 Mirage 或任何第三方服务。用户可以使用“恢复默认”删除该副本。

### 2.7 网络技术信息

第三方服务在接收网络请求时通常会自动收到 IP 地址、请求时间、请求 URL、设备网络环境产生的标头等技术信息。此类信息由相应第三方依据其隐私政策处理，Mirage 无法访问或控制其服务器日志。

## 3. 第三方服务与信息披露

本应用可能将信息直接发送给以下服务：

- **Open-Meteo**（默认天气服务）：接收城市搜索关键词，或地点坐标和请求参数，用于提供地理搜索、天气预报和空气质量信息。隐私与条款：<https://open-meteo.com/en/terms>
- **BigDataCloud**（默认反向地理编码）：在使用设备位置时接收地理坐标和语言参数，用于将坐标解析为城市或地区名称。隐私政策：<https://www.bigdatacloud.com/privacy-and-cookie-policy>
- **OpenStreetMap Nominatim & Map Tiles**（备用反向地理编码与降水雷达底图瓦片）：仅当 BigDataCloud 不可用时用于解析地名，或仅在用户主动打开“降水雷达”窗口时按坐标加载地图瓦片。隐私政策：<https://osmfoundation.org/wiki/Privacy_Policy>
- **RainViewer**（仅在用户主动打开“降水雷达”窗口时）：接收地图视野瓦片坐标，用于加载实时降水雷达回波图层。官网：<https://www.rainviewer.com/>
- **GitHub Releases API**（仅在用户主动点击“检查更新”时）：用于比对应用最新公开版本。隐私声明：<https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement>
- **和风天气 / QWeather**（仅在用户主动启用并填写凭据时）：接收城市搜索关键词，或地点坐标 / 城市 ID、语言参数及 API Key，用于提供地理搜索、天气、空气质量和天气预警。条款与隐私：<https://dev.qweather.com/docs/terms/tos/>
- **Weather Underground / The Weather Company**（仅在用户主动填写 PWS API Key 并查询或绑定气象站时）：接收地点坐标或气象站 ID 及 API Key，用于发现附近个人气象站及读取实测数据。隐私政策：<https://www.wunderground.com/privacy-policy>
- **Microsoft Windows 与 Microsoft Store**：提供应用分发、位置权限、系统凭据管理器及桌面集成能力。Microsoft 对其独立收集的信息按照其隐私声明处理：<https://privacy.microsoft.com/privacystatement>

第三方服务可能在用户所在国家或地区以外处理信息。其数据保存期限、安全措施和用户权利请求由各自政策决定。请在使用相关功能前阅读对应政策。

除上述为实现用户请求的功能所必需的服务外，Mirage 不会通过本应用向广告商、数据经纪商或其他第三方出售、出租或披露用户信息。法律要求时的披露不受此限。

## 4. 本地存储、保存期限与安全

本应用管理的城市列表、偏好与天气缓存保存在应用专属本地存储（WebView2 `localStorage` 与 `IndexedDB`）中；和风天气与 Weather Underground API Key 保存在 Windows 凭据管理器中。与第三方服务的连接均要求使用 HTTPS。本应用采取与其性质相适应的措施保护本地数据，但任何存储或传输方式都无法保证绝对安全。

本地城市、设置、缓存和自定义背景通常会保留至被用户删除、被新数据替换、应用数据被系统清除，或应用被卸载。

第三方服务可能根据各自政策保存请求日志。例如，Open-Meteo 当前声明其免费 API 的故障排查日志可能包含 IP 地址或地理坐标，并在 90 天后删除；该期限可能由 Open-Meteo 更新，请以其最新政策为准。

## 5. 用户的选择与控制

用户可以：

- 拒绝或在 Windows 设置中撤销位置权限，并继续通过手动搜索城市使用本应用；
- 在城市页面移除已保存的城市或设备定位记录；
- 在设置中清空和风天气或 Weather Underground API Key，以将其从凭据管理器删除；
- 恢复默认背景，以删除本地自定义背景副本；
- 通过 Windows 的应用设置重置或卸载本应用，以清除本应用管理的本地数据。

由于 Mirage 不运营本应用的账户或数据服务器，Mirage 通常无法远程查看、导出或删除设备上的本地数据。对于第三方服务持有的数据，请按照相应第三方隐私政策中的方式联系该服务。

## 6. 儿童隐私

本应用面向一般用户，不以儿童为目标，也不会有意要求儿童提供姓名、联系方式或账户资料。如果适用法律要求监护人同意，儿童应在监护人指导下使用定位和联网功能。

## 7. 声明更新

当本应用的数据处理方式或功能发生变化时，本声明可能更新。更新后的版本会公布新的“最后更新”日期。重大变化将在适用法律要求的范围内通过适当方式告知用户。

## 8. 联系方式

隐私问题、意见或权利请求可联系发布者 Mirage：

<https://github.com/miraged3/ClearSkyWeather/issues>

请勿在公开问题中提交精确位置、API Key 或其他敏感信息；如需提供此类信息，请先请求非公开联系方式。

---

## English Version

Effective date: July 24, 2026

Last updated: December 6, 2026

Operator and publisher: Mirage

This Privacy Policy applies to the Windows application ClearSky Weather (the “App”) and explains how the App accesses, uses, stores, and transmits information.

### 1. Summary

The App does not require an account, contains no advertising, and does not integrate analytics, profiling, or telemetry services operated by Mirage. Mirage does not operate a server that receives App user data and does not sell or rent user information.

To provide city search, location-based weather, forecasts, air quality, personal weather station observations, and weather alerts, the App connects directly from the user's device to third-party weather and geolocation services. Those services may receive search terms, geographic coordinates, language preferences, IP addresses, and technical information necessary to complete a request.

### 2. Information processed by the App

#### 2.1 Manually selected cities

When a user searches for a city, the App sends the entered search term and App language to the selected weather service. The selected city name, coordinates, time zone, optional personal weather station binding, and active-city state are stored in the App's local storage on the device.

#### 2.2 Device location

The App accesses device coordinates via Windows location services only when the user actively requests location (such as clicking “Locate” or refreshing while a device-location entry is active) and location permission is granted by the OS. If permission is denied or unavailable, the App does not fall back to third-party IP geolocation; instead, it informs the user that location permission is disabled so they can enable it or search manually. When obtained, coordinates are used only to:

- ask BigDataCloud (with OpenStreetMap Nominatim as fallback) to resolve coordinates into a city or locality name;
- request weather, air-quality, and alert information for that location from the selected weather service (or nearby PWS stations when explicitly requested); and
- store the current location locally to restore the city selection and display cached information.

Users can switch to a manually selected city or revoke location permission in Windows privacy settings at any time.

#### 2.3 Weather data, cache, and notifications

The App locally caches current conditions, forecasts, air quality, weather alerts, and provider metadata by provider, location, language, and bound PWS station for 10 minutes to improve responsiveness and provide offline fallback.

Weather-alert notifications are off by default. When enabled by the user in Settings, the App tracks identifiers of alerts already shown locally (to avoid duplicates) and displays Windows notifications when new alerts are retrieved during refreshes or background polling. Users can disable alert notifications at any time.

#### 2.4 App preferences

The App locally stores preferences such as language, temperature/pressure/wind/precipitation units, theme mode, forecast view mode, weather animation toggle, startup refresh behavior, alert notification toggle, minimize-to-tray preference, window size and position, autostart preference, and selected weather service.

#### 2.5 Third-party credentials (QWeather / Weather Underground)

If the user enables the optional QWeather service or Weather Underground PWS integration, the App saves the provided QWeather API Host locally and stores the QWeather API Key and Weather Underground API Key in **Windows Credential Manager**. These credentials are used solely to authenticate requests to those user-configured services. Users can remove them at any time by clearing the corresponding key in Settings.

#### 2.6 Custom background images

The App accesses only an image the user actively selects through the system file picker. A cropped copy is stored locally in the App's IndexedDB storage and is used only as the App background. The App does not upload this image to Mirage or any third party. Users can delete the copy with “Reset.”

#### 2.7 Network technical information

When third-party services receive network requests, they normally receive technical information such as the IP address, request time, request URL, and headers generated by the device's network environment. Those third parties process such information under their own privacy policies. Mirage cannot access or control their server logs.

### 3. Third-party services and disclosure

The App may send information directly to:

- **Open-Meteo** (default weather service): city search terms, or location coordinates and request parameters, to provide location search, weather forecasts, and air-quality information. Terms and privacy: <https://open-meteo.com/en/terms>
- **BigDataCloud** (primary reverse geocoding): geographic coordinates and language parameters when device location is used, to resolve coordinates into a city or locality. Privacy policy: <https://www.bigdatacloud.com/privacy-and-cookie-policy>
- **OpenStreetMap Nominatim & Map Tiles** (fallback reverse geocoding and radar map tiles): coordinates and language parameters only if BigDataCloud is unavailable, or map tile coordinates only when the user actively opens the Precipitation Radar window. Privacy policy: <https://osmfoundation.org/wiki/Privacy_Policy>
- **RainViewer** (only when the user opens the Precipitation Radar window): tile coordinates to display live precipitation radar layers. Website: <https://www.rainviewer.com/>
- **GitHub Releases API** (only when the user clicks “Check for updates”): retrieves the latest public release metadata. Privacy statement: <https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement>
- **QWeather** (only when configured by the user): city search terms, or location coordinates / city ID, language parameters, and the API Key, to provide location search, weather, air quality, and weather alerts. Terms and privacy: <https://dev.qweather.com/en/docs/terms/tos/>
- **Weather Underground / The Weather Company** (only when the user provides a PWS API Key and looks up or binds a station): coordinates or station ID and the API Key, to discover nearby stations and retrieve PWS observations. Privacy policy: <https://www.wunderground.com/privacy-policy>
- **Microsoft Windows and Microsoft Store**: platform functions such as App distribution, location permission, Credential Manager, and desktop integration. Microsoft independently processes information under its privacy statement: <https://privacy.microsoft.com/privacystatement>

Third-party services may process information outside the user's country or region. Their own policies govern retention, security practices, and data-subject requests. Users should review the relevant policy before using those features.

Except for services necessary to perform functions requested by the user, Mirage does not use the App to sell, rent, or disclose user information to advertisers, data brokers, or other third parties, unless disclosure is required by law.

### 4. Local storage, retention, and security

Data managed by the App is stored in application-specific local storage (WebView2 `localStorage` and `IndexedDB`). QWeather and Weather Underground API Keys are stored in Windows Credential Manager. Connections to third-party services require HTTPS. The App uses safeguards appropriate to the nature of the information, but no method of storage or transmission can be guaranteed completely secure.

Local cities, settings, caches, and custom backgrounds are generally retained until deleted by the user, replaced by newer data, reset through Windows, or removed when the App is uninstalled.

Third-party services may retain request logs under their own policies. For example, Open-Meteo currently states that troubleshooting logs for its free API may contain IP addresses or geographic coordinates and are deleted after 90 days. Open-Meteo may update that period; its latest policy controls.

### 5. User choices and controls

Users can:

- deny or revoke location permission in Windows settings and continue using manually searched cities;
- remove saved cities or the saved device-location entry from the Cities page;
- clear the QWeather or Weather Underground API Key in Settings to remove it from Credential Manager;
- reset the background to delete the local custom-background copy; and
- reset or uninstall the App through Windows settings to clear local data managed by the App.

Because Mirage does not operate App accounts or a user-data server, Mirage generally cannot remotely view, export, or delete data stored locally on a user's device. Requests concerning data held by a third-party service should be directed to that service using the methods in its privacy policy.

### 6. Children's privacy

The App is intended for a general audience and is not directed to children. It does not intentionally ask children for names, contact details, or account information. Where parental consent is required by applicable law, children should use location and network features with a parent or guardian.

### 7. Changes to this policy

This policy may be updated when the App's features or data practices change. The updated version will show a new “Last updated” date. Material changes will be communicated in an appropriate manner where required by applicable law.

### 8. Contact

For privacy questions, feedback, or rights requests, contact the publisher, Mirage:

<https://github.com/miraged3/ClearSkyWeather/issues>

Do not post precise location, API Keys, or other sensitive information in a public issue. If such information is necessary, first request a private contact method.
