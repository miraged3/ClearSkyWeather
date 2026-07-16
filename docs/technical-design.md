# 晴空天气（ClearSky Weather）技术设计

## 1. 文档目标

本文定义一款面向 Windows 10/11 的天气应用的客户端技术方案。应用暂用工作名称 **晴空天气（ClearSky Weather）**；应用采用 **C#、.NET、WinUI 3、MVVM、SQLite 和 MSIX**，目标是在现代 Windows 体验、开发效率与可维护性之间取得平衡。

> 名称为可替换占位符。UI 中的显示名称、应用图标文字、MSIX 显示名称和商店素材应统一从品牌配置或资源文件读取；包身份名称应在首次公开发布前确定，之后避免随意变更，以保障用户升级路径。

### 1.1 首期范围

- 当前天气、小时预报与未来多日预报。
- 城市搜索、收藏、切换与最近访问城市。
- 系统定位与手动选择城市。
- 降雨、高温、恶劣天气等本地通知。
- 本地缓存、离线回显与上次数据展示。
- 浅色/深色主题、中文界面与基础无障碍支持。

### 1.2 非目标（首期）

- 自建气象数据平台或账号体系。
- 多设备云同步。
- 跨平台客户端。
- 精确到分钟级的持续后台刷新承诺；Windows 会对后台执行时间和频率实施调度限制。

## 2. 技术选型

| 层级 | 选型 | 用途 |
| --- | --- | --- |
| 运行时 | .NET（建议采用受支持的长期支持版本） | 应用运行、依赖注入、网络与异步能力 |
| UI | WinUI 3 + Windows App SDK | 原生 Windows 11 风格窗口、控件、主题与通知集成 |
| 架构 | MVVM + CommunityToolkit.Mvvm | 解耦页面和业务逻辑，简化命令、属性通知与测试 |
| 导航 | WinUI `Frame` 或 `NavigationView` | 在首页、城市管理和设置页之间导航 |
| 网络 | `IHttpClientFactory` + `System.Text.Json` | 调用天气、地理编码与空气质量 API |
| 数据 | SQLite + `Microsoft.Data.Sqlite` | 保存城市、天气快照、预警状态与设置 |
| 缓存 | SQLite + 内存缓存 | 减少请求、支持离线回显 |
| 打包 | MSIX | 安装、卸载、更新、身份及 Windows 能力声明 |
| 日志 | `Microsoft.Extensions.Logging` | 诊断接口失败、缓存与通知任务执行情况 |

**选择理由：** WinUI 3 提供现代 Windows 原生体验；C#/.NET 的桌面与网络生态成熟；MVVM 使数据刷新和页面展示可独立演进；SQLite 足以可靠地保存本地状态，而不需要在首期引入服务器端。

## 3. 总体架构

```text
┌─────────────────────────────────────────────────┐
│ WinUI 3 Views                                    │
│ 首页 / 城市管理 / 设置 / 预警详情                │
└───────────────────────┬─────────────────────────┘
                        │ 数据绑定、命令
┌───────────────────────▼─────────────────────────┐
│ ViewModels (MVVM)                                │
│ HomeViewModel / CitiesViewModel / SettingsViewModel│
└───────────────────────┬─────────────────────────┘
                        │
┌───────────────────────▼─────────────────────────┐
│ Application Services                              │
│ WeatherFacade / LocationService / AlertService    │
│ Provider Registry / CacheService / NotificationService│
└───────────────┬───────────────────┬──────────────┘
                │                   │
┌───────────────▼───────┐  ┌────────▼─────────────┐
│ 和风天气/其他供应商 API │  │ SQLite 本地数据库     │
└───────────────────────┘  └──────────────────────┘
```

依赖方向固定为 `View → ViewModel → Service → Repository/HTTP`。View 不直接访问网络、数据库或系统 API；服务不依赖具体页面控件。

## 4. 解决方案结构

