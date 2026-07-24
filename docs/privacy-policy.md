# 晴空天气隐私声明 / ClearSky Weather Privacy Policy

生效日期：2026 年 7 月 24 日

最后更新：2026 年 7 月 24 日

运营者与发布者：Mirage

本隐私声明适用于 Windows 应用“晴空天气”（英文名：ClearSky Weather，以下简称“本应用”），说明本应用访问、使用、存储和传输信息的方式。

## 1. 概要

本应用无需注册账户，不包含广告，也未集成由 Mirage 运营的分析、用户画像或遥测服务。Mirage 不运营用于接收本应用用户数据的服务器，不出售或出租用户信息。

为了提供城市搜索、定位天气、天气预报、空气质量和天气预警等功能，本应用会从用户设备直接连接第三方天气及地理服务。相关服务可能收到搜索关键词、地理坐标、语言设置、IP 地址及完成请求所必需的技术信息。

## 2. 本应用处理的信息

### 2.1 手动选择的城市

当用户搜索城市时，本应用会将用户输入的城市关键词和应用语言发送给当前选择的天气服务，以返回匹配地点。用户选择的城市名称、坐标、时区和默认城市状态会保存在设备上的应用专属本地数据库中。

### 2.2 设备位置

本应用仅在用户选择“使用当前位置”并由 Windows 授予位置权限后访问设备位置。获取的位置会用于：

- 通过 BigDataCloud 将坐标解析为城市或地区名称；
- 向当前选择的天气服务请求该位置的天气、空气质量和天气预警；
- 在设备本地保存当前地点，以便恢复城市选择和显示缓存。

选择当前位置作为当前城市后，本应用可能在后续天气刷新时再次获取设备位置，以更新当地天气。用户可以改用手动选择的城市，或在 Windows 的位置隐私设置中撤销本应用的位置权限。

### 2.3 天气数据与通知

本应用会在设备本地缓存天气实况、预报、空气质量、天气预警、数据来源以及已通知的预警标识，用于提高启动速度、支持短时离线显示并避免重复通知。

天气预警通知默认关闭。用户开启该功能后，本应用可以注册 Windows 后台任务，定期向当前天气服务查询默认城市的预警，并通过 Windows 通知显示结果。用户可随时在本应用设置中关闭天气预警通知。

### 2.4 应用设置

本应用会在设备本地保存应用语言、温度单位、主题、背景模式、启动刷新设置、天气服务选择、通知开关、窗口大小和位置等偏好。

### 2.5 和风天气凭据

如果用户主动启用可选的和风天气服务，本应用会保存用户提供的 API Host，并将 API Key 存入 Windows 凭据保险箱（PasswordVault）。API Key 仅用于向用户配置的和风天气 HTTPS 服务地址进行身份验证。用户可在设置中清空 API Key 并保存，以移除该凭据。

### 2.6 自定义背景图片

本应用只访问用户通过系统文件选择器主动选择的图片。裁切后的图片副本保存在应用专属本地目录中，仅用于显示应用背景，不会由本应用上传给 Mirage 或天气服务。用户可以使用“恢复默认”删除该副本。

### 2.7 网络技术信息

第三方服务在接收网络请求时通常会自动收到 IP 地址、请求时间、请求 URL、设备网络环境产生的标头等技术信息。此类信息由相应第三方依据其隐私政策处理，Mirage 无法访问或控制其服务器日志。

## 3. 第三方服务与信息披露

本应用可能将信息直接发送给以下服务：

- **Open-Meteo**（默认天气服务）：接收城市搜索关键词，或地点坐标和请求参数，用于提供地理搜索、天气预报和空气质量信息。隐私与条款：<https://open-meteo.com/en/terms>
- **BigDataCloud**：在使用设备位置时接收地理坐标和语言参数，用于将坐标解析为城市或地区名称。隐私政策：<https://www.bigdatacloud.com/privacy-and-cookie-policy>
- **和风天气 / QWeather**（用户主动启用时）：接收城市搜索关键词，或地点坐标、语言参数及 API Key，用于提供地理搜索、天气、空气质量和天气预警。条款与隐私：<https://dev.qweather.com/docs/terms/tos/>
- **Microsoft Windows 与 Microsoft Store**：提供应用分发、位置权限、凭据保险箱、后台任务及系统通知等平台能力。Microsoft 对其独立收集的信息按照其隐私声明处理：<https://privacy.microsoft.com/privacystatement>

第三方服务可能在用户所在国家或地区以外处理信息。其数据保存期限、安全措施和用户权利请求由各自政策决定。请在使用相关功能前阅读对应政策。

除上述为实现用户请求的功能所必需的服务外，Mirage 不会通过本应用向广告商、数据经纪商或其他第三方出售、出租或披露用户信息。法律要求时的披露不受此限。

## 4. 本地存储、保存期限与安全

本应用管理的数据主要保存在 Windows 提供的应用专属本地存储中；和风天气 API Key 保存在 Windows 凭据保险箱中。与第三方服务的连接要求使用 HTTPS。本应用采取与其性质相适应的措施保护本地数据，但任何存储或传输方式都无法保证绝对安全。

本地城市、设置、缓存、通知记录和自定义背景通常会保留至被用户删除、被新数据替换、应用数据被 Windows 重置，或应用被卸载。缓存过期后不再被视为最新数据，但数据库记录可能继续保留到后续更新、重置或卸载。

