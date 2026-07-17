# WinUI 天气动态背景系统技术设计

## 1. 文档概述

本文档描述一个面向 **WinUI 3 天气应用** 的动态天气背景系统。

系统目标是根据以下输入，实时组合出不同的天气场景：

- 本地时间
- 日出与日落时间
- 天气类型
- 云量
- 降水强度
- 能见度
- 湿度
- 风向与风速
- 温度

典型组合包括：

- 晴朗白天
- 黄昏晴天
- 夜间下雪
- 日出薄雾
- 午后雷暴
- 夜间多云
- 蓝调时刻小雨

系统不为每一种组合制作独立动画，而是采用分层与参数化设计：

```text
最终画面
= 时间环境层
+ 天体层
+ 云层
+ 降水层
+ 能见度层
+ 氛围特效层
+ UI 可读性层
```

---

## 2. 设计目标

### 2.1 功能目标

系统应支持：

1. 时间连续变化，而不是简单切换白天和夜晚。
2. 天气与时间自由组合。
3. 天气变化时平滑过渡。
4. 雨、雪、雾、云、闪电等动画可独立调节。
5. 根据实时天气参数改变动画强度。
6. 支持窗口尺寸变化。
7. 支持不同性能档位。
8. 在窗口最小化或不可见时暂停渲染。
9. 支持用户的“减少动画”偏好。
10. 允许后续增加沙尘、冰雹、极光、流星等场景。

### 2.2 非目标

第一阶段不追求：

- 真实流体模拟
- 完整天文学计算
- 物理准确的云体积渲染
- 基于三维引擎的天气系统
- 每个天气状态一套独立视频背景

---

## 3. 技术选型

建议使用以下技术组合：

| 模块 | 推荐技术 |
|---|---|
| 页面与普通 UI | WinUI 3 |
| 动态背景主渲染 | Win2D `CanvasAnimatedControl` |
| 低成本视觉过渡 | Windows Composition |
| 图标动画 | Lottie 或 Meteocons |
| 天空、云层、粒子 | Win2D |
| 状态管理 | C# 数据模型 |
| 配置存储 | JSON |
| 性能监控 | 帧时间统计与自适应质量 |

推荐让一个全屏 `CanvasAnimatedControl` 负责主要天气背景，避免叠加过多全屏透明控件。

---

## 4. 总体架构

```text
天气数据提供方
        │
        ▼
WeatherDataAdapter
        │
        ▼
WeatherSceneInput
        │
        ▼
IWeatherSceneStateService
        │
        ▼
SceneComposer
        │
        ▼
SceneVisualState
        │
        ▼
MainWindow.BackgroundHost
        │
        ├── WallpaperSurface（默认或用户壁纸）
        ├── AnimatedSurface（CanvasAnimatedControl）
        │       └── WeatherSceneRenderer
        │               ├── SkyGradientLayer
        │               ├── CelestialLayer
        │               ├── StarLayer
        │               ├── FarCloudLayer
        │               ├── NearCloudLayer
        │               ├── RainLayer
        │               ├── SnowLayer
        │               ├── FogLayer
        │               └── AtmosphereLayer
        ├── ReadabilityOverlay
        └── ShellPage（首页、城市、设置、预警详情）
```

背景必须由 `MainWindow` 统一托管，不能只放在首页或天气页面中。这样切换到城市、设置和预警详情时，壁纸或动画仍能连续显示，也不会因为页面导航而销毁并重建 Win2D 设备资源。

壁纸模式和动画模式共用同一个背景宿主：

```csharp
public enum BackgroundMode
{
    Wallpaper,
    WeatherAnimation,
}
```

- `Wallpaper` 使用应用默认壁纸或用户选择、裁切后的壁纸。
- `WeatherAnimation` 使用 `CanvasAnimatedControl` 实时合成天气场景。
- 模式切换只控制两个背景 Surface 的可见性、透明度和渲染状态，不影响上层 `ShellPage`。
- 动画不可用、用户关闭系统动画或设备需要降级时，自动回退到壁纸 Surface。
- `ReadabilityOverlay` 位于两种背景之上、业务 UI 之下，统一保证文字可读性。

各部分职责：

