using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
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
            DisplayName = "浦东新区",
            TimeZoneId = "Asia/Shanghai",
        };
        var viewModel = new CitiesViewModel(
            new StubWeatherFacade([
                new LocationSearchResult(
                    resolvedLocation, "浦东新区", "中国", "qweather"),
            ]),
            locationStore,
            new StubDeviceLocationService(
                new DeviceLocationResult(DeviceLocationStatus.Success, location)));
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
                new DeviceLocationResult(DeviceLocationStatus.AccessDenied)));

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
                new DeviceLocationResult(DeviceLocationStatus.Success, location)));

        await viewModel.LoadAsync();

        Assert.IsTrue(viewModel.IsUsingCurrentLocation);
        Assert.AreEqual("重新定位", viewModel.CurrentLocationActionText);
        StringAssert.Contains(viewModel.CurrentLocationDescription, "正在跟随设备位置");
    }

    private sealed class StubDeviceLocationService(DeviceLocationResult result)
        : IDeviceLocationService
    {
        public Task<DeviceLocationResult> GetCurrentLocationAsync(
            CancellationToken cancellationToken = default) => Task.FromResult(result);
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
        IReadOnlyList<LocationSearchResult>? searchResults = null) : IWeatherFacade
    {
        public Task<WeatherCacheEntry?> GetCachedWeatherAsync(
            WeatherQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult<WeatherCacheEntry?>(null);

        public Task<WeatherResult> GetWeatherAsync(
            WeatherQuery query,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<LocationSearchResult>> SearchLocationsAsync(
            string keyword,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult(searchResults ?? []);
    }
}
