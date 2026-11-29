<div align="center">
  <img src="eng/branding/clearsky-icon-preview.png" alt="晴空天气图标" width="128" />
  <h1>晴空天气 · ClearSky Weather</h1>
  <p>一款简洁、轻量、注重隐私的 Windows 桌面天气应用。</p>
  <p>
    <strong>Windows 10 / 11</strong> ·
    <strong>Tauri v2</strong> ·
    <strong>React 19 + TypeScript</strong> ·
    <strong>Tailwind CSS</strong> ·
    <strong>v0.1.0</strong>
  </p>
  <p>
    <a href="docs/privacy-policy.md">隐私声明</a> ·
    <a href="docs/third-party-notices.md">第三方许可</a> ·
    <a href="LICENSE">MIT License</a> ·
    <a href="https://github.com/miraged3/ClearSkyWeather/issues">问题反馈</a>
  </p>
</div>

## 简介

晴空天气（ClearSky Weather）是使用 **Tauri v2 + React + TypeScript + Tailwind CSS** 构建的轻量级 Windows 桌面天气应用。它提供实时天气、WebGL 实景气象动画、逐小时预报、七日预报、日出日落太阳轨迹、空气质量、天气预警、多城市管理与自定义背景裁切，并支持 Windows 原生定位、系统托盘挂后台与离线缓存。

默认使用免 API Key 的 **Open-Meteo**；也可在设置中切换为 **和风天气（QWeather）** 以获取国内更精细的预报和灾害预警，并支持按城市叠加 **Weather Underground 个人气象站（PWS）** 实测数据。

## 主要功能

- **WebGL 动态气象背景**：根据当前天气、昼夜、风速与降水量实时渲染体积云、日光光束、星空流星、4 层雨雪冰雹、4 种雷暴闪电与雾霾沙尘效果（支持在设置中开关）
- **实时天气与细阴影排版**：体感温度、湿度、风向风速、降水量、气压、云量，亮/暗背景自适应与柔和文字阴影
- **气压单位支持**：支持 `hPa`、`inHg` 以及 `hPa · inHg` 双单位同时显示
- **24 小时 & 7 日预报**：逐小时温度曲线（按真实日出日落切换昼夜图标）、七日列表温度条与双折线图切换
- **日出与日落轨迹**：展示今日日出日落时间、白昼时长与太阳实时轨迹弧线
- **空气质量与天气预警**：US AQI、PM2.5 / PM10 及预警详情页
- **多城市实时列表与管理**：支持输入联想搜索、Windows 原生定位、全部刷新、排序与批量删除
- **个人气象站（PWS）叠加**：填写 Weather Underground API Key 后，可为任意已选城市绑定附近 PWS 站点或手动输入站点 ID 覆盖当前实况
- **系统托盘挂后台**：支持托盘图标左键显示/隐藏窗口、右键退出，以及设置「关闭窗口时最小化到托盘」开关
- **自定义背景与 16:9 裁切**：随天气自动切换背景，支持上传图片拖动缩放裁切并保留 10 分钟本地缓存
- **双语切换**：支持跟随系统、简体中文与 English

## 本地开发与构建（Windows）

### 环境要求

- Windows 10 / 11（内置 WebView2 运行时）
- [Node.js](https://nodejs.org/) 20+ 与 [pnpm](https://pnpm.io/)
- 如需运行/打包 Tauri 桌面端：安装 [Rust 工具链](https://rustup.rs/)（可执行 `winget install Rustlang.Rustup`）

### 安装依赖与运行

```powershell
pnpm install

# 仅启动前端预览（无需 Rust）
pnpm dev

# 启动 Windows 桌面端调试窗口（需已安装 Rust）
pnpm tauri dev
```

### 测试与打包

```powershell
# Rust 编译检查
cargo check --manifest-path src-tauri/Cargo.toml

# 运行单元测试 (Vitest)
pnpm test

# 类型检查与前端构建
pnpm build

# 打包 Windows 安装包 (MSI / NSIS)
pnpm tauri build

# 打包微软商店包 (MSIX, 版本号默认读取 tauri.conf.json 并补齐为 0.1.0.0)
./eng/package-msix.ps1
```

## 数据来源与第三方组件

- [Open-Meteo](https://open-meteo.com/)：默认天气、城市搜索与空气质量数据
- [QWeather / 和风天气](https://www.qweather.com/)：可选天气服务与灾害预警
- [Weather Underground](https://www.wunderground.com/)：可选个人气象站（PWS）实测数据
- [BigDataCloud](https://www.bigdatacloud.com/)：反向地理编码
- [Meteocons](https://github.com/basmilius/meteocons)：天气图标与 Lottie 动画

完整版权与许可信息见 [第三方许可与声明](docs/third-party-notices.md)。天气和预警信息仅供参考，涉及安全决策请以当地官方机构发布为准。

## 许可证

本项目采用 [MIT License](LICENSE) 开源。
