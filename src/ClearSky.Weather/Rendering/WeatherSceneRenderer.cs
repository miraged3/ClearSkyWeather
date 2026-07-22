using System.Numerics;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Services;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Brushes;
using Windows.Foundation;
using Windows.UI;

namespace ClearSky.Weather.Rendering;

public sealed class WeatherSceneRenderer
{
    private WeatherSceneInput? _pendingScene = WeatherSceneInput.Neutral;
    private CanvasBitmap? _sunTexture;
    private CanvasBitmap? _moonTexture;
    private CanvasBitmap? _cumulusTexture;
    private CanvasBitmap? _compactCumulusTexture;
    private CanvasBitmap? _stratusTexture;
    private CanvasBitmap? _cirrusTexture;
    private readonly int _cloudSeed = Random.Shared.Next(10_000, 1_000_000);
    private float _visualHour = (float)WeatherSceneInput.Neutral.LocalTime.TimeOfDay.TotalHours;
    private float _targetHour = (float)WeatherSceneInput.Neutral.LocalTime.TimeOfDay.TotalHours;
    private bool _hasReceivedScene;
    private float _cloudCover = 0.45f;
    private float _targetCloudCover = 0.45f;
    private float _rainAmount;
    private float _targetRainAmount;
    private float _snowAmount;
    private float _targetSnowAmount;
    private float _fogAmount;
    private float _targetFogAmount;
    private float _windSpeed = 8;
    private float _targetWindSpeed = 8;
    private float _windDirection = 90;
    private float _elapsed;

    public WeatherRenderQuality Quality { get; set; } = WeatherRenderQuality.Auto;

    public async Task CreateResourcesAsync(ICanvasResourceCreator resourceCreator)
    {
        ReleaseResources();
        var assetRoot = Path.Combine(AppContext.BaseDirectory, "Assets", "Weather");
        _sunTexture = await CanvasBitmap.LoadAsync(
            resourceCreator,
            Path.Combine(assetRoot, "SunAtmospheric.png"));
        _moonTexture = await CanvasBitmap.LoadAsync(
            resourceCreator,
            Path.Combine(assetRoot, "MoonAtmospheric.png"));
        _cumulusTexture = await CanvasBitmap.LoadAsync(
            resourceCreator,
            Path.Combine(assetRoot, "CloudCumulus.png"));
        _compactCumulusTexture = await CanvasBitmap.LoadAsync(
            resourceCreator,
            Path.Combine(assetRoot, "CloudCumulusSmall.png"));
        _stratusTexture = await CanvasBitmap.LoadAsync(
            resourceCreator,
            Path.Combine(assetRoot, "CloudStratus.png"));
        _cirrusTexture = await CanvasBitmap.LoadAsync(
            resourceCreator,
            Path.Combine(assetRoot, "CloudCirrus.png"));
    }

    public void SetScene(WeatherSceneInput scene) =>
        Interlocked.Exchange(ref _pendingScene, scene);

    public void Update(float deltaTime)
    {
        deltaTime = Math.Clamp(deltaTime, 0, 0.1f);
        if (Interlocked.Exchange(ref _pendingScene, null) is { } scene)
        {
            _targetHour = (float)scene.LocalTime.TimeOfDay.TotalHours;
            if (!_hasReceivedScene)
            {
                _visualHour = _targetHour;
                _hasReceivedScene = true;
            }

            _targetCloudCover = (float)scene.CloudCover;
            _targetWindSpeed = (float)scene.WindSpeedKilometersPerHour;
            _windDirection = (float)scene.WindDirectionDegrees;
            _targetRainAmount = scene.Condition is WeatherCondition.Rain
                or WeatherCondition.Thunderstorm or WeatherCondition.Hail
                or WeatherCondition.FreezingRain or WeatherCondition.Sleet ? 1 : 0;
            _targetSnowAmount = scene.Condition is WeatherCondition.Snow
                or WeatherCondition.Sleet ? 1 : 0;
            _targetFogAmount = scene.Condition is WeatherCondition.Fog
                or WeatherCondition.Haze or WeatherCondition.SandDust
                ? Math.Clamp((float)(1 - (scene.VisibilityKilometers / 18)), 0.35f, 0.9f)
                : 0;
        }

        var blend = 1 - MathF.Exp(-deltaTime * 1.4f);
        var timeBlend = 1 - MathF.Exp(-deltaTime * 1.8f);
        _cloudCover = Lerp(_cloudCover, _targetCloudCover, blend);
        _rainAmount = Lerp(_rainAmount, _targetRainAmount, blend);
        _snowAmount = Lerp(_snowAmount, _targetSnowAmount, blend);
        _fogAmount = Lerp(_fogAmount, _targetFogAmount, blend);
        _windSpeed = Lerp(_windSpeed, _targetWindSpeed, blend);
        _visualHour = LerpHour(_visualHour, _targetHour, timeBlend);
        _targetHour = Mod(_targetHour + (deltaTime / 3600), 24);
        _elapsed += deltaTime;
    }