### WeatherDataAdapter

负责把第三方天气 API 的返回值转换为统一模型。

### IWeatherSceneStateService

保存最近一次可用的 `WeatherSceneInput`，并向 `MainWindow` 中的动画宿主发布场景更新。天气页面负责提交最新快照，但渲染器不直接依赖 `HomeViewModel`，从而避免背景系统和具体页面生命周期耦合。

### WeatherSceneInput

保存业务层天气数据，不包含具体绘制细节。

### SceneComposer

根据时间、天气、风、云量和能见度计算视觉参数。

### SceneVisualState

保存渲染器所需的统一视觉状态。

### WeatherSceneRenderer

管理各个渲染层的更新和绘制。

### IWeatherLayer

每个天气层实现统一接口，可独立启用、禁用和调试。

---

## 5. 场景分层

建议从后往前分为七层。

```text
1. 天空渐变
2. 太阳、月亮、星星
3. 远景云层
4. 近景云层
5. 雨、雪、雾等天气现象
6. 闪电、光晕、空气颗粒
7. UI 可读性遮罩
```

### 5.1 天空层

负责：

- 天顶与地平线颜色
- 昼夜亮度
- 黄昏暖色
- 蓝调时刻冷色
- 阴天色彩压缩
- 雾天饱和度降低

### 5.2 天体层

负责：

- 太阳
- 月亮
- 星星
- 地平线光晕
- 云层遮挡后的模糊光源

### 5.3 云层

至少分为：

- 远景云
- 近景云
- 可选的暴风云

不同层应使用不同的：

- 速度
- 尺寸
- 对比度
- 透明度
- 移动方向

### 5.4 天气现象层

负责：

- 雨
- 雪
- 雨夹雪
- 冰雹
- 雾
- 沙尘

### 5.5 氛围层

负责：

- 空气微粒
- 光晕
- 闪电
- 潮湿空气
- 地平线薄雾
- 镜头前景大粒子

### 5.6 UI 可读性层

负责在复杂背景上保证文字可读性。

可使用：

- 半透明暗色遮罩
- 顶部或底部渐变遮罩
- 局部模糊
- 文字阴影
- Acrylic 或 Mica 容器

---

## 6. 时间模型

不建议只使用 `Day` 和 `Night` 两个状态。

建议把时间转换为连续变量：

```csharp
float SolarElevation;
```

它表示太阳相对地平线的视觉高度。

参考区间：

| 太阳高度 | 时间环境 |
|---:|---|
| 高于 20° | 白天 |
| 5° 至 20° | 上午或下午低角度光线 |
| -4° 至 5° | 日出或黄昏 |
| -12° 至 -4° | 蓝调时刻 |
| 低于 -12° | 夜晚 |

同时保留一个离散枚举，方便业务判断：

```csharp
public enum TimePhase
{
    Dawn,
    Morning,
    Day,
    Afternoon,
    Dusk,
    BlueHour,
    Night
}
```

颜色、亮度和星星透明度仍应基于连续参数插值，而不是依赖枚举直接切换。

---

## 7. 数据模型

### 7.1 天气类型

```csharp
public enum WeatherType
{
    Clear,
    PartlyCloudy,
    Cloudy,
    Overcast,
    Rain,
    HeavyRain,
    Snow,
    HeavySnow,
    Sleet,
    Thunderstorm,
    Fog,
    Haze
}
```

### 7.2 场景输入

```csharp
using System.Numerics;

public sealed record WeatherSceneInput(
    WeatherType Weather,
    DateTimeOffset LocalTime,
    DateTimeOffset Sunrise,
    DateTimeOffset Sunset,

    float CloudCover,
    float PrecipitationIntensity,
    float Visibility,
    float Humidity,

    Vector2 WindDirection,
    float WindStrength,
    float TemperatureCelsius
);
```

建议所有范围型字段归一化到 `0～1`：

| 字段 | 含义 |
|---|---|
| `CloudCover` | 云量 |
| `PrecipitationIntensity` | 降水强度 |
| `Visibility` | 能见度，1 表示清晰 |
| `Humidity` | 湿度 |
| `WindStrength` | 风强度 |

