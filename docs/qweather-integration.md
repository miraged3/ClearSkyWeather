# 和风天气（QWeather）接入规范

**适用范围：** 晴空天气 Windows 客户端的首个天气数据供应商适配器。  
**更新日期：** 2026-07-15。接口版本、可用套餐、API Host 和限制均以和风天气控制台及官方文档为准。

## 1. 接入原则

- 实现类为 `QWeatherProvider`，只实现 `IWeatherProvider`；View、ViewModel 和领域模型不得引用和风天气 DTO。
- 仅使用账户专属 API Host。不得将已弃用或公共 Host 写死在代码、示例、测试或发布配置中。
- 仅使用 HTTPS；`HttpClientHandler` 保持默认的自动 Gzip 解压能力。
- 当前 Windows 客户端仅使用请求头 `X-QW-Api-Key` 认证。
- 先在控制台为凭据限制允许的 API；任何 API Key、项目 ID、专属 Host 均不得提交到版本库、日志或测试样例。
- API 的可用性与可查询时长受套餐影响。适配器以 `WeatherCapabilities` 表达已启用能力，不能假定所有接口或最长预报范围一定可用。

## 2. 控制台准备清单

1. 创建名为“晴空天气”的和风天气项目。
2. 在控制台取得该帐号专属 API Host，并在部署配置中设置 `BaseAddress`。
3. 创建 API Key 凭据，并将其配置到应用内设置页；API Key 由 Windows 凭据保险箱保存。
4. 给凭据仅开启首期实际使用的 API：城市查询、实时天气、逐小时预报、逐日预报、天气预警；空气质量按产品开关启用。
5. 设置最严格可行的应用限制。原生桌面客户端无法完全防止 API Key 被逆向提取，发布前应设置最小权限、请求配额与监控。
6. 确认订阅套餐的请求量、QPM、数据范围、展示/署名与存储许可，再开启生产流量。

## 3. 配置模型

真实值只在用户机密、CI/CD 密钥库或受控配置中出现；以下为无密钥示例：

```json
{
  "WeatherProviders": {
    "DefaultProvider": "qweather",
    "QWeather": {
      "BaseAddress": "https://<account-specific-api-host>/",
      "ApiKey": "<stored-in-windows-password-vault>",
      "RequestTimeoutSeconds": 10,
      "Language": "zh",
      "DailyForecastDays": "7d",
      "HourlyForecastHours": "24h"
    }
  }
}
```

`BaseAddress` 必须是控制台分配的专属 Host。不能写死 `api.qweather.com`、`devapi.qweather.com` 或 `geoapi.qweather.com`。

## 4. 首期 API 清单

所有请求均为 GET，参数应通过 `QueryHelpers` 或等效方式编码，绝不通过字符串拼接用户输入。

| 用例 | 路径 | 关键参数 | 映射到内部模型 | 首期 |
| --- | --- | --- | --- | --- |
| 城市搜索/经纬度反查 | `/geo/v2/city/lookup` | `location` 必填；可选 `adm`、`range`、`number`、`lang` | `CitySearchResult` | 是 |
| 实时天气 | `/v7/weather/now` | `location`、`lang` | `CurrentWeather` | 是 |
| 逐小时预报 | `/v7/weather/{hours}` | `{hours}` 为 `24h`/`72h`/`168h`；`location`、`lang` | `HourlyForecast[]` | 是，默认 24h |
| 逐日预报 | `/v7/weather/{days}` | `{days}` 为 `3d`/`7d`/`10d`/`15d`/`30d`；`location`、`lang` | `DailyForecast[]` | 是，默认 7d |
| 实时天气预警 | `/weatheralert/v1/current/{latitude}/{longitude}` | 纬度、经度最多两位小数；`localTime`、`lang` | `WeatherAlert[]` | 是 |
| 实时空气质量 | `/airquality/v1/current/{latitude}/{longitude}` | 纬度、经度最多两位小数；`lang` | `AirQuality` | 是 |

城市查询结果包含位置 ID、经纬度、时区与行政区信息；天气查询可使用 Location ID 或 `经度,纬度`，而预警/空气质量使用路径中的纬度和经度。实时观测有近实时延迟，必须将响应的 `obsTime` 展示为“观测时间”，不能当作客户端刷新时间。

预警必须使用 `/weatheralert/v1/current/{latitude}/{longitude}`。旧 `/v7/warning/now` 已弃用并预计于 2026-10-01 停止服务，不得用于新实现。

## 5. 适配器职责与模型映射

```text
QWeatherHttpClient → QWeather DTO → QWeatherMapper → 领域模型
```

- DTO 仅放在 `Infrastructure/Providers/QWeather/Dtos`，并用 `JsonPropertyName` 绑定供应商字段。
- `QWeatherMapper` 将 `temp`、`feelsLike` 等必需字段转换为内部数值；风向、风速、降水量、气压、能见度、云量和露点映射为供应商无关的可选详情。缺失的可选字段不以 0 代替，界面自动隐藏对应项目。
- 将 `icon`/`text` 映射到内部 `WeatherCondition`。UI 图标选择只使用内部枚举；保留供应商原始代码仅用于诊断或适配层。
- 使用 `DateTimeOffset` 保存 API 时间；城市时区使用 IANA 时区标识。跨天预报按城市本地日期分组。
- 空气质量优先选择响应中的当地标准 AQI（非 `qaqi` 项），映射 `aqiDisplay`、`category`、首要污染物、一般人群健康建议及污染物浓度；当当地标准缺失时才回退到响应中的首个指数。
- 空气质量的 `metadata.attributions` 必须随数据交给界面展示，不能在 DTO 映射时丢弃。
- 预警去重键优先使用 `alert.id`；`messageType.code=update` 时根据 `supersedes` 更新既有预警而非再次提醒。界面保留官方发布者、有效时间和预警原文，并提示以官方信息为准。
- `refer`、`attributions` 等许可/来源信息由适配器提取，交给产品的署名组件展示；发布前需依据当前许可条款核验具体展示要求。