    public void Draw(CanvasDrawingSession drawingSession, Size size)
    {
        var width = Math.Max(1, (float)size.Width);
        var height = Math.Max(1, (float)size.Height);
        var time = GetTimeLighting(_visualHour);

        var nightTop = Color.FromArgb(255, 9, 20, 50);
        var nightBottom = Color.FromArgb(255, 34, 55, 93);
        var dayTop = Color.FromArgb(255, 65, 144, 222);
        var dayBottom = Color.FromArgb(255, 180, 218, 242);
        var duskTop = Color.FromArgb(255, 73, 86, 154);
        var duskBottom = Color.FromArgb(255, 235, 151, 147);

        var skyTop = LerpColor(nightTop, dayTop, time.Daylight);
        var skyBottom = LerpColor(nightBottom, dayBottom, time.Daylight);
        skyTop = LerpColor(skyTop, duskTop, time.Dusk);
        skyBottom = LerpColor(skyBottom, duskBottom, time.Dusk);

        using (var skyBrush = new CanvasLinearGradientBrush(drawingSession, skyTop, skyBottom)
        {
            StartPoint = Vector2.Zero,
            EndPoint = new Vector2(0, height),
        })
        {
            drawingSession.FillRectangle(0, 0, width, height, skyBrush);
        }

        DrawAtmosphericLight(drawingSession, width, height, time);
        DrawStars(drawingSession, width, height, time.Night);
        DrawCelestialBody(drawingSession, width, height, time);
        DrawClouds(drawingSession, width, height, time.Daylight);
        DrawPrecipitation(drawingSession, width, height);
        DrawFog(drawingSession, width, height);
    }

    private void DrawAtmosphericLight(
        CanvasDrawingSession drawingSession,
        float width,
        float height,
        TimeLighting time)
    {
        if (_visualHour < 5.5f || _visualHour >= 19.5f || time.Daylight < 0.02f)
        {
            return;
        }

        var progress = (_visualHour - 6) / 12;
        var x = width * (0.08f + (0.84f * progress));
        var y = height * (0.34f - (0.22f * MathF.Sin(progress * MathF.PI)));
        var hazeOpacity = time.Daylight * (1 - (_cloudCover * 0.42f));
        using var lightBrush = new CanvasRadialGradientBrush(
            drawingSession,
            Color.FromArgb((byte)(34 * hazeOpacity), 255, 236, 188),
            Color.FromArgb(0, 255, 224, 164))
        {
            Center = new Vector2(x, y),
            RadiusX = Math.Max(180, width * 0.24f),
            RadiusY = Math.Max(150, height * 0.27f),
        };
        drawingSession.FillRectangle(0, 0, width, height, lightBrush);
    }

    private void DrawStars(
        CanvasDrawingSession drawingSession,
        float width,
        float height,
        float nightAmount)
    {
        if (nightAmount < 0.02f)
        {
            return;
        }

        var count = Quality == WeatherRenderQuality.Low ? 36 : 72;
        for (var index = 0; index < count; index++)
        {
            var x = Hash(index * 17 + 3) * width;
            var y = Hash(index * 29 + 11) * height * 0.58f;
            var twinkle = 0.55f + (0.45f * MathF.Sin(_elapsed * 0.7f + index));
            var alpha = (byte)Math.Clamp(nightAmount * twinkle * 185, 0, 185);
            var radius = 0.6f + (Hash(index * 13) * 1.15f);
            drawingSession.FillCircle(x, y, radius, Color.FromArgb(alpha, 235, 242, 255));
        }
    }