### 7.3 视觉状态

```csharp
public sealed record SceneVisualState(
    float SolarElevation,
    float Daylight,
    float NightAmount,
    float DawnAmount,
    float DuskAmount,

    float SkyBrightness,
    float Saturation,

    float CloudOpacity,
    float CloudCoverage,
    float CloudSpeed,

    float FogDensity,
    float RainDensity,
    float SnowDensity,
    float LightningProbability,

    Vector2 WindVector
);
```

渲染器只依赖 `SceneVisualState`，不直接读取天气 API 数据。

---

## 8. 场景合成规则

视觉参数应尽量由连续公式计算，而不是使用大量分支。

### 8.1 太阳透明度

```csharp
sunOpacity =
    daylight
    * (1f - cloudCover * 0.85f)
    * visibility;
```

### 8.2 星星透明度

```csharp
starOpacity =
    nightAmount
    * (1f - cloudCover)
    * visibility;
```

### 8.3 黄昏暖色

```csharp
horizonWarmth =
    duskAmount
    * (1f - cloudCover * 0.65f);
```

### 8.4 雾密度

```csharp
fogDensity =
    Math.Clamp(
        (1f - visibility) * 0.8f
        + humidity * 0.2f,
        0f,
        1f);
```

### 8.5 云层速度

```csharp
cloudSpeed =
    baseCloudSpeed
    + windStrength * windSpeedMultiplier;
```

---

## 9. 时间环境设计

每个时间阶段包含一组视觉锚点。

| 时间 | 天顶颜色 | 地平线颜色 | 光线特征 |
|---|---|---|---|
| 黎明 | 深蓝紫 | 淡粉橙 | 地平线微光 |
| 上午 | 清亮蓝 | 淡青白 | 明亮清晰 |
| 正午 | 深蓝 | 浅蓝 | 对比稍强 |
| 下午 | 柔和蓝 | 暖白 | 光线偏暖 |
| 黄昏 | 紫蓝 | 橙红 | 暖色明显 |
| 蓝调时刻 | 深靛蓝 | 紫灰 | 冷色柔和 |
| 夜晚 | 深海军蓝 | 蓝黑 | 星月主导 |

颜色插值建议：

1. 优先在线性颜色空间插值。
2. 可使用 HSL 或 OKLCH 思路避免产生脏灰色。
3. 云层颜色应从当前环境光中派生。
4. 雨雪不应固定为纯白或纯蓝。

---

## 10. 太阳与月亮

太阳和月亮的位置可以使用简化轨迹。

```text
日出：靠近左侧或东侧地平线
正午：移动到画面上方
日落：移动到右侧或西侧地平线
```

月亮采用相似轨迹。

不要求完全符合真实天文学，但应满足：

- 日出与日落位置合理
- 中午太阳较高
- 黄昏太阳接近地平线
- 夜间月亮不固定在同一位置
- 云量高时降低可见度
- 大雾、暴雨时可只保留模糊光晕

---

## 11. 天气模块设计

## 11.1 晴天

晴天不等于空背景。

建议包含：

- 轻微空气颗粒
- 少量薄云
- 太阳光晕
- 地平线薄雾
- 非常缓慢的亮度呼吸
- 可选的镜头泛光

黄昏晴天重点：

- 橙紫色天空
- 低角度太阳
- 暖色云底
- 冷色云顶
- 少量漂浮颗粒

---

## 11.2 多云与阴天

建议准备三类云资源：

```text
薄云
积云
雨云
```

每类云可由多张可平铺纹理或程序化轮廓组成。

最低配置：

```text
远云层：速度慢、尺寸大、对比低
近云层：速度快、尺寸较小、对比高
```

可调参数：

```csharp
CloudOpacity
CloudCoverage
CloudLayerCount
CloudBrightness
CloudSpeed
CloudScale
```

---

## 11.3 雨

雨至少分为三层：

```text
远雨
中景雨
近景雨
```

属性差异：

| 层级 | 长度 | 粗细 | 速度 | 模糊 |
|---|---:|---:|---:|---:|
| 远雨 | 短 | 细 | 慢 | 低 |
| 中景雨 | 中 | 中 | 中 | 中 |
| 近景雨 | 长 | 粗 | 快 | 高 |