建议在一个解决方案中按职责拆分，首期也可以先保留为单一应用项目内的文件夹，待测试与功能增加后再拆分项目。

```text
WeatherApp.sln
├── src/
│   ├── WeatherApp/                 # WinUI 3 可执行项目
│   │   ├── Views/
│   │   ├── ViewModels/
│   │   ├── Models/
│   │   ├── Services/
│   │   ├── Repositories/
│   │   ├── Converters/
│   │   ├── Assets/
│   │   ├── App.xaml
│   │   └── Package.appxmanifest
│   ├── WeatherApp.Core/            # 可测试的领域模型与接口（可选）
│   └── WeatherApp.Infrastructure/  # HTTP、SQLite 实现（可选）
├── tests/
│   └── WeatherApp.Tests/
└── docs/
    └── technical-design.md
```

## 5. 主要模块设计

### 5.1 页面与 ViewModel

| 页面 | ViewModel | 主要职责 |
| --- | --- | --- |
| 首页 | `HomeViewModel` | 选择城市、展示当前天气/预报、刷新状态与错误提示 |
| 城市管理 | `CitiesViewModel` | 搜索城市、添加收藏、排序、删除、设为默认城市 |
| 设置 | `SettingsViewModel` | 单位、主题、启动行为、通知开关与刷新策略 |
| 预警详情 | `AlertDetailViewModel` | 展示预警级别、有效时间、说明和处置建议 |

ViewModel 使用 `[ObservableProperty]` 管理界面状态，使用 `[RelayCommand]` 管理刷新、切换城市和保存设置等操作。任何网络命令都应暴露 `IsLoading`、错误信息和可重试入口，避免重复提交。

### 5.2 多供应商天气服务

应用核心不直接依赖任何天气供应商的 API、数据传输对象或天气代码。通过“统一领域模型 + 供应商适配器 + 服务注册表”隔离差异；首个适配器为**和风天气**，以后新增供应商只需实现相同契约并注册。

```text
HomeViewModel
    ↓
IWeatherFacade（缓存、选择供应商、降级策略）
    ↓
IWeatherProvider（供应商无关契约）
    ├── QWeatherProvider（和风天气，首期实现）
    ├── ProviderBWeatherProvider（后续）
    └── ProviderCWeatherProvider（后续）
          ↓
各供应商 HTTP Client、DTO 与认证方式
```

对应用层定义稳定且与供应商无关的接口：

```csharp
public interface IWeatherProvider
{
    string ProviderId { get; }
    WeatherCapabilities Capabilities { get; }

    Task<WeatherSnapshot> GetWeatherAsync(
        WeatherQuery query, CancellationToken ct);
    Task<IReadOnlyList<CitySearchResult>> SearchCitiesAsync(string keyword, CancellationToken ct);
}

public interface IWeatherFacade
{
    Task<WeatherResult> GetWeatherAsync(WeatherQuery query, CancellationToken ct);
    Task<IReadOnlyList<CitySearchResult>> SearchCitiesAsync(string keyword, CancellationToken ct);
}
```

- `WeatherSnapshot` 是应用内部统一模型，包含观测时间、当前天气、逐小时预报、每日预报、空气质量和预警；页面只消费此模型。
- `WeatherQuery` 包含标准化城市 ID 或经纬度、语言和刷新意图，不携带供应商特有参数。供应商数据统一映射为摄氏度，显示层再按用户设置格式化，避免单位设置污染领域模型和缓存。
- `WeatherCapabilities` 声明供应商是否支持分钟级降水、空气质量、预警、逐小时预报与城市搜索。UI 据此隐藏不可用内容或显示“当前数据源暂不支持”，而不是将空数据误认为天气正常。
- 每个供应商的 API DTO、认证方式、端点和天气代码映射均保留在各自适配器内部；适配器输出统一领域模型。
- 供应商异常统一转换为应用错误类型（认证失败、配额/限流、网络、数据格式、能力不支持），不将原始 HTTP/供应商错误泄漏到 ViewModel。
- 为每个请求设置超时并传入 `CancellationToken`；切换城市或关闭页面时取消无效请求。
- API Key 不写入源代码或提交到仓库。开发环境使用用户机密/环境变量，正式环境通过受控配置与发布流程注入。若供应商仅提供静态客户端 Key，需认识到桌面端无法完全保密；应设置最小权限、配额和来源限制，必要时经由自有后端代理。