    private void DrawCelestialBody(
        CanvasDrawingSession drawingSession,
        float width,
        float height,
        TimeLighting time)
    {
        var hour = _visualHour;
        var isDayBody = hour >= 6 && hour < 18;
        var progress = isDayBody ? (hour - 6) / 12 : ((hour + 6) % 24) / 12;
        var x = width * (0.08f + (0.84f * progress));
        var y = height * (0.34f - (0.22f * MathF.Sin(progress * MathF.PI)));
        var radius = Math.Clamp(Math.Min(width, height) * 0.045f, 20, 52);
        var cloudOcclusion = SmoothStep(0.38f, 0.92f, _cloudCover);
        var atmosphereVisibility = Math.Clamp(
            1 - (cloudOcclusion * 0.96f) - (_fogAmount * 0.72f),
            0,
            1);

        if (isDayBody)
        {
            var sunOpacity = atmosphereVisibility * (0.2f + (time.Daylight * 0.8f));
            if (sunOpacity < 0.015f)
            {
                return;
            }

            if (_sunTexture is not null)
            {
                using var bloom = new CanvasRadialGradientBrush(
                    drawingSession,
                    Color.FromArgb((byte)(76 * sunOpacity), 255, 235, 174),
                    Color.FromArgb(0, 255, 217, 132))
                {
                    Center = new Vector2(x, y),
                    RadiusX = radius * 2.6f,
                    RadiusY = radius * 2.6f,
                };
                drawingSession.FillCircle(x, y, radius * 2.6f, bloom);

                var textureSize = radius * 2.25f;
                drawingSession.DrawImage(
                    _sunTexture,
                    new Rect(
                        x - (textureSize / 2),
                        y - (textureSize / 2),
                        textureSize,
                        textureSize),
                    new Rect(440, 423, 374, 374),
                    sunOpacity);
            }
            return;
        }

        var moonOpacity = atmosphereVisibility * time.Night;
        if (moonOpacity < 0.015f)
        {
            return;
        }

        if (_moonTexture is not null)
        {
            var textureSize = radius * 2.2f;
            drawingSession.DrawImage(
                _moonTexture,
                new Rect(
                    x - (textureSize / 2),
                    y - (textureSize / 2),
                    textureSize,
                    textureSize),
                new Rect(415, 404, 424, 424),
                moonOpacity);
        }
    }

    private void DrawClouds(
        CanvasDrawingSession drawingSession,
        float width,
        float height,
        float daylight)
    {
        if (_cloudCover < 0.03f)
        {
            return;
        }

        if (_cumulusTexture is null ||
            _compactCumulusTexture is null ||
            _stratusTexture is null ||
            _cirrusTexture is null)
        {
            return;
        }

        var maximumCount = Quality switch
        {
            WeatherRenderQuality.Low => 6,
            WeatherRenderQuality.High => 16,
            _ => 11,
        };
        var count = Math.Max(1, (int)MathF.Ceiling(
            maximumCount * (0.24f + (_cloudCover * 0.76f))));
        var directionRadians = _windDirection * MathF.PI / 180;
        var horizontalWind = -MathF.Sin(directionRadians);
        if (MathF.Abs(horizontalWind) < 0.22f)
        {
            horizontalWind = horizontalWind < 0 ? -0.22f : 0.22f;
        }

        var drift = _elapsed * (12 + (_windSpeed * 0.48f)) * horizontalWind;

        for (var layer = 0; layer < 3; layer++)
        {
            for (var index = layer; index < count; index += 3)
            {
                var variation = (index + (_cloudSeed % 7)) % 4;
                var texture = variation switch
                {
                    0 => _cirrusTexture,
                    1 => _stratusTexture,
                    2 => _compactCumulusTexture,
                    _ => _cumulusTexture,
                };
                var sourceRectangle = variation switch
                {
                    0 => new Rect(63, 467, 1132, 281),
                    1 => new Rect(17, 468, 1221, 254),
                    2 => new Rect(106, 357, 1041, 502),
                    _ => new Rect(31, 268, 1193, 700),
                };
                var scale = (0.62f + (CloudHash(index * 31) * 0.42f)) *
                    (layer == 0 ? 0.7f : layer == 1 ? 0.84f : 0.96f);
                var widthFactor = variation switch
                {
                    0 => 2.7f,
                    1 => 2.35f,
                    2 => 1.45f,
                    _ => 1.65f,
                };
                var clusterWidth = 185 * scale * widthFactor;
                var layerSpeed = layer == 0 ? 0.32f : layer == 1 ? 0.58f : 0.88f;
                var span = width + clusterWidth;
                var seededOffset = CloudHash(991) * span;
                var slotPosition = (index + (CloudHash(index * 19 + 5) * 0.58f)) *
                    span / count;
                var x = Mod(
                    seededOffset + slotPosition + (drift * layerSpeed),
                    span) - (clusterWidth * 0.5f);
                var bob = MathF.Sin(
                    (_elapsed * (0.065f + (layer * 0.045f))) +
                    CloudHash(index * 13 + 2) * 6.28f) * (1.2f + layer);
                var yRangeStart = layer == 0 ? 0.07f : layer == 1 ? 0.11f : 0.16f;
                var yRange = layer == 0 ? 0.18f : layer == 1 ? 0.2f : 0.18f;
                var y = height *
                    (yRangeStart + (CloudHash(index * 23 + 8) * yRange)) + bob;
                var opacity = Math.Clamp(
                    (layer == 0 ? 0.22f : layer == 1 ? 0.46f : 0.6f) +
                        (_cloudCover * (layer == 0 ? 0.24f : layer == 1 ? 0.34f : 0.38f)),
                    0,
                    layer == 0 ? 0.46f : layer == 1 ? 0.72f : 0.9f);
                DrawCloudCluster(
                    drawingSession,
                    texture,
                    sourceRectangle,
                    x,
                    y,
                    scale,
                    opacity * (0.7f + (daylight * 0.3f)),
                    widthFactor);
            }
        }
    }