雨滴速度：

```csharp
var rainVelocity = new Vector2(
    wind.X * horizontalInfluence,
    baseFallSpeed + wind.Y
);
```

建议增加空气水雾，以降低远景对比度。

---

## 11.4 雪

雪花应强调景深与摆动。

建议：

- 远景小雪花缓慢移动
- 中景雪花轻微横向摆动
- 少量大雪花经过镜头前方
- 每片雪花旋转速度不同
- 风越强，横向偏移越明显
- 接近零摄氏度时雪花更湿、更快

夜间下雪场景：

```text
深蓝天空
蓝灰云层
月亮模糊光晕
雪花冷色高光
少量暖色远景光源
```

---

## 11.5 雷暴

雷电应使用随机事件，而不是固定循环。

```csharp
if (random.NextSingle() <
    lightningProbability * deltaTime)
{
    TriggerLightningSequence();
}
```

一次雷电事件可包含：

```text
弱闪
短暂停顿
主闪
环境亮度缓慢恢复
```

部分雷电只需要让云层内部发亮，不必每次绘制完整闪电路径。

---

## 11.6 雾

不要只覆盖一层半透明白色矩形。

建议使用：

- 低频噪声纹理
- 两至三层缓慢移动的雾带
- 不同移动方向
- 不同透明度
- 不同缩放比例
- 远景对比度衰减
- 色彩饱和度降低

雾的核心是减少远景细节，而不是单纯增加白色。

---

## 12. 典型组合规则

### 12.1 黄昏 + 晴天

```text
橙紫渐变明显
太阳可见
少量暖色云底
较高饱和度
轻微地平线光晕
```

### 12.2 黄昏 + 大雨

```text
黄昏颜色保留但减弱
太阳不可见
地平线保留少量暖色
雨云偏紫灰
雨滴受暖色环境光影响
```

### 12.3 夜晚 + 晴天

```text
星星明显
月亮可见
云量较低
空气微粒缓慢漂浮
```

### 12.4 夜晚 + 下雪

```text
星星减少或消失
月亮变成模糊光晕
雪花边缘有冷色高光
天空略亮于普通夜晚
可加入暖色远景光源
```

### 12.5 白天 + 雾

```text
太阳显示为模糊光斑
天空与地平线颜色趋近
云层边缘不明显
整体饱和度下降
远景细节减少
```

---

## 13. 渲染层接口

```csharp
using Microsoft.Graphics.Canvas;
using Windows.Foundation;

public interface IWeatherLayer
{
    void Update(
        float deltaTime,
        WeatherSceneInput input,
        SceneVisualState visualState);

    void Draw(
        CanvasDrawingSession drawingSession,
        Size canvasSize);
}
```

推荐实现：

```text
SkyGradientLayer
CelestialLayer
StarLayer
FarCloudLayer
NearCloudLayer
RainLayer
SnowLayer
FogLayer
AtmosphereParticleLayer
LightningLayer
ColorGradingLayer
```

---

## 14. 渲染器

```csharp
public sealed class WeatherSceneRenderer
{
    private readonly List<IWeatherLayer> _layers;
    private WeatherSceneInput _input;
    private SceneVisualState _visualState;

    public WeatherSceneRenderer(
        IEnumerable<IWeatherLayer> layers,
        WeatherSceneInput input,
        SceneVisualState visualState)
    {
        _layers = layers.ToList();
        _input = input;
        _visualState = visualState;
    }

    public void Update(float deltaTime)
    {
        foreach (var layer in _layers)
        {
            layer.Update(
                deltaTime,
                _input,
                _visualState);
        }
    }

    public void Draw(
        CanvasDrawingSession drawingSession,
        Size size)
    {
        foreach (var layer in _layers)
        {
            layer.Draw(
                drawingSession,
                size);
        }
    }

    public void SetScene(
        WeatherSceneInput input,
        SceneVisualState visualState)
    {
        _input = input;
        _visualState = visualState;
    }
}
```

---

## 15. WinUI 背景宿主结构

动画画布应放在 `MainWindow`，而不是某个可导航的 `Page`。背景宿主的生命周期与窗口一致，页面导航只替换上层内容。