#### 5.2.1 和风天气适配器（首期）

`QWeatherProvider` 负责调用和风天气提供的城市查询、实时天气、逐小时/每日预报、天气预警及可选空气质量等接口，并完成以下转换：

- 将和风天气的位置标识、经纬度和城市名称转换为内部 `Location` 与 `CitySearchResult`；GeoAPI 响应不作为本地城市库持久缓存，位置 ID 的保存须遵循供应商许可。
- 将和风天气天气代码映射到内部 `WeatherCondition` 枚举（晴、云、阴、雨、雪、雾霾、雷暴等）。图标与文案仅依赖内部枚举。
- 将风向、风速、降水量、气压、能见度、云量和露点映射到可选的 `CurrentWeatherDetails`；其他供应商可按自身能力提供部分字段，界面只展示有效数据。
- 将供应商返回的时间统一转换为带时区的时间值；界面依据城市时区展示。
- 对订阅套餐不提供的字段返回能力不支持，而非将接口失败静默吞掉。

和风天气的具体端点、版本与套餐能力统一放在 `QWeatherOptions` 配置中，不分散在业务代码内，以便升级接口版本或切换认证配置。

```csharp
public sealed class QWeatherOptions
{
    public const string SectionName = "WeatherProviders:QWeather";
    public required Uri BaseAddress { get; init; }
    public required string ApiKey { get; init; }
    public string? ProjectId { get; init; }
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(10);
}
```

#### 5.2.2 供应商选择与降级

- 配置指定默认供应商（首期为 `qweather`）；`ProviderRegistry` 只注册已启用的适配器。
- 每个城市保存“首选供应商”与用户选择的位置意图；供应商位置 ID 映射是否持久化，须遵循该供应商的地理数据许可。和风天气适配器默认不将 GeoAPI 结果作为可缓存城市库。
- `IWeatherFacade` 先读取首选供应商；遇到短暂网络故障或限流时，可按明确的配置尝试备用供应商。认证失败、数据格式错误和用户主动指定供应商时不自动切换，避免掩盖配置问题或产生意外成本。
- 数据快照记录 `provider_id`、`fetched_at`、`expires_at` 和模型版本。来自不同供应商的数据不混合拼接；切换数据源后以该源完整快照替换显示。
- 供应商切换、降级发生时记录脱敏日志；可选地在设置页向用户显示当前数据源及更新时间。

建议配置形式如下：

```json
{
  "WeatherProviders": {
    "DefaultProvider": "qweather",
    "FallbackOrder": ["qweather", "provider-b"],
    "QWeather": {
      "BaseAddress": "https://<configured-by-deployment>/",
      "ApiKey": "<provided-outside-source-control>"
    }
  }
}
```

不要将真实密钥、固定端点细节或套餐假设写入示例配置和仓库。

### 5.3 定位

使用 `Windows.Devices.Geolocation` 获取一次性粗略坐标。权限只在用户从城市页点击“使用当前位置”时由 UI 线程请求；无权限、失败或桌面设备不支持时保留现有城市，并提供 Windows 位置设置入口。定位记录带有独立标记，新坐标会替换上一次设备定位记录，避免城市列表重复；应用不持续追踪位置，后台预警只读取已保存的默认坐标。

### 5.4 通知与后台刷新

