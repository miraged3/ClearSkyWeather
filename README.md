# 晴空天气（ClearSky Weather）

原生 Windows 天气应用。当前仓库包含 WinUI 3、MVVM、SQLite、单项目 MSIX 和可替换天气供应商接口的首个可运行骨架。

## 开发环境

- Windows 10 1809 或更高版本，建议 Windows 11。
- Visual Studio 2026，安装 **WinUI application development** 工作负载；或安装 .NET 10 SDK 与 WinUI 3 CLI 模板。
- Windows 开发者模式。

## 构建

```powershell
dotnet restore ClearSky.Weather.sln
dotnet build ClearSky.Weather.sln -c Debug -p:Platform=x64
dotnet test tests/ClearSky.Weather.Tests/ClearSky.Weather.Tests.csproj -c Debug
```

生成未签名 MSIX：

```powershell
dotnet build src/ClearSky.Weather/ClearSky.Weather.csproj `
  -c Release `
  -p:Platform=x64 `
  -p:GenerateAppxPackageOnBuild=true
```

默认天气数据来自 `MockWeatherProvider`。和风天气适配器已经实现城市搜索、实时天气、24 小时预报、7 天预报、实时空气质量和天气预警；真实凭据不得提交到仓库。

运行应用后点击左下角“设置”，选择和风天气，填写专属 API Host 和 API Key 并保存。API Host 可以填写裸域名、`http://` 或 `https://` 地址，应用会统一规范为 HTTPS。设置会在下一次天气刷新时生效，无需重启应用。普通配置保存在应用本地设置中，API Key 保存在 Windows 凭据保险箱中。

点击“城市”可以搜索城市并切换天气位置。用户选择过的城市会保存在本地，应用下次启动时自动恢复当前城市；城市搜索结果本身不会作为城市库批量保存。

城市页也可以使用设备的大致位置。应用仅在用户点击“使用当前位置”时向 Windows 请求一次位置，不会持续跟踪；定位成功后会替换上一次定位记录并设为当前城市。若位置权限被关闭，原有城市保持不变，用户可以从城市页直接打开 Windows 位置设置。

天气快照按城市和天气服务分别缓存在 SQLite 中，有效期为 10 分钟；空气质量使用独立缓存，有效期为 30 分钟。应用启动时会先显示本地快照；缓存过期后自动联网更新，更新失败时继续显示上次保存的数据。点击首页“刷新天气”会立即尝试获取最新数据。

首页突出当前温度和天气状态，并以紧凑指标展示体感温度、湿度、风力、降水量、气压和能见度；下方依次展示实时空气质量、逐小时预报和 7 天预报。供应商没有提供的当前天气详情会自动隐藏。云量和露点仍保留在统一天气模型中，供后续详情视图使用。空气质量包含当地 AQI、等级、首要污染物、健康建议、PM2.5、PM10 和数据来源。布局支持窄窗口、系统主题和 Windows 文字缩放。

天气状态使用随应用本地分发的 [Meteocons](https://github.com/basmilius/meteocons) 彩色图标。首页实时天气通过原生 Lottie 动画循环播放，小时和每日预报使用静态 SVG；系统关闭动画效果或动画无法渲染时自动显示静态图标。第三方资源许可见 [third-party-notices.md](docs/third-party-notices.md)。

设置页可以切换摄氏度/华氏度、跟随系统/浅色/深色主题，并决定打开应用时是否自动更新天气。温度和主题在保存后生效；关闭自动更新时优先显示上次缓存，当前城市没有缓存时仍会进行首次获取，用户也可以随时点击“刷新天气”。

应用会记住上次关闭时的普通窗口大小，并在下次启动时按当前显示器的缩放比例恢复。恢复尺寸会限制在当前显示器工作区内；最大化状态可以恢复，最小化状态不会跨启动保留。

当前城市存在生效预警时，首页显示预警横幅；点击预警可查看发布机构、有效时间、预警说明、预警标准、防御指南和数据来源。预警按城市和天气服务独立缓存 10 分钟，更新型预警会取代旧记录。

设置页可以开启天气预警通知。应用在启动、切换城市和前台刷新时检查新的或更新的预警；应用关闭后，Windows 也会在联网且系统条件允许时定期检查默认城市。后台任务申请每 30 分钟运行一次，但实际时间由 Windows 根据电量、资源和用户的后台活动设置决定。同一预警不会重复通知，点击 Windows 通知可直接打开对应预警详情。

桌面客户端中的 API Key 无法做到绝对保密，生产发行前应在和风天气控制台设置最小权限与调用限制。详细约束见 [和风天气对接规范](docs/qweather-integration.md)。

## 项目结构

- `src/ClearSky.Weather`：WinUI 3、ViewModel 与 MSIX 清单。
- `src/ClearSky.Weather.Core`：供应商无关领域模型与接口。
- `src/ClearSky.Weather.Infrastructure`：SQLite、模拟数据及后续供应商适配器。
- `tests/ClearSky.Weather.Tests`：核心与基础设施测试。
- `docs`：技术设计和供应商对接文档。