```xml
<Window
    x:Class="WeatherApp.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:win2d="using:Microsoft.Graphics.Canvas.UI.Xaml"
    xmlns:views="using:WeatherApp.Views">

    <Grid x:Name="WindowRoot">
        <!-- 两种背景 Surface 共用相同尺寸和裁切区域。 -->
        <Image
            x:Name="WallpaperSurface"
            Stretch="UniformToFill"
            IsHitTestVisible="False" />

        <win2d:CanvasAnimatedControl
            x:Name="AnimatedSurface"
            Visibility="Collapsed"
            IsHitTestVisible="False"
            Draw="AnimatedSurface_Draw"
            Update="AnimatedSurface_Update" />

        <!-- 遮罩独立于具体背景模式。 -->
        <Grid
            x:Name="ReadabilityOverlay"
            IsHitTestVisible="False"
            Background="#18000000" />

        <!-- 所有页面共享同一个背景宿主。 -->
        <views:ShellPage x:Name="Shell" />
    </Grid>
</Window>
```

动画更新和绘制仍由 `WeatherSceneRenderer` 负责：

```csharp
private WeatherSceneRenderer? _renderer;

private void AnimatedSurface_Update(
    Microsoft.Graphics.Canvas.UI.Xaml.ICanvasAnimatedControl sender,
    Microsoft.Graphics.Canvas.UI.Xaml.CanvasAnimatedUpdateEventArgs args)
{
    var deltaTime =
        (float)args.Timing.ElapsedTime.TotalSeconds;

    _renderer?.Update(deltaTime);
}

private void AnimatedSurface_Draw(
    Microsoft.Graphics.Canvas.UI.Xaml.ICanvasAnimatedControl sender,
    Microsoft.Graphics.Canvas.UI.Xaml.CanvasAnimatedDrawEventArgs args)
{
    _renderer?.Draw(
        args.DrawingSession,
        sender.Size);
}
```

模式切换由背景宿主统一执行：

```csharp
private void ApplyBackgroundMode(BackgroundMode mode)
{
    var useAnimation =
        mode == BackgroundMode.WeatherAnimation
        && _animationsEnabled
        && !_forceWallpaperFallback;

    WallpaperSurface.Visibility =
        useAnimation ? Visibility.Collapsed : Visibility.Visible;
    AnimatedSurface.Visibility =
        useAnimation ? Visibility.Visible : Visibility.Collapsed;
    AnimatedSurface.Paused = !useAnimation;
}
```

实际实现建议增加约 `150～250ms` 的交叉淡入淡出，但动画画布必须先完成资源创建和首帧预热，再开始提高透明度，避免短暂黑屏。

背景宿主还应遵守以下生命周期规则：

- 窗口最小化、不可见或进入节电降级状态时暂停 `CanvasAnimatedControl`。
- 壁纸模式下暂停动画 Update/Draw，不允许动画在不可见状态持续占用 GPU。
- 从壁纸切换到动画时先使用最近一次场景状态；没有天气数据时显示中性的默认天空。
- Win2D 设备资源只由渲染器创建和释放，不由可导航页面持有。
- 用户更换壁纸不改变 `BackgroundMode`；壁纸设置与当前显示模式分别保存。

---

## 16. 粒子模型

```csharp
using System.Numerics;

public struct WeatherParticle
{
    public Vector2 Position;
    public Vector2 Velocity;

    public float Size;
    public float Opacity;
    public float Rotation;
    public float RotationSpeed;
    public float Depth;
    public float Lifetime;
}
```

不要频繁创建和销毁粒子对象。

推荐：

- 固定大小数组
- 粒子池
- 离屏后重置
- 使用 `struct`
- 避免每帧 LINQ
- 避免每帧创建画刷
- 避免每帧创建几何对象
- 使用可复现的随机种子

粒子重置示例：

```csharp
private void ResetSnowParticle(
    ref WeatherParticle particle,
    float width)
{
    particle.Position = new Vector2(
        _random.NextSingle() * width,
        -20f);

    particle.Depth =
        _random.NextSingle();

    particle.Size =
        MathF.Lerp(
            1f,
            8f,
            particle.Depth);

    particle.Opacity =
        MathF.Lerp(
            0.25f,
            0.9f,
            particle.Depth);

    particle.Rotation =
        _random.NextSingle()
        * MathF.Tau;
}
```