- 前台：启动、恢复、用户手动刷新和切换城市时拉取天气。
- 应用通知：用户在设置页明确开启后，使用 Windows App SDK `AppNotificationManager` 发送本地预警通知；通知携带供应商 ID 和预警 ID，点击后从 SQLite 定位预警并打开详情页。
- 通知去重：以 `provider_id + alert_id` 为主键记录已通知状态；同一 ID 只有在 `issued_at` 更新后才允许再次通知。过期预警不发送通知。
- 后台：使用 Windows App SDK `BackgroundTaskBuilder` 注册 MSIX 后台任务，以 30 分钟 `TimeTrigger` 作为申请间隔，并附加联网条件；实际运行时间和频率由 Windows 决定。
- 后台入口：应用使用独立 COM 激活入口承载 `IBackgroundTask`，应用未运行时只初始化天气核心、SQLite 与通知服务，不创建窗口。后台任务只拉取默认城市预警，避免下载完整天气数据。
- 生命周期：开启通知时注册任务，关闭时立即注销；应用每次启动都会核对注册状态。取消、断网、供应商失败或系统终止时静默结束，等待 Windows 后续调度。
- 通知：只为用户明确开启的规则推送，基于“供应商 ID + 预警 ID + 发布时间”去重，避免同一预警重复提醒。
- 设置页应提供通知开关、规则选择和系统通知权限说明。

### 5.5 显示与启动偏好

- 温度单位支持摄氏度和华氏度；内部模型与 SQLite 快照始终保存摄氏度，`TemperatureFormatter` 只在 ViewModel 生成显示文本时换算。
- 主题支持跟随系统、浅色和深色。运行时通过根 `FrameworkElement.RequestedTheme` 应用，使主题资源即时刷新，同时保留 Windows 高对比度行为。
- “打开应用时自动更新”默认开启。关闭后首页优先显示已有缓存且不主动联网；当前城市从未缓存时仍执行一次获取，手动刷新始终强制请求最新数据。
- 显示偏好保存在应用本地设置中，不写入天气缓存，也不影响后台预警的数据请求。
- `WindowPlacementService` 监听 `AppWindow.Changed`，只记录普通状态下的窗口尺寸，并在关闭时保存逻辑像素尺寸和最大化状态。启动恢复时按当前窗口 DPI 转换为屏幕像素，并限制在当前 `DisplayArea.WorkArea` 内；不恢复最小化状态，也不保存绝对屏幕位置。

## 6. 本地数据设计

数据库文件放在应用本地数据目录，不与可执行文件放在一起。数据库迁移在应用启动时执行，并记录版本号。

| 表 | 关键字段 | 说明 |
| --- | --- | --- |
| `cities` | `id`, `name`, `latitude`, `longitude`, `is_favorite`, `sort_order` | 用户城市与排序 |
| `provider_locations` | `city_id`, `provider_id`, `provider_location_id`, `resolved_at` | 内部城市与供应商位置 ID 的映射；仅在供应商许可允许持久化时启用 |
| `weather_snapshots` | `city_id`, `provider_id`, `fetched_at`, `payload_json`, `expires_at`, `model_version` | 最近天气快照，可保留少量历史 |
| `alerts` | `alert_id`, `city_id`, `severity`, `starts_at`, `ends_at`, `is_notified` | 预警及通知去重状态 |
| `settings` | `key`, `value` | 单位、主题、默认城市、刷新策略等 |
| `schema_migrations` | `version`, `applied_at` | 数据库结构版本 |

缓存策略：天气请求先读取未过期快照；网络成功后更新快照；网络失败但存在旧快照时展示旧数据并标识“更新于…”。缓存有效期应按数据类型配置，例如当前天气短于每日预报。

## 7. 关键交互流程

### 7.1 首页刷新

```text
打开首页 → 读取默认城市与缓存 → 立即渲染缓存
         → 检查缓存是否过期 → 请求天气 API
         → 映射并保存快照 → 更新界面 → 检查预警并决定是否通知
```

### 7.2 错误处理