## 6. 调用编排

首页刷新不假设有聚合接口。并发请求实时、逐小时、逐日与预警；空气质量只有在能力开启时调用。单项失败不应阻塞其他数据渲染。

```text
解析用户位置 → 并发请求 now / hourly / daily / alert / (air)
             → 各自映射到统一模型
             → 合并成功项与明确的缺失能力/错误状态
             → 写入相应天气快照并刷新 UI
```

必须通过 `CancellationToken` 取消过期页面请求，并对同一城市、同一数据类型的并发刷新做合并，避免用户快速切换城市造成重复计费。

## 7. 缓存与位置数据限制

和风天气文档明确警告：不得缓存、提取或批量存储 GeoAPI 数据。实现要求如下：

- **不建立和风城市全量/热门城市离线库**，不预抓取或批量写入 GeoAPI 搜索结果。
- 城市搜索结果只用于当前搜索会话；收藏城市应保存用户意图（用户输入的名称、用户位置坐标或应用自有城市标识），而非将 GeoAPI 响应作为可再分发的本地地理库。
- 对“收藏后是否可持久保存和风 Location ID/地名字段”的具体许可，应在发布前向和风天气确认；在未确认前，按严格策略以已保存坐标重新查询，或让用户重新选择城市。
- 天气数据缓存按数据类型分别设置 TTL，且必须标示 `fetched_at` 和观测/预报生成时间；提供设置页“立即清除缓存”。

建议默认 TTL（可远程配置）：

| 数据 | 建议 TTL |
| --- | --- |
| 实时天气 | 10–30 分钟 |
| 逐小时预报 | 30–60 分钟 |
| 逐日预报 | 1–6 小时 |
| 天气预警 | 5–20 分钟 |
| 实时空气质量 | 30–60 分钟 |

当前实现将天气快照缓存 10 分钟，将实时空气质量独立缓存 30 分钟。空气质量请求或缓存失败不会使当前天气、逐小时预报和逐日预报失效。

当前实现将天气预警独立缓存 10 分钟；使用预警 ID 去重，并根据 `messageType.supersedes` 移除被更新或取代的旧预警。预警请求失败不会使其他天气数据失效。

缓存到跨小时、跨天或夏令时边界时要提前失效或重算；离线时可展示过期快照，但需清楚标明时间。不得将同一快照的数据与其他供应商拼接。

## 8. 错误与重试规则

| HTTP/供应商情况 | 应用错误 | 处理 |
| --- | --- | --- |
| 400（参数/位置/数据不可用） | `InvalidQuery` / `DataUnavailable` | 不自动重试；提示修改城市或隐藏该能力 |
| 401 | `AuthenticationFailed` | 不回退；记录告警，检查 API Key |
| 403（额度、限制、Host、权限） | `ProviderConfigurationFailed` / `QuotaUnavailable` | 不循环重试；展示缓存并记录诊断 |
| 429 | `RateLimited` | 指数退避；等待窗口内合并相同请求，不持续发送 |
| 5xx、超时、网络失败 | `TransientFailure` | 有限次数退避重试；保留缓存 |
| v1 响应中的非 `200` `code` | 对应统一错误 | 为兼容迁移而保留解析；新增端点优先按 HTTP 状态与 v2 错误体处理 |

和风天气特别要求错误发生后暂停请求并排查；因此“失败后无限自动重试”被禁止。日志只记录状态、端点类别、供应商 ID 和相关性 ID，不记录授权头、API Key、精确坐标或完整响应正文。

## 9. 测试与验收

- 为每个首期端点保留脱敏 JSON 契约样例：成功、空结果、字段缺失、错误 v1 与 problem+json v2。
- 单元测试覆盖天气代码、字符串数值、空值、时区、预警更新/去重和所有错误映射。
- 集成测试使用模拟 `HttpMessageHandler`，断言路径、URL 编码、授权头、取消和 429 退避；测试不访问生产 Host。
- 发布前手工验证：专属 Host、API Key、每项已启用 API、缓存清除、离线回显、数据来源署名、权限与套餐限制。

## 10. 官方参考

- [开发配置](https://dev.qweather.com/docs/configuration/)
- [身份认证](https://dev.qweather.com/docs/configuration/authentication/)
- [城市搜索](https://dev.qweather.com/docs/api/geoapi/city-lookup/)
- [实时天气](https://dev.qweather.com/docs/api/weather/weather-now/)
- [每日天气预报](https://dev.qweather.com/docs/api/weather/weather-daily-forecast/)
- [逐小时天气预报](https://dev.qweather.com/docs/api/weather/weather-hourly-forecast/)
- [实时天气预警](https://dev.qweather.com/docs/api/warning/weather-alert/)
- [实时空气质量](https://dev.qweather.com/docs/api/air-quality/air-current/)
- [缓存你的数据](https://dev.qweather.com/docs/best-practices/cache/)
- [安全指南](https://dev.qweather.com/docs/best-practices/security-guidelines/)
- [错误码](https://dev.qweather.com/docs/resource/error-code/)