第三方服务可能根据各自政策保存请求日志。例如，Open-Meteo 当前声明其免费 API 的故障排查日志可能包含 IP 地址或地理坐标，并在 90 天后删除；该期限可能由 Open-Meteo 更新，请以其最新政策为准。

## 5. 用户的选择与控制

用户可以：

- 拒绝或在 Windows 设置中撤销位置权限，并继续通过手动搜索城市使用本应用；
- 在城市页面移除已保存的城市或设备定位记录；
- 在设置中关闭天气预警通知，从而注销本应用注册的后台预警任务；
- 清空并保存和风天气 API Key；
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

Last updated: July 24, 2026

Operator and publisher: Mirage

This Privacy Policy applies to the Windows application ClearSky Weather (the “App”) and explains how the App accesses, uses, stores, and transmits information.

### 1. Summary

The App does not require an account, contains no advertising, and does not integrate analytics, profiling, or telemetry services operated by Mirage. Mirage does not operate a server that receives App user data and does not sell or rent user information.

To provide city search, location-based weather, forecasts, air quality, and weather alerts, the App connects directly from the user's device to third-party weather and geolocation services. Those services may receive search terms, geographic coordinates, language preferences, IP addresses, and technical information necessary to complete a request.

### 2. Information processed by the App

#### 2.1 Manually selected cities

When a user searches for a city, the App sends the entered search term and App language to the selected weather service. The selected city name, coordinates, time zone, and default-city status are stored in the App's local database on the device.

#### 2.2 Device location

The App accesses device location only after the user selects “Use current location” and Windows grants location permission. The location is used to:

- ask BigDataCloud to resolve coordinates into a city or locality name;
- request weather, air-quality, and weather-alert information for that location from the selected weather service; and
- store the current location locally to restore the city selection and display cached information.

After current location is selected as the current city, the App may access location again during later weather refreshes to keep local weather current. Users can switch to a manually selected city or revoke the App's location permission in Windows privacy settings.

#### 2.3 Weather data and notifications

The App locally caches current conditions, forecasts, air quality, weather alerts, attribution information, and identifiers of alerts already shown. This improves startup time, supports limited offline display, and avoids duplicate notifications.

Weather-alert notifications are off by default. If enabled, the App may register a Windows background task that periodically checks the selected weather service for alerts affecting the default city and displays results through Windows notifications. Users can disable weather-alert notifications in the App at any time.

#### 2.4 App preferences

The App locally stores preferences such as language, temperature unit, theme, background mode, startup refresh behavior, selected weather service, notification setting, and window size and position.

#### 2.5 QWeather credentials

If the user enables the optional QWeather service, the App saves the provided API Host and stores the API Key in Windows PasswordVault. The API Key is used only to authenticate requests to the user-configured QWeather HTTPS service address. Users can remove it by clearing the API Key and saving the settings.

#### 2.6 Custom background images

The App accesses only an image the user actively selects through the system file picker. A cropped copy is stored in the App's local folder and is used only as the App background. The App does not upload this image to Mirage or weather services. Users can delete the copy with “Reset.”

#### 2.7 Network technical information

When third-party services receive network requests, they normally receive technical information such as the IP address, request time, request URL, and headers generated by the device's network environment. Those third parties process such information under their own privacy policies. Mirage cannot access or control their server logs.

### 3. Third-party services and disclosure

The App may send information directly to:

- **Open-Meteo** (default weather service): city search terms, or location coordinates and request parameters, to provide location search, weather forecasts, and air-quality information. Terms and privacy: <https://open-meteo.com/en/terms>
- **BigDataCloud**: geographic coordinates and language parameters when device location is used, to resolve coordinates into a city or locality. Privacy policy: <https://www.bigdatacloud.com/privacy-and-cookie-policy>
- **QWeather** (only when enabled by the user): city search terms, or location coordinates, language parameters, and the API Key, to provide location search, weather, air quality, and weather alerts. Terms and privacy: <https://dev.qweather.com/en/docs/terms/tos/>
- **Microsoft Windows and Microsoft Store**: platform functions such as App distribution, location permission, PasswordVault, background tasks, and system notifications. Microsoft independently processes information under its privacy statement: <https://privacy.microsoft.com/privacystatement>

Third-party services may process information outside the user's country or region. Their own policies govern retention, security practices, and data-subject requests. Users should review the relevant policy before using those features.

Except for services necessary to perform functions requested by the user, Mirage does not use the App to sell, rent, or disclose user information to advertisers, data brokers, or other third parties, unless disclosure is required by law.

### 4. Local storage, retention, and security

Data managed by the App is primarily stored in Windows application-specific local storage. The QWeather API Key is stored in Windows PasswordVault. Connections to third-party services are required to use HTTPS. The App uses safeguards appropriate to the nature of the information, but no method of storage or transmission can be guaranteed completely secure.

Local cities, settings, caches, notification records, and custom backgrounds are generally retained until deleted by the user, replaced by newer data, reset through Windows, or removed when the App is uninstalled. Expired cache entries are no longer treated as current, but database records may remain until a later update, reset, or uninstall.

Third-party services may retain request logs under their own policies. For example, Open-Meteo currently states that troubleshooting logs for its free API may contain IP addresses or geographic coordinates and are deleted after 90 days. Open-Meteo may update that period; its latest policy controls.

### 5. User choices and controls

Users can:

- deny or revoke location permission in Windows settings and continue using manually searched cities;
- remove saved cities or the saved device-location entry from the Cities page;
- turn off weather-alert notifications, which unregisters the App's background alert task;
- clear and save the QWeather API Key;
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
