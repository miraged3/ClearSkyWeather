using Microsoft.Data.Sqlite;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using System.Globalization;
using System.Text.Json;

namespace ClearSky.Weather.Infrastructure.Persistence;

public sealed class WeatherDatabase(string databasePath) :
    IWeatherLocationStore,
    IWeatherSnapshotStore,
    IAirQualityStore,
    IWeatherAlertsStore,
    IWeatherAlertNotificationStore
{
    private const int WeatherModelVersion = 2;
    private const int AirQualityModelVersion = 2;
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly string _connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = databasePath,
        Mode = SqliteOpenMode.ReadWriteCreate,
        Cache = SqliteCacheMode.Shared,
    }.ToString();

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode = WAL;

            CREATE TABLE IF NOT EXISTS schema_migrations (
                version INTEGER NOT NULL PRIMARY KEY,
                applied_at TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS settings (
                key TEXT NOT NULL PRIMARY KEY,
                value TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS cities (
                id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                display_name TEXT NOT NULL,
                latitude REAL NOT NULL,
                longitude REAL NOT NULL,
                time_zone_id TEXT NOT NULL,
                is_favorite INTEGER NOT NULL DEFAULT 1,
                is_default INTEGER NOT NULL DEFAULT 0,
                is_device_location INTEGER NOT NULL DEFAULT 0,
                sort_order INTEGER NOT NULL DEFAULT 0,
                created_at TEXT NOT NULL,
                UNIQUE (latitude, longitude)
            );

            CREATE TABLE IF NOT EXISTS weather_snapshots (
                city_key TEXT NOT NULL,
                provider_id TEXT NOT NULL,
                fetched_at TEXT NOT NULL,
                expires_at TEXT NOT NULL,
                model_version INTEGER NOT NULL,
                payload_json TEXT NOT NULL,
                PRIMARY KEY (city_key, provider_id)
            );

            CREATE TABLE IF NOT EXISTS air_quality_snapshots (
                city_key TEXT NOT NULL,
                provider_id TEXT NOT NULL,
                fetched_at TEXT NOT NULL,
                expires_at TEXT NOT NULL,
                model_version INTEGER NOT NULL,
                payload_json TEXT NOT NULL,
                PRIMARY KEY (city_key, provider_id)
            );

            CREATE TABLE IF NOT EXISTS weather_alert_snapshots (
                city_key TEXT NOT NULL,
                provider_id TEXT NOT NULL,
                fetched_at TEXT NOT NULL,
                expires_at TEXT NOT NULL,
                model_version INTEGER NOT NULL,
                payload_json TEXT NOT NULL,
                PRIMARY KEY (city_key, provider_id)
            );

            CREATE TABLE IF NOT EXISTS weather_alert_notifications (
                provider_id TEXT NOT NULL,
                alert_id TEXT NOT NULL,
                issued_at TEXT NOT NULL,
                notified_at TEXT NOT NULL,
                PRIMARY KEY (provider_id, alert_id)
            );
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
        await EnsureDeviceLocationColumnAsync(connection, cancellationToken);
    }

    public async Task<WeatherLocation?> GetDefaultAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT display_name, latitude, longitude, time_zone_id, is_device_location
            FROM cities
            WHERE is_default = 1
            LIMIT 1;
            """;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadLocation(reader) : null;
    }

    public async Task<IReadOnlyList<WeatherLocation>> GetSavedAsync(
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT display_name, latitude, longitude, time_zone_id, is_device_location
            FROM cities
            WHERE is_favorite = 1
            ORDER BY is_default DESC, sort_order, id;
            """;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var locations = new List<WeatherLocation>();
        while (await reader.ReadAsync(cancellationToken))
        {
            locations.Add(ReadLocation(reader));
        }

        return locations;
    }

    public async Task SaveAndSetDefaultAsync(
        WeatherLocation location,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();

        await using (var clearDefault = connection.CreateCommand())
        {
            clearDefault.Transaction = transaction;
            clearDefault.CommandText = "UPDATE cities SET is_default = 0 WHERE is_default = 1;";
            await clearDefault.ExecuteNonQueryAsync(cancellationToken);
        }

        if (location.IsDeviceLocation)
        {
            await using var removePreviousDeviceLocation = connection.CreateCommand();
            removePreviousDeviceLocation.Transaction = transaction;
            removePreviousDeviceLocation.CommandText =
                "DELETE FROM cities WHERE is_device_location = 1;";
            await removePreviousDeviceLocation.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var save = connection.CreateCommand())
        {
            save.Transaction = transaction;
            save.CommandText = """
                INSERT INTO cities (
                    display_name, latitude, longitude, time_zone_id,
                    is_favorite, is_default, is_device_location, sort_order, created_at)
                VALUES ($name, $latitude, $longitude, $timeZoneId, 1, 1, $isDeviceLocation, 0, $createdAt)
                ON CONFLICT(latitude, longitude) DO UPDATE SET
                    display_name = excluded.display_name,
                    time_zone_id = excluded.time_zone_id,
                    is_favorite = 1,
                    is_default = 1,
                    is_device_location = excluded.is_device_location;
                """;
            AddLocationParameters(save, location);
            save.Parameters.AddWithValue("$createdAt", DateTimeOffset.UtcNow.ToString("O"));
            await save.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public Task SetDefaultAsync(
        WeatherLocation location,
        CancellationToken cancellationToken = default) =>
        SaveAndSetDefaultAsync(location, cancellationToken);

    public async Task RemoveAsync(
        WeatherLocation location,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();
        await using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM cities WHERE latitude = $latitude AND longitude = $longitude;";
            delete.Parameters.AddWithValue("$latitude", location.Latitude);
            delete.Parameters.AddWithValue("$longitude", location.Longitude);
            await delete.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var selectFallback = connection.CreateCommand())
        {
            selectFallback.Transaction = transaction;
            selectFallback.CommandText = """
                UPDATE cities SET is_default = 1
                WHERE id = (SELECT id FROM cities WHERE is_favorite = 1 ORDER BY sort_order, id LIMIT 1)
                  AND NOT EXISTS (SELECT 1 FROM cities WHERE is_default = 1);
                """;
            await selectFallback.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<WeatherCacheEntry?> GetAsync(
        WeatherLocation location,
        string providerId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT payload_json, expires_at
            FROM weather_snapshots
            WHERE city_key = $cityKey AND provider_id = $providerId AND model_version = $modelVersion
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$cityKey", BuildCityKey(location));
        command.Parameters.AddWithValue("$providerId", providerId);
        command.Parameters.AddWithValue("$modelVersion", WeatherModelVersion);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        try
        {
            var snapshot = JsonSerializer.Deserialize<WeatherSnapshot>(reader.GetString(0), SerializerOptions);
            var expiresAt = DateTimeOffset.Parse(
                reader.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            return snapshot is null ? null : new WeatherCacheEntry(snapshot, expiresAt);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    public async Task SaveAsync(
        WeatherSnapshot snapshot,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO weather_snapshots (
                city_key, provider_id, fetched_at, expires_at, model_version, payload_json)
            VALUES ($cityKey, $providerId, $fetchedAt, $expiresAt, $modelVersion, $payloadJson)
            ON CONFLICT(city_key, provider_id) DO UPDATE SET
                fetched_at = excluded.fetched_at,
                expires_at = excluded.expires_at,
                model_version = excluded.model_version,
                payload_json = excluded.payload_json;
            """;
        command.Parameters.AddWithValue("$cityKey", BuildCityKey(snapshot.Location));
        command.Parameters.AddWithValue("$providerId", snapshot.ProviderId);
        command.Parameters.AddWithValue("$fetchedAt", snapshot.FetchedAt.ToString("O"));
        command.Parameters.AddWithValue("$expiresAt", expiresAt.ToString("O"));
        command.Parameters.AddWithValue("$modelVersion", WeatherModelVersion);
        command.Parameters.AddWithValue("$payloadJson", JsonSerializer.Serialize(snapshot, SerializerOptions));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<AirQualityCacheEntry?> GetAirQualityAsync(
        WeatherLocation location,
        string providerId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT payload_json, expires_at
            FROM air_quality_snapshots
            WHERE city_key = $cityKey AND provider_id = $providerId AND model_version = $modelVersion
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$cityKey", BuildCityKey(location));
        command.Parameters.AddWithValue("$providerId", providerId);
        command.Parameters.AddWithValue("$modelVersion", AirQualityModelVersion);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        try
        {
            var airQuality = JsonSerializer.Deserialize<AirQuality>(reader.GetString(0), SerializerOptions);
            var expiresAt = DateTimeOffset.Parse(
                reader.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            return airQuality is null ? null : new AirQualityCacheEntry(airQuality, expiresAt);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    public async Task SaveAirQualityAsync(
        WeatherLocation location,
        string providerId,
        AirQuality airQuality,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO air_quality_snapshots (
                city_key, provider_id, fetched_at, expires_at, model_version, payload_json)
            VALUES ($cityKey, $providerId, $fetchedAt, $expiresAt, $modelVersion, $payloadJson)
            ON CONFLICT(city_key, provider_id) DO UPDATE SET
                fetched_at = excluded.fetched_at,
                expires_at = excluded.expires_at,
                model_version = excluded.model_version,
                payload_json = excluded.payload_json;
            """;
        command.Parameters.AddWithValue("$cityKey", BuildCityKey(location));
        command.Parameters.AddWithValue("$providerId", providerId);
        command.Parameters.AddWithValue("$fetchedAt", airQuality.FetchedAt.ToString("O"));
        command.Parameters.AddWithValue("$expiresAt", expiresAt.ToString("O"));
        command.Parameters.AddWithValue("$modelVersion", AirQualityModelVersion);
        command.Parameters.AddWithValue("$payloadJson", JsonSerializer.Serialize(airQuality, SerializerOptions));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<WeatherAlertsCacheEntry?> GetWeatherAlertsAsync(
        WeatherLocation location,
        string providerId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT payload_json, expires_at
            FROM weather_alert_snapshots
            WHERE city_key = $cityKey AND provider_id = $providerId AND model_version = $modelVersion
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$cityKey", BuildCityKey(location));
        command.Parameters.AddWithValue("$providerId", providerId);
        command.Parameters.AddWithValue("$modelVersion", WeatherModelVersion);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        try
        {
            var alerts = JsonSerializer.Deserialize<WeatherAlertSet>(
                reader.GetString(0), SerializerOptions);
            var expiresAt = DateTimeOffset.Parse(
                reader.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            return alerts is null ? null : new WeatherAlertsCacheEntry(alerts, expiresAt);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    public async Task SaveWeatherAlertsAsync(
        WeatherLocation location,
        string providerId,
        WeatherAlertSet weatherAlerts,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO weather_alert_snapshots (
                city_key, provider_id, fetched_at, expires_at, model_version, payload_json)
            VALUES ($cityKey, $providerId, $fetchedAt, $expiresAt, $modelVersion, $payloadJson)
            ON CONFLICT(city_key, provider_id) DO UPDATE SET
                fetched_at = excluded.fetched_at,
                expires_at = excluded.expires_at,
                model_version = excluded.model_version,
                payload_json = excluded.payload_json;
            """;
        command.Parameters.AddWithValue("$cityKey", BuildCityKey(location));
        command.Parameters.AddWithValue("$providerId", providerId);
        command.Parameters.AddWithValue("$fetchedAt", weatherAlerts.FetchedAt.ToString("O"));
        command.Parameters.AddWithValue("$expiresAt", expiresAt.ToString("O"));
        command.Parameters.AddWithValue("$modelVersion", WeatherModelVersion);
        command.Parameters.AddWithValue(
            "$payloadJson", JsonSerializer.Serialize(weatherAlerts, SerializerOptions));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<WeatherAlertDetails?> FindWeatherAlertAsync(
        string providerId,
        string alertId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT payload_json
            FROM weather_alert_snapshots
            WHERE provider_id = $providerId AND model_version = $modelVersion
            ORDER BY fetched_at DESC;
            """;
        command.Parameters.AddWithValue("$providerId", providerId);
        command.Parameters.AddWithValue("$modelVersion", WeatherModelVersion);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            try
            {
                var weatherAlerts = JsonSerializer.Deserialize<WeatherAlertSet>(
                    reader.GetString(0), SerializerOptions);
                var alert = weatherAlerts?.Alerts?.FirstOrDefault(item =>
                    string.Equals(item.Id, alertId, StringComparison.Ordinal));
                if (alert is not null)
                {
                    return new WeatherAlertDetails(alert, weatherAlerts?.Attributions ?? []);
                }
            }
            catch (JsonException)
            {
            }
        }

        return null;
    }

    public async Task<bool> TryMarkNotifiedAsync(
        string providerId,
        string alertId,
        DateTimeOffset issuedAt,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO weather_alert_notifications (provider_id, alert_id, issued_at, notified_at)
            VALUES ($providerId, $alertId, $issuedAt, $notifiedAt)
            ON CONFLICT(provider_id, alert_id) DO UPDATE SET
                issued_at = excluded.issued_at,
                notified_at = excluded.notified_at
            WHERE excluded.issued_at > weather_alert_notifications.issued_at;
            """;
        command.Parameters.AddWithValue("$providerId", providerId);
        command.Parameters.AddWithValue("$alertId", alertId);
        command.Parameters.AddWithValue(
            "$issuedAt", issuedAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue(
            "$notifiedAt", now.ToString("O", CultureInfo.InvariantCulture));
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static WeatherLocation ReadLocation(SqliteDataReader reader) => new(
        reader.GetString(0),
        reader.GetDouble(1),
        reader.GetDouble(2),
        reader.GetString(3),
        null,
        reader.GetInt32(4) != 0);

    private static void AddLocationParameters(SqliteCommand command, WeatherLocation location)
    {
        command.Parameters.AddWithValue("$name", location.DisplayName);
        command.Parameters.AddWithValue("$latitude", location.Latitude);
        command.Parameters.AddWithValue("$longitude", location.Longitude);
        command.Parameters.AddWithValue("$timeZoneId", location.TimeZoneId);
        command.Parameters.AddWithValue("$isDeviceLocation", location.IsDeviceLocation ? 1 : 0);
    }

    private static async Task EnsureDeviceLocationColumnAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
        if (await HasColumnAsync(connection, "cities", "is_device_location", cancellationToken))
        {
            return;
        }

        try
        {
            await using var migration = connection.CreateCommand();
            migration.CommandText =
                "ALTER TABLE cities ADD COLUMN is_device_location INTEGER NOT NULL DEFAULT 0;";
            await migration.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 1)
        {
            if (!await HasColumnAsync(
                    connection, "cities", "is_device_location", cancellationToken))
            {
                throw;
            }
        }
    }

    private static async Task<bool> HasColumnAsync(
        SqliteConnection connection,
        string tableName,
        string columnName,
        CancellationToken cancellationToken)
    {
        await using var inspect = connection.CreateCommand();
        inspect.CommandText = $"PRAGMA table_info({tableName});";
        await using var reader = await inspect.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (string.Equals(reader.GetString(1), columnName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string BuildCityKey(WeatherLocation location) =>
        FormattableString.Invariant($"{location.Latitude:F6},{location.Longitude:F6}");
}
