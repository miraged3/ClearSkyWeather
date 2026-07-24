using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Core.Localization;
using ClearSky.Weather.Services;
using ClearSky.Weather.ViewModels;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class CitiesViewModelTests
{
    [TestMethod]
    public async Task CurrentLocationBecomesTheDefaultCity()
    {
        var location = new WeatherLocation(
            "当前位置", 31.2345, 121.4567, "China Standard Time", null, true);
        var locationStore = new StubLocationStore();
        var resolvedLocation = location with
        {
            DisplayName = "上海市, 浦东新区",
        };
        var viewModel = new CitiesViewModel(
            new StubWeatherFacade(),
            locationStore,
            new StubDeviceLocationService(
                new DeviceLocationResult(DeviceLocationStatus.Success, location)),
            new StubReverseGeocodingService(
                new ReverseGeocodingResult("上海市", "浦东新区")),
            new StubLanguageService());
        var changed = false;
        viewModel.CurrentLocationChanged += (_, _) => changed = true;

        await viewModel.LoadAsync();
        await viewModel.UseCurrentLocationCommand.ExecuteAsync(null);

        Assert.AreEqual(resolvedLocation, locationStore.DefaultLocation);
        Assert.AreEqual("已切换到当前位置。", viewModel.StatusMessage);
        Assert.IsTrue(changed);
        Assert.IsTrue(viewModel.IsUsingCurrentLocation);
        Assert.AreEqual("重新定位", viewModel.CurrentLocationActionText);
        Assert.HasCount(1, viewModel.SavedLocations);
        Assert.AreEqual("当前城市", viewModel.SavedLocations[0].StateText);
    }

    [TestMethod]
    public async Task DeniedLocationAccessKeepsTheCurrentCity()
    {
        var original = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");
        var locationStore = new StubLocationStore(original);
        var viewModel = new CitiesViewModel(
            new StubWeatherFacade(),
            locationStore,
            new StubDeviceLocationService(
                new DeviceLocationResult(DeviceLocationStatus.AccessDenied)),
            new StubReverseGeocodingService(),
            new StubLanguageService());

        await viewModel.LoadAsync();
        await viewModel.UseCurrentLocationCommand.ExecuteAsync(null);

        Assert.AreEqual(original, locationStore.DefaultLocation);
        StringAssert.Contains(viewModel.StatusMessage, "Windows 设置");
        Assert.IsFalse(viewModel.IsLocating);
    }

    [TestMethod]
    public async Task LoadedDeviceLocationIsShownAsCurrent()
    {
        var location = new WeatherLocation(
            "当前位置", 31.2345, 121.4567, "China Standard Time", null, true);
        var viewModel = new CitiesViewModel(
            new StubWeatherFacade(),
            new StubLocationStore(location),
            new StubDeviceLocationService(
                new DeviceLocationResult(DeviceLocationStatus.Success, location)),
            new StubReverseGeocodingService(),
            new StubLanguageService());

        await viewModel.LoadAsync();

        Assert.IsTrue(viewModel.IsUsingCurrentLocation);
        Assert.AreEqual("重新定位", viewModel.CurrentLocationActionText);
        StringAssert.Contains(viewModel.CurrentLocationDescription, "正在跟随设备位置");
    }

    [TestMethod]
    public async Task LoadingCitiesForceRefreshesWeatherUsingThePreferredUnit()
    {
        var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");
        var now = new DateTimeOffset(2026, 7, 24, 8, 0, 0, TimeSpan.Zero);
        var weatherFacade = new StubWeatherFacade(
            weatherResultFactory: query => new WeatherResult(
                new WeatherSnapshot(
                    "stub",
                    query.Location,
                    now,
                    new CurrentWeather(
                        now, 20, 20, 60, WeatherCondition.Clear, "晴"),
                    [],
                    []),
                false,
                false));
        var viewModel = new CitiesViewModel(
            weatherFacade,
            new StubLocationStore(location),
            new StubDeviceLocationService(
                new DeviceLocationResult(DeviceLocationStatus.Unavailable)),
            new StubReverseGeocodingService(),
            new StubLanguageService(),
            new StubPreferencesService(
                new AppPreferences(TemperatureUnit.Fahrenheit)));

        await viewModel.LoadAsync();

        Assert.AreEqual("晴 · 68°F", viewModel.SavedLocations[0].WeatherText);
        Assert.IsNotNull(weatherFacade.LastWeatherQuery);
        Assert.IsTrue(weatherFacade.LastWeatherQuery.ForceRefresh);
    }

    [TestMethod]
    public async Task RemovingOnlyCurrentCityNotifiesThatTheDefaultLocationChanged()
    {
        var location = new WeatherLocation("杭州", 30.27, 120.15, "Asia/Shanghai");
        var locationStore = new StubLocationStore(location);
        var viewModel = new CitiesViewModel(
            new StubWeatherFacade(),
            locationStore,
            new StubDeviceLocationService(
                new DeviceLocationResult(DeviceLocationStatus.Unavailable)),
            new StubReverseGeocodingService(),
            new StubLanguageService());
        var changed = false;
        viewModel.CurrentLocationChanged += (_, _) => changed = true;

        await viewModel.LoadAsync();
        await viewModel.RemoveSavedLocationCommand.ExecuteAsync(viewModel.SavedLocations[0]);

        Assert.IsNull(locationStore.DefaultLocation);
        Assert.IsTrue(changed);
        Assert.IsEmpty(viewModel.SavedLocations);
    }

    private sealed class StubDeviceLocationService(DeviceLocationResult result)
        : IDeviceLocationService
    {
        public Task<DeviceLocationResult> GetCurrentLocationAsync(
            CancellationToken cancellationToken = default) => Task.FromResult(result);
    }

    private sealed class StubReverseGeocodingService(
        ReverseGeocodingResult? result = null) : IReverseGeocodingService
    {
        public Task<ReverseGeocodingResult?> ReverseGeocodeAsync(
            double latitude,
            double longitude,
            string language,
            CancellationToken cancellationToken = default) => Task.FromResult(result);
    }

    private sealed class StubLanguageService : IAppLanguageService
    {
        public AppLanguagePreference Preference => AppLanguagePreference.SimplifiedChinese;
        public string EffectiveLanguageTag => "zh-CN";
        public string WeatherApiLanguage => "zh";
        public string ReverseGeocodingLanguage => "zh-Hans";
        public string Localize(string simplifiedChinese, string english) => simplifiedChinese;
        public void Apply(AppLanguagePreference preference) { }
    }

    private sealed class StubLocationStore : IWeatherLocationStore
    {
        private readonly List<WeatherLocation> _locations = [];

        public StubLocationStore(WeatherLocation? defaultLocation = null)
        {
            DefaultLocation = defaultLocation;
            if (defaultLocation is not null)
            {
                _locations.Add(defaultLocation);
            }
        }

        public WeatherLocation? DefaultLocation { get; private set; }

        public Task<WeatherLocation?> GetDefaultAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(DefaultLocation);

        public Task<IReadOnlyList<WeatherLocation>> GetSavedAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WeatherLocation>>(_locations.ToArray());

        public Task SaveAndSetDefaultAsync(
            WeatherLocation location,
            CancellationToken cancellationToken = default)
        {
            _locations.RemoveAll(item => item.IsDeviceLocation && location.IsDeviceLocation);
            if (!_locations.Contains(location))
            {
                _locations.Add(location);
            }

            DefaultLocation = location;
            return Task.CompletedTask;
        }

        public Task SetDefaultAsync(
            WeatherLocation location,
            CancellationToken cancellationToken = default) =>
            SaveAndSetDefaultAsync(location, cancellationToken);

        public Task RemoveAsync(
            WeatherLocation location,
            CancellationToken cancellationToken = default)
        {
            _locations.Remove(location);
            if (DefaultLocation == location)
            {
                DefaultLocation = _locations.FirstOrDefault();
            }

            return Task.CompletedTask;
        }
    }

    private sealed class StubWeatherFacade(
        IReadOnlyList<LocationSearchResult>? searchResults = null,
        Func<WeatherQuery, WeatherResult>? weatherResultFactory = null) : IWeatherFacade
    {
        public WeatherQuery? LastWeatherQuery { get; private set; }

        public Task<WeatherCacheEntry?> GetCachedWeatherAsync(
            WeatherQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult<WeatherCacheEntry?>(null);

        public Task<WeatherResult> GetWeatherAsync(
            WeatherQuery query,
            CancellationToken cancellationToken)
        {
            LastWeatherQuery = query;
            return weatherResultFactory is null
                ? throw new NotSupportedException()
                : Task.FromResult(weatherResultFactory(query));
        }

        public Task<IReadOnlyList<LocationSearchResult>> SearchLocationsAsync(
            string keyword,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult(searchResults ?? []);
    }

    private sealed class StubPreferencesService(AppPreferences preferences)
        : IAppPreferencesService
    {
        public AppPreferences Load() => preferences;

        public void Save(AppPreferences updatedPreferences) =>
            preferences = updatedPreferences;
    }
}