---

## 17. 状态过渡

### 17.1 连续时间变化

建议使用指数平滑：

```csharp
public static float SmoothFollow(
    float current,
    float target,
    float responseSpeed,
    float deltaTime)
{
    var factor =
        1f - MathF.Exp(
            -deltaTime * responseSpeed);

    return MathF.Lerp(
        current,
        target,
        factor);
}
```

相比固定速度插值，指数平滑：

- 不依赖帧率
- 变化更自然
- 不容易过冲
- 适合亮度、透明度、密度和颜色参数

### 17.2 天气切换

多云切换到下雨：

```text
0 至 2 秒：天空变暗
1 至 3 秒：云层增加
1.5 至 3.5 秒：雾气增强
2 至 4 秒：雨滴逐渐出现
```

下雨切换到晴天：

```text
雨滴先减少
水雾减弱
云层逐渐变薄
天空恢复亮度
太阳光晕最后出现
```

不要同时交叉淡入两套完整天气系统，否则可能产生双倍粒子和过度绘制。

---

## 18. 资源管理

所有纹理和绘制资源应在设备创建阶段缓存。

建议缓存：

- 云纹理
- 雾噪声纹理
- 星星纹理
- 月亮纹理
- 雨滴画刷
- 雪花画刷
- 模糊效果
- 光晕效果
- 闪电路径模板

避免在 `Draw` 中创建：

- `CanvasBitmap`
- `CanvasBrush`
- `CanvasGeometry`
- `GaussianBlurEffect`
- 大型数组
- 临时集合

---

## 19. 性能档位

```csharp
public enum WeatherRenderQuality
{
    Low,
    Medium,
    High
}
```

参考配置：

| 参数 | Low | Medium | High |
|---|---:|---:|---:|
| 雨滴数量 | 150 | 400 | 800 |
| 雪花数量 | 80 | 250 | 500 |
| 云层数量 | 1 | 2 | 3 |
| 雾层数量 | 1 | 2 | 3 |
| 目标帧率 | 30 | 45 | 60 |
| 模糊效果 | 关闭 | 部分 | 完整 |
| 前景大粒子 | 关闭 | 少量 | 完整 |
| 闪电光晕 | 简化 | 标准 | 完整 |

---

## 20. 自动降级策略

系统应监控平均帧时间。

示例规则：

```text
连续 3 秒低于目标帧率：
    降低粒子数量
    降低模糊半径
    减少云层
    降低目标帧率

连续 10 秒明显高于目标帧率：
    逐步恢复质量
```

需要暂停或降频的情况：

- 窗口最小化
- 页面不可见
- 应用进入后台
- 节电模式开启
- 设备处于低电量状态
- 用户开启减少动画
- 窗口面积过小
- Remote Desktop 环境

---

## 21. 配置结构

可以使用 JSON 保存视觉参数。

```json
{
  "rain": {
    "low": {
      "particleCount": 150,
      "blurRadius": 0,
      "targetFps": 30
    },
    "medium": {
      "particleCount": 400,
      "blurRadius": 2,
      "targetFps": 45
    },
    "high": {
      "particleCount": 800,
      "blurRadius": 4,
      "targetFps": 60
    }
  },
  "snow": {
    "low": {
      "particleCount": 80
    },
    "medium": {
      "particleCount": 250
    },
    "high": {
      "particleCount": 500
    }
  }
}
```

这样可以在不修改代码的情况下调整动画风格。

---

## 22. 调试工具

建议提供一个内部调试面板。

调试项：

- 当前天气类型
- 当前时间阶段
- 太阳高度
- 云量
- 降水强度
- 风向
- 风速
- 能见度
- 粒子数量
- 当前 FPS
- 单帧耗时
- 当前质量等级

建议允许手动覆盖：

```text
时间
天气
云量
雨量
雪量
风向
风速
雾密度
闪电概率
```

这样无需等待真实天气变化即可测试所有组合。