    private static void DrawCloudCluster(
        CanvasDrawingSession drawingSession,
        CanvasBitmap texture,
        Rect sourceRectangle,
        float x,
        float y,
        float scale,
        float opacity,
        float widthFactor)
    {
        var drawWidth = 185 * scale * widthFactor;
        var drawHeight = drawWidth *
            ((float)sourceRectangle.Height / (float)sourceRectangle.Width);
        drawingSession.DrawImage(
            texture,
            new Rect(
                x - (drawWidth / 2),
                y - (drawHeight / 2),
                drawWidth,
                drawHeight),
            sourceRectangle,
            Math.Clamp(opacity, 0, 1));
    }

    private void DrawPrecipitation(
        CanvasDrawingSession drawingSession,
        float width,
        float height)
    {
        if (_rainAmount > 0.01f)
        {
            var count = GetParticleCount(90, 170, 260);
            var horizontalWind = GetHorizontalWind();
            for (var index = 0; index < count; index++)
            {
                var layer = index % 3;
                var depth = (layer + 1) / 3f;
                var speed = 280 + (depth * 570) + (Hash(index * 31) * 170);
                var horizontalSpeed = horizontalWind *
                    (16 + (_windSpeed * 1.35f)) * (0.55f + depth * 0.65f);
                var y = Mod((Hash(index * 7 + 4) * height) + (_elapsed * speed), height + 32) - 16;
                var x = Mod(
                    (Hash(index * 13 + 9) * width) + (_elapsed * horizontalSpeed),
                    width + 24) - 12;
                var slant = horizontalWind * (4 + (_windSpeed * 0.24f)) * depth;
                var length = 6 + (depth * 18) + (Hash(index * 41) * 6);
                var alpha = (byte)Math.Clamp(
                    _rainAmount * (58 + (depth * 112)),
                    0,
                    190);
                drawingSession.DrawLine(
                    x, y, x + slant, y + length,
                    Color.FromArgb(alpha, 216, 235, 255),
                    0.55f + (depth * 0.9f));
            }
        }

        if (_snowAmount <= 0.01f)
        {
            return;
        }

        var snowCount = GetParticleCount(55, 100, 160);
        var snowWind = GetHorizontalWind();
        for (var index = 0; index < snowCount; index++)
        {
            var layer = index % 3;
            var depth = (layer + 1) / 3f;
            var speed = 18 + (depth * 58) + (Hash(index * 43) * 24);
            var y = Mod((Hash(index * 11 + 2) * height) + (_elapsed * speed), height + 18) - 9;
            var drift = _elapsed * snowWind *
                (5 + (_windSpeed * 0.72f)) * (0.45f + depth * 0.65f);
            var sway = MathF.Sin((_elapsed * (0.5f + depth * 0.45f)) + index) *
                (4 + (depth * 8));
            var x = Mod((Hash(index * 17 + 6) * width) + drift + sway, width + 12) - 6;
            var radius = 0.65f + (depth * 2.35f) + (Hash(index * 37) * 0.8f);
            var alpha = (byte)Math.Clamp(
                _snowAmount * (95 + (depth * 130)),
                0,
                230);
            drawingSession.FillCircle(
                x, y, radius,
                Color.FromArgb(alpha, 244, 249, 255));
        }
    }

