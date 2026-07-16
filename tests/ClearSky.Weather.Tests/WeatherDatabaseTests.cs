using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Globalization;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class WeatherDatabaseTests
{
    [TestMethod]
    public async Task DeviceLocationReplacesThePreviousPosition()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"clearsky-{Guid.NewGuid():N}.db");
        try
        {
            var database = new WeatherDatabase(databasePath);
            await database.InitializeAsync();
            await database.SaveAndSetDefaultAsync(
                new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai"));
            await database.SaveAndSetDefaultAsync(
                new WeatherLocation("当前位置", 30.1234, 120.1234, "China Standard Time", null, true));
            await database.SaveAndSetDefaultAsync(
                new WeatherLocation("当前位置", 30.5678, 120.5678, "China Standard Time", null, true));

            var saved = await database.GetSavedAsync();
            var deviceLocations = saved.Where(location => location.IsDeviceLocation).ToArray();

            Assert.HasCount(1, deviceLocations);
            Assert.AreEqual(30.5678, deviceLocations[0].Latitude);
            Assert.IsTrue((await database.GetDefaultAsync())?.IsDeviceLocation);
            Assert.HasCount(2, saved);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    [TestMethod]
    public async Task InitializeUpgradesAnExistingCitiesTable()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"clearsky-{Guid.NewGuid():N}.db");
        try
        {
            await using (var connection = new SqliteConnection($"Data Source={databasePath}"))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    CREATE TABLE cities (
                        id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                        display_name TEXT NOT NULL,
                        latitude REAL NOT NULL,
                        longitude REAL NOT NULL,
                        time_zone_id TEXT NOT NULL,
                        is_favorite INTEGER NOT NULL DEFAULT 1,
                        is_default INTEGER NOT NULL DEFAULT 0,
                        sort_order INTEGER NOT NULL DEFAULT 0,
                        created_at TEXT NOT NULL,
                        UNIQUE (latitude, longitude)
                    );
                    """;
                await command.ExecuteNonQueryAsync();
            }

            var database = new WeatherDatabase(databasePath);
            await database.InitializeAsync();
            await database.SaveAndSetDefaultAsync(
                new WeatherLocation("当前位置", 31.2, 121.5, "China Standard Time", null, true));

            Assert.IsTrue((await database.GetDefaultAsync())?.IsDeviceLocation);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    [TestMethod]
    public async Task SavesSwitchesAndRemovesDefaultLocation()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"clearsky-{Guid.NewGuid():N}.db");
        try
        {
            var database = new WeatherDatabase(databasePath);
            await database.InitializeAsync();
            var shanghai = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai", "101020100");
            var beijing = new WeatherLocation("北京", 39.90, 116.41, "Asia/Shanghai", "101010100");

            Assert.IsNull(await database.GetDefaultAsync());
            await database.SaveAndSetDefaultAsync(shanghai);
            await database.SaveAndSetDefaultAsync(beijing);

            var current = await database.GetDefaultAsync();
            var saved = await database.GetSavedAsync();
            Assert.AreEqual("北京", current?.DisplayName);
            Assert.IsNull(current?.ProviderLocationId);
            Assert.HasCount(2, saved);
            Assert.AreEqual("北京", saved[0].DisplayName);

            await database.RemoveAsync(beijing);

            Assert.AreEqual("上海", (await database.GetDefaultAsync())?.DisplayName);
            Assert.HasCount(1, await database.GetSavedAsync());
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    [TestMethod]
    public async Task WeatherSnapshotsAreStoredByCityAndProvider()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"clearsky-{Guid.NewGuid():N}.db");
        try
        {
            var database = new WeatherDatabase(databasePath);
            await database.InitializeAsync();
            var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");
            var now = DateTimeOffset.UtcNow;
            var snapshot = new WeatherSnapshot(
                "qweather",
                location,
                now,
                new CurrentWeather(
                    now, 26, 28, 72, WeatherCondition.PartlyCloudy, "多云",
                    new CurrentWeatherDetails("东南风", 135, "3", 14, 0, 1008, 18, 35, 17)),
                [new HourlyForecast(now.AddHours(1), 25, WeatherCondition.Cloudy, "多云")],
                [new DailyForecast(DateOnly.FromDateTime(now.Date), 23, 30, WeatherCondition.Cloudy, "多云")]);

            await database.SaveAsync(snapshot, now.AddMinutes(10));

            var cached = await database.GetAsync(location, "qweather");
            var otherProvider = await database.GetAsync(location, "mock");
            Assert.IsNotNull(cached);
            Assert.AreEqual(26, cached.Snapshot.Current.TemperatureCelsius);
            Assert.AreEqual(14, cached.Snapshot.Current.Details?.WindSpeedKilometersPerHour);
            Assert.AreEqual(17, cached.Snapshot.Current.Details?.DewPointCelsius);
            Assert.HasCount(1, cached.Snapshot.Hourly);
            Assert.HasCount(1, cached.Snapshot.Daily);
            Assert.IsNull(otherProvider);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    [TestMethod]
    public async Task LegacyWeatherCacheIsIgnoredAfterModelUpgrade()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"clearsky-{Guid.NewGuid():N}.db");
        try
        {
            var database = new WeatherDatabase(databasePath);
            await database.InitializeAsync();
            await using (var connection = new SqliteConnection($"Data Source={databasePath}"))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    INSERT INTO weather_snapshots (
                        city_key, provider_id, fetched_at, expires_at, model_version, payload_json)
                    VALUES ($cityKey, 'qweather', $now, $expiresAt, 1, '{}');
                    """;
                command.Parameters.AddWithValue("$cityKey", "31.230000,121.470000");
                command.Parameters.AddWithValue(
                    "$now", DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
                command.Parameters.AddWithValue(
                    "$expiresAt",
                    DateTimeOffset.UtcNow.AddMinutes(30).ToString("O", CultureInfo.InvariantCulture));
                await command.ExecuteNonQueryAsync();
            }

            var cached = await database.GetAsync(
                new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai"),
                "qweather");

            Assert.IsNull(cached);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    [TestMethod]
    public async Task AirQualityUsesAnIndependentCache()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"clearsky-{Guid.NewGuid():N}.db");
        try
        {
            var database = new WeatherDatabase(databasePath);
            await database.InitializeAsync();
            var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");
            var now = DateTimeOffset.UtcNow;
            var airQuality = new AirQuality(
                now,
                "42",
                "优",
                "PM2.5",
                "适合户外活动。",
                [new AirPollutant("pm2p5", "PM2.5", 18, "μg/m3")],
                "和风天气",
                ["https://developer.qweather.com/attribution.html"]);

            await database.SaveAirQualityAsync(
                location, "qweather", airQuality, now.AddMinutes(30));

            var cached = await database.GetAirQualityAsync(location, "qweather");
            var otherProvider = await database.GetAirQualityAsync(location, "mock");
            Assert.IsNotNull(cached);
            Assert.AreEqual("42", cached.AirQuality.Aqi);
            Assert.HasCount(1, cached.AirQuality.Pollutants);
            Assert.IsNull(otherProvider);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    [TestMethod]
    public async Task WeatherAlertsUseAnIndependentCache()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"clearsky-{Guid.NewGuid():N}.db");
        try
        {
            var database = new WeatherDatabase(databasePath);
            await database.InitializeAsync();
            var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");
            var now = DateTimeOffset.UtcNow;
            var alerts = new WeatherAlertSet(
                now,
                [
                    new WeatherAlert(
                        "alert-1",
                        "大风蓝色预警",
                        "大风",
                        "上海中心气象台",
                        now,
                        now,
                        now,
                        now.AddHours(12),
                        WeatherAlertSeverity.Minor,
                        "blue",
                        "预计出现较强阵风。",
                        null,
                        "注意出行安全。",
                        "alert",
                        []),
                ],
                ["https://developer.qweather.com/attribution.html"]);

            await database.SaveWeatherAlertsAsync(
                location, "qweather", alerts, now.AddMinutes(10));

            var cached = await database.GetWeatherAlertsAsync(location, "qweather");
            var otherProvider = await database.GetWeatherAlertsAsync(location, "mock");
            var details = await database.FindWeatherAlertAsync("qweather", "alert-1");
            Assert.IsNotNull(cached);
            Assert.HasCount(1, cached.WeatherAlerts.Alerts);
            Assert.AreEqual("alert-1", cached.WeatherAlerts.Alerts[0].Id);
            Assert.AreEqual("大风蓝色预警", details?.Alert.Headline);
            Assert.IsNull(otherProvider);

            Assert.IsTrue(await database.TryMarkNotifiedAsync("qweather", "alert-1", now));
            Assert.IsFalse(await database.TryMarkNotifiedAsync("qweather", "alert-1", now));
            Assert.IsTrue(await database.TryMarkNotifiedAsync(
                "qweather", "alert-1", now.AddMinutes(10)));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    [TestMethod]
    public async Task LegacyAirQualityCacheIsIgnoredAfterModelUpgrade()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"clearsky-{Guid.NewGuid():N}.db");
        try
        {
            var database = new WeatherDatabase(databasePath);
            await database.InitializeAsync();
            await using (var connection = new SqliteConnection($"Data Source={databasePath}"))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    INSERT INTO air_quality_snapshots (
                        city_key, provider_id, fetched_at, expires_at, model_version, payload_json)
                    VALUES ($cityKey, 'qweather', $now, $expiresAt, 1, $payloadJson);
                    """;
                command.Parameters.AddWithValue("$cityKey", "31.230000,121.470000");
                command.Parameters.AddWithValue(
                    "$now", DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
                command.Parameters.AddWithValue(
                    "$expiresAt",
                    DateTimeOffset.UtcNow.AddMinutes(30).ToString("O", CultureInfo.InvariantCulture));
                command.Parameters.AddWithValue("$payloadJson", """
                    {
                      "fetchedAt": "2026-07-15T10:00:00+00:00",
                      "aqi": "42",
                      "category": "优",
                      "pollutants": [],
                      "attributionName": "和风天气",
                      "attributionUrl": "https://developer.qweather.com/attribution.html"
                    }
                    """);
                await command.ExecuteNonQueryAsync();
            }

            var cached = await database.GetAirQualityAsync(
                new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai"),
                "qweather");

            Assert.IsNull(cached);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }
}