---

## 23. 测试策略

### 23.1 单元测试

测试：

- 时间阶段计算
- 日出日落插值
- 场景参数归一化
- 雨雪密度计算
- 云量对太阳透明度的影响
- 能见度对雾密度的影响
- 状态过渡插值

### 23.2 视觉测试

至少覆盖：

```text
日出 + 晴天
正午 + 多云
黄昏 + 晴天
黄昏 + 大雨
蓝调时刻 + 雾
夜晚 + 晴天
夜晚 + 下雪
夜晚 + 雷暴
```

### 23.3 性能测试

测试窗口尺寸：

- 800 × 600
- 1280 × 720
- 1920 × 1080
- 2560 × 1440
- 3840 × 2160

测试设备档位：

- 核显低功耗设备
- 普通办公设备
- 独立显卡设备
- Remote Desktop

---

## 24. 开发阶段

### 第零阶段：背景宿主与模式切换

实现：

- 在 `MainWindow` 中建立 `BackgroundHost`
- 接入现有默认壁纸与用户裁切壁纸
- 增加 `Wallpaper` / `WeatherAnimation` 设置
- 两种 Surface 的淡入淡出切换
- 壁纸模式下暂停 Win2D 渲染
- 动画不可用时自动回退到壁纸
- 建立 `IWeatherSceneStateService`，向背景宿主发布最新天气状态

### 第一阶段：基础时间系统

实现：

- 天空渐变
- 日出、白天、黄昏、夜晚连续变化
- 太阳
- 月亮
- 星星

### 第二阶段：云层

实现：

- 远云
- 近云
- 风向影响
- 云量与透明度变化
- 昼夜环境光影响

### 第三阶段：降水

实现：

- 雨粒子
- 雪粒子
- 粒子池
- 景深
- 风向和风速影响

### 第四阶段：能见度与雷暴

实现：

- 雾
- 水雾
- 闪电随机事件
- 暴风云
- 场景曝光变化

### 第五阶段：场景过渡

实现：

- 时间连续变化
- 天气平滑切换
- 参数指数平滑
- 场景预热
- 粒子渐入渐出

### 第六阶段：性能与可访问性

实现：

- 质量档位
- 自动降级
- 窗口不可见时暂停
- 节电模式
- 减少动画模式
- 帧率监控

---

## 25. 推荐目录结构

```text
WeatherApp/
├── Rendering/
│   ├── WeatherSceneRenderer.cs
│   ├── SceneComposer.cs
│   ├── SceneVisualState.cs
│   ├── IWeatherLayer.cs
│   ├── Layers/
│   │   ├── SkyGradientLayer.cs
│   │   ├── CelestialLayer.cs
│   │   ├── StarLayer.cs
│   │   ├── FarCloudLayer.cs
│   │   ├── NearCloudLayer.cs
│   │   ├── RainLayer.cs
│   │   ├── SnowLayer.cs
│   │   ├── FogLayer.cs
│   │   ├── LightningLayer.cs
│   │   └── AtmosphereLayer.cs
│   ├── Particles/
│   │   ├── WeatherParticle.cs
│   │   ├── ParticlePool.cs
│   │   ├── RainParticleSystem.cs
│   │   └── SnowParticleSystem.cs
│   └── Resources/
│       ├── TextureCache.cs
│       └── EffectCache.cs
├── Weather/
│   ├── WeatherSceneInput.cs
│   ├── WeatherType.cs
│   ├── TimePhase.cs
│   └── WeatherDataAdapter.cs
├── Services/
│   └── IWeatherSceneStateService.cs
├── Configuration/
│   ├── BackgroundMode.cs
│   ├── WeatherRenderQuality.cs
│   ├── WeatherRenderSettings.cs
│   └── weather-render-settings.json
├── MainWindow.xaml
├── MainWindow.xaml.cs
└── Views/
    └── ShellPage.xaml
```

---

## 26. 第一版建议范围

第一版的目标不是完成文档中的全部自然现象，而是先验证“统一背景宿主 + 壁纸/动画切换 + 参数化天气场景”这条主链路。

### 26.1 必须完成

#### 背景模式