    private void DrawFog(
        CanvasDrawingSession drawingSession,
        float width,
        float height)
    {
        if (_fogAmount <= 0.01f)
        {
            return;
        }

        var layers = Quality switch
        {
            WeatherRenderQuality.Low => 2,
            WeatherRenderQuality.High => 4,
            _ => 3,
        };
        var horizontalWind = GetHorizontalWind();
        for (var index = 0; index < layers; index++)
        {
            var depth = (index + 1) / (float)layers;
            var radiusX = width * (0.28f + (depth * 0.12f));
            var radiusY = height * (0.12f + (depth * 0.055f));
            var speed = horizontalWind * (3 + (_windSpeed * 0.18f)) * (0.5f + depth);
            var alpha = (byte)Math.Clamp(
                _fogAmount * (34 + (depth * 38)),
                0,
                82);
            var outer = Color.FromArgb(0, 224, 234, 240);
            for (var blob = 0; blob < 3; blob++)
            {
                var x = Mod(
                    (Hash(index * 47 + blob * 19) * (width + radiusX * 2)) +
                        (_elapsed * speed),
                    width + radiusX * 2) - radiusX;
                var wave = MathF.Sin(
                    (_elapsed * (0.07f + index * 0.018f)) + blob * 2.1f);
                var y = height * (0.38f + (depth * 0.31f)) + (wave * height * 0.035f);
                using var fogBrush = new CanvasRadialGradientBrush(
                    drawingSession,
                    Color.FromArgb(alpha, 224, 234, 240),
                    outer)
                {
                    Center = new Vector2(x, y),
                    RadiusX = radiusX,
                    RadiusY = radiusY,
                };
                drawingSession.FillRectangle(
                    x - radiusX,
                    y - radiusY,
                    radiusX * 2,
                    radiusY * 2,
                    fogBrush);
            }
        }
    }

    private float GetHorizontalWind()
    {
        var horizontalWind = -MathF.Sin(_windDirection * MathF.PI / 180);
        if (MathF.Abs(horizontalWind) < 0.12f)
        {
            horizontalWind = horizontalWind < 0 ? -0.12f : 0.12f;
        }

        return horizontalWind;
    }

    private int GetParticleCount(int low, int automatic, int high) => Quality switch
    {
        WeatherRenderQuality.Low => low,
        WeatherRenderQuality.High => high,
        _ => automatic,
    };

    private static TimeLighting GetTimeLighting(double hours)
    {
        var sunrise = SmoothStep(5.5f, 8, (float)hours);
        var sunset = 1 - SmoothStep(17, 20, (float)hours);
        var daylight = sunrise * sunset;
        var dawn = 1 - Math.Clamp(Math.Abs((float)hours - 6.4f) / 1.8f, 0, 1);
        var dusk = 1 - Math.Clamp(Math.Abs((float)hours - 18.5f) / 2.1f, 0, 1);
        return new TimeLighting(daylight, Math.Max(dawn, dusk) * 0.72f, 1 - daylight);
    }

    private static float SmoothStep(float start, float end, float value)
    {
        var amount = Math.Clamp((value - start) / (end - start), 0, 1);
        return amount * amount * (3 - (2 * amount));
    }

    private static Color LerpColor(Color from, Color to, float amount) => Color.FromArgb(
        (byte)Lerp(from.A, to.A, amount),
        (byte)Lerp(from.R, to.R, amount),
        (byte)Lerp(from.G, to.G, amount),
        (byte)Lerp(from.B, to.B, amount));

    private static Color WithAlpha(Color color, float opacity) => Color.FromArgb(
        (byte)Math.Clamp(color.A * opacity, 0, 255), color.R, color.G, color.B);

    private static float Hash(int value)
    {
        var result = MathF.Sin(value * 12.9898f) * 43758.5453f;
        return result - MathF.Floor(result);
    }

    private float CloudHash(int value) => Hash(value + _cloudSeed);

    private static float Mod(float value, float modulus) =>
        ((value % modulus) + modulus) % modulus;

    private static float Lerp(float from, float to, float amount) =>
        from + ((to - from) * amount);

    private static float LerpHour(float from, float to, float amount)
    {
        var difference = Mod(to - from + 12, 24) - 12;
        return Mod(from + (difference * amount), 24);
    }

    public void ReleaseResources()
    {
        _sunTexture?.Dispose();
        _moonTexture?.Dispose();
        _cumulusTexture?.Dispose();
        _compactCumulusTexture?.Dispose();
        _stratusTexture?.Dispose();
        _cirrusTexture?.Dispose();
        _sunTexture = null;
        _moonTexture = null;
        _cumulusTexture = null;
        _compactCumulusTexture = null;
        _stratusTexture = null;
        _cirrusTexture = null;
    }

    private readonly record struct TimeLighting(float Daylight, float Dusk, float Night);
}