- 无网络：展示缓存和非阻塞提示；无缓存时提供“重试”和城市管理入口。
- API 限流：保留已有数据，按服务商建议退避，不自动高频重试。
- 定位拒绝：不重复打扰，提示用户使用手动城市或在系统设置中授权。
- 数据异常：记录脱敏日志并显示易懂的通用错误，不能让原始异常信息直接出现在 UI。

## 8. UI 与可访问性要求

- 使用 WinUI 3 的主题资源，自动跟随系统浅色/深色主题，允许用户覆写。
- 天气图标采用统一的矢量或高分辨率资源，并建立天气代码到图标、文本和背景状态的集中映射。
- 不只用颜色表达预警等级；同时显示文字、图标与严重等级。
- 所有可操作控件具有清晰的自动化名称，支持键盘导航、屏幕阅读器与高对比度。
- 支持系统文字缩放，避免将信息写死在固定像素高度中。

## 9. 安全与隐私

- 定位属于敏感信息：最小化采集，仅用于当前天气查询，不上传无关标识符。
- 应在隐私说明中明确数据来源、定位用途、缓存范围和第三方 API 的数据处理方式。
- API Key 不落库、不写日志、不进入崩溃上报内容；必要时设置供应商侧域名、配额和调用限制。
- 日志中不记录精确坐标；排障时使用城市 ID 或经过模糊化的位置。

## 10. 测试策略

| 类型 | 覆盖重点 |
| --- | --- |
| 单元测试 | 各供应商 DTO 映射、单位转换、能力降级、缓存过期、预警去重、后台预警检查、ViewModel 状态转换 |
| 集成测试 | SQLite 迁移、Repository 读写、和风天气 HTTP 失败/限流处理、供应商切换与回退策略 |
| UI 测试 | 首次启动、城市切换、主题切换、错误与离线状态 |
| 手工验收 | 不同 DPI、深浅主题、高对比度、无定位权限、断网与恢复网络 |

测试中使用模拟 HTTP Handler 与临时 SQLite 数据库，不依赖真实天气服务。为每个供应商保留脱敏的契约样例；新增供应商必须通过同一组领域模型、能力声明、错误映射和回退测试，防止供应商字段变化或适配差异导致静默错误。

## 11. MSIX 打包与发布

- 为应用配置稳定的包身份、显示名称、图标、发布者和版本号。
- 在清单中仅声明实际需要的能力；定位、通知和后台任务需要在此处和代码中共同配置。
- 采用 Release 构建生成签名 MSIX/MSIXBundle；证书私钥不得提交到仓库。
- 发布途径：Microsoft Store 自动更新优先；企业或独立分发则提供签名包和受控更新渠道。
- 在干净 Windows 10/11 虚拟机上验证安装、更新、卸载后数据清理及权限提示。

## 12. 实施里程碑

1. **骨架（第 1 阶段）**：创建 WinUI 3 项目，接入依赖注入、MVVM、导航、主题和基础日志。
2. **天气核心（第 2 阶段）**：实现城市搜索、天气服务适配、首页卡片、加载与失败状态。
3. **本地体验（第 3 阶段）**：接入 SQLite、城市收藏、缓存、离线回显和设置。
4. **系统能力（第 4 阶段）**：接入定位、通知、后台刷新与预警去重。
5. **发布准备（第 5 阶段）**：测试、可访问性完善、MSIX 签名、商店素材与隐私说明。

## 13. 首期验收标准

- 用户可搜索并收藏多个城市，且可设置默认城市。
- 启动时能够先展示最近缓存，再完成在线刷新。
- 网络、定位或 API 失败时，应用保持可用并给出明确恢复路径。
- 用户开启规则后，同一预警不会重复产生通知。
- 深色/浅色主题、键盘操作和常见 DPI 环境下界面可正常使用。
- 通过 MSIX 在目标 Windows 版本完成安装、启动、升级和卸载验证。