- 设置页可以在“壁纸”和“天气动画”之间切换。
- 壁纸模式继续支持默认壁纸、用户图片、裁切和恢复默认。
- 动画模式使用 `MainWindow.BackgroundHost`，所有页面共享同一动画背景。
- 两种模式切换时平滑过渡，不出现黑屏或闪白。
- 应用重启后恢复用户上次选择的背景模式。

#### 时间环境

- 白天
- 黄昏
- 夜晚
- 三个阶段之间连续插值
- 使用城市本地时间；第一版可以在缺少日出日落数据时使用合理的时间段近似

#### 天气场景

- 晴天
- 多云
- 雨
- 雪
- 雾
- 所有天气共用天空、环境光和云量参数，不维护独立视频或完整预制场景
- 雨、雪使用粒子池；雾使用一至两层低频移动纹理或噪声
- 未知天气使用中性的多云场景，不中断渲染

#### 数据与过渡

- 将现有天气快照转换为 `WeatherSceneInput`
- 支持云量、风速、风向、湿度和能见度的可选输入
- 缺失字段必须有稳定的默认值
- 天气更新时对天空、云量、雾和粒子密度做平滑过渡
- 城市切换时使用最近壁纸或旧场景承接，避免空白帧

#### 性能与可访问性

- 第一版只提供 `Auto`、`Low`、`High` 三档质量
- 默认目标帧率为 30 或 60，低档减少粒子和云层数量
- 窗口最小化、不可见或处于壁纸模式时暂停渲染
- 系统关闭动画效果时自动回退到壁纸模式
- Win2D 初始化或设备资源创建失败时自动回退到壁纸，不影响应用其他功能

### 26.2 第一版暂不实现

- 精确太阳和月亮轨迹
- 月相和真实天文学计算
- 雷电序列与暴风云内部发光
- 三层以上体积感云层
- 自动帧率监控与质量恢复
- 沙尘、冰雹、彩虹、极光、流星
- 雨滴玻璃、景深模糊和复杂后处理
- 根据预警级别改变整个场景色调

### 26.3 第一版验收标准

```text
1. 壁纸与动画可以随时切换并跨启动保存。
2. 首页、城市、设置和预警详情始终共享相同背景。
3. 晴、多云、雨、雪、雾五类天气有可辨识差异。
4. 白天、黄昏、夜晚切换无明显跳变。
5. 壁纸模式、窗口最小化时动画不继续占用渲染资源。
6. 动画初始化失败时应用仍能显示壁纸并正常使用。
7. 1920×1080 普通办公设备上连续运行 10 分钟无明显卡顿或资源持续增长。
```

核心原则：

```text
不要制作几十个独立预制场景。

应该让时间、云、降水、风、能见度和氛围事件
通过参数组合生成最终画面。
```

---

## 27. 后续扩展

架构稳定后可以增加：

- 沙尘暴
- 冰雹
- 极光
- 流星
- 月相
- 彩虹
- 城市远景灯光
- 季节色调
- 春季花粉
- 夏季热浪
- 冬季结霜
- 雨滴玻璃效果
- 根据实际风速改变云层速度
- 根据降水概率提前生成过渡场景
- 根据天气预警改变背景色调

---

## 28. 总结

该应用允许用户选择静态壁纸或天气动画。两种模式共用 `MainWindow.BackgroundHost` 和可读性遮罩；天气动画模式的核心不是选择一段固定动画，而是实时合成：

```text
最终画面
= 时间环境
+ 天体
+ 云量
+ 降水
+ 能见度
+ 风
+ 氛围事件
```

推荐实现路线：

```text
WinUI 3
+ MainWindow BackgroundHost
+ Wallpaper / WeatherAnimation 双 Surface
+ Win2D CanvasAnimatedControl
+ 参数化场景模型
+ 分层渲染
+ 粒子池
+ 平滑状态过渡
+ 自适应性能档位
```

这种设计能够在保证性能的同时，支持大量自然组合，例如：

```text
黄昏 + 晴天
夜晚 + 下雪
日出 + 薄雾
蓝调时刻 + 小雨
正午 + 雷暴
```

同时避免为每种组合维护独立资源和动画逻辑。
