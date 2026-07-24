using System.Collections.ObjectModel;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Core.Localization;
using ClearSky.Weather.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClearSky.Weather.ViewModels;

public partial class CitiesViewModel(
    IWeatherFacade weatherFacade,
    IWeatherLocationStore locationStore,
    IDeviceLocationService deviceLocationService,
    IReverseGeocodingService reverseGeocodingService,
    IAppLanguageService languageService,
    IAppPreferencesService? preferencesService = null) : ObservableObject
{
    private WeatherLocation? _defaultLocation;

    public event EventHandler? CurrentLocationChanged;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    [NotifyPropertyChangedFor(nameof(HasFeedback))]
    public partial string StatusMessage { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
    [NotifyCanExecuteChangedFor(nameof(UseCurrentLocationCommand))]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    [NotifyPropertyChangedFor(nameof(HasFeedback))]
    public partial bool IsSearching { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UseCurrentLocationCommand))]
    [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    [NotifyPropertyChangedFor(nameof(HasFeedback))]
    public partial bool IsLocating { get; set; }

    public bool IsBusy => IsSearching || IsLocating;

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public bool HasFeedback => IsBusy || HasStatusMessage;

    [ObservableProperty]
    public partial bool HasSearchResults { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentLocationActionText))]
    [NotifyPropertyChangedFor(nameof(CurrentLocationDescription))]
    public partial bool IsUsingCurrentLocation { get; set; }

    public string CurrentLocationActionText => IsUsingCurrentLocation
        ? T("重新定位", "Locate again")
        : T("立即定位", "Use my location");

    public string CurrentLocationDescription => IsUsingCurrentLocation
        ? T("当前天气正在跟随设备位置。刷新时，坐标会发送给地理编码和天气服务；可在 Windows 位置设置中撤销权限。",
            "Weather is following your device location. On refresh, coordinates are sent to geocoding and weather services; permission can be revoked in Windows location settings.")
        : T("定位后，坐标会发送给第三方地理编码和天气服务，以显示当地天气；可在 Windows 位置设置中撤销权限。",
            "After locating, coordinates are sent to third-party geocoding and weather services to show local weather; permission can be revoked in Windows location settings.");

    public ObservableCollection<LocationSearchItem> SearchResults { get; } = [];

    public ObservableCollection<SavedLocationItem> SavedLocations { get; } = [];

    public void ClearSearchSuggestions()
    {
        SearchResults.Clear();
        HasSearchResults = false;
        StatusMessage = string.Empty;
    }

    private bool CanSearch() => !IsBusy;

    private bool CanUseCurrentLocation() => !IsBusy;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        _defaultLocation = await locationStore.GetDefaultAsync(cancellationToken);
        await ReloadSavedLocationsAsync(cancellationToken);
        await RefreshSavedLocationWeatherAsync(cancellationToken);
    }

    [RelayCommand(CanExecute = nameof(CanUseCurrentLocation), IncludeCancelCommand = true)]
    private async Task UseCurrentLocationAsync(CancellationToken cancellationToken)
    {
        try
        {
            IsLocating = true;
            StatusMessage = T("正在获取当前位置…", "Getting your current location…");
            var result = await deviceLocationService.GetCurrentLocationAsync(cancellationToken);
            if (result.Status == DeviceLocationStatus.AccessDenied)
            {
                StatusMessage = T(
                    "无法使用当前位置，请在 Windows 设置中开启位置权限。",
                    "Current location is unavailable. Enable location access in Windows Settings.");
                return;
            }

            if (result.Status != DeviceLocationStatus.Success || result.Location is null)
            {
                StatusMessage = T(
                    "暂时无法获取当前位置，请稍后重试或手动选择城市。",
                    "Could not get your location. Try again later or choose a city manually.");
                return;
            }

            var resolvedLocation = await ResolveDeviceLocationNameAsync(
                result.Location, cancellationToken);
            await locationStore.SaveAndSetDefaultAsync(resolvedLocation, cancellationToken);
            _defaultLocation = resolvedLocation;
            StatusMessage = T("已切换到当前位置。", "Switched to your current location.");
            await ReloadSavedLocationsAsync(cancellationToken);
            CurrentLocationChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            StatusMessage = T(
                "暂时无法获取当前位置，请稍后重试或手动选择城市。",
                "Could not get your location. Try again later or choose a city manually.");
        }
        finally
        {
            IsLocating = false;
        }
    }

    private async Task<WeatherLocation> ResolveDeviceLocationNameAsync(
        WeatherLocation location,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await reverseGeocodingService.ReverseGeocodeAsync(
                location.Latitude,
                location.Longitude,
                languageService.ReverseGeocodingLanguage,
                cancellationToken);
            if (result is not null && !string.IsNullOrWhiteSpace(result.DisplayName))
            {
                return location with
                {
                    DisplayName = result.DisplayName,
                };
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
        }

        return location;
    }

    [RelayCommand(CanExecute = nameof(CanSearch), IncludeCancelCommand = true)]
    private async Task SearchAsync(CancellationToken cancellationToken)
    {
        var keyword = SearchText.Trim();
        if (string.IsNullOrWhiteSpace(keyword))
        {
            StatusMessage = T("请输入城市名称。", "Enter a city name.");
            return;
        }

        try
        {
            IsSearching = true;
            StatusMessage = string.Empty;
            SearchResults.Clear();
            HasSearchResults = false;
            var results = await weatherFacade.SearchLocationsAsync(
                keyword, languageService.WeatherApiLanguage, cancellationToken);
            foreach (var result in results)
            {
                SearchResults.Add(new LocationSearchItem(
                    result.Location,
                    result.Location.DisplayName,
                    BuildSecondaryText(result)));
            }

            HasSearchResults = SearchResults.Count > 0;

            if (SearchResults.Count == 0)
            {
                StatusMessage = T("没有找到匹配的城市，请换个关键词试试。",
                    "No matching city was found. Try another search.");
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            StatusMessage = T("城市搜索暂时不可用，请稍后重试。",
                "City search is unavailable. Please try again later.");
        }
        finally
        {
            IsSearching = false;
        }
    }

    [RelayCommand]
    private async Task UseSearchResultAsync(LocationSearchItem? item)
    {
        if (item is null)
        {
            return;
        }

        try
        {
            var locationToSave = item.Location with { ProviderLocationId = null };
            await locationStore.SaveAndSetDefaultAsync(locationToSave);
            _defaultLocation = locationToSave;
            StatusMessage = T($"已切换到{locationToSave.DisplayName}。",
                $"Switched to {locationToSave.DisplayName}.");
            await ReloadSavedLocationsAsync();
            CurrentLocationChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception)
        {
            StatusMessage = T("暂时无法切换城市，请稍后重试。",
                "Could not switch cities. Please try again later.");
        }
    }

    [RelayCommand]
    private async Task UseSavedLocationAsync(SavedLocationItem? item)
    {
        if (item is null)
        {
            return;
        }

        try
        {
            await locationStore.SetDefaultAsync(item.Location);
            _defaultLocation = item.Location;
            StatusMessage = T($"已切换到{item.Location.DisplayName}。",
                $"Switched to {item.Location.DisplayName}.");
            await ReloadSavedLocationsAsync();
            CurrentLocationChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception)
        {
            StatusMessage = T("暂时无法切换城市，请稍后重试。",
                "Could not switch cities. Please try again later.");
        }
    }

    [RelayCommand]
    private async Task RemoveSavedLocationAsync(SavedLocationItem? item)
    {
        if (item is null)
        {
            return;
        }

        try
        {
            var removedCurrentLocation = IsSameLocation(item.Location, _defaultLocation);
            await locationStore.RemoveAsync(item.Location);
            _defaultLocation = await locationStore.GetDefaultAsync();
            StatusMessage = T($"已移除{item.Location.DisplayName}。",
                $"Removed {item.Location.DisplayName}.");
            await ReloadSavedLocationsAsync();
            if (!removedCurrentLocation)
            {
                await RefreshSavedLocationWeatherAsync();
            }

            if (removedCurrentLocation)
            {
                CurrentLocationChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception)
        {
            StatusMessage = T("暂时无法移除城市，请稍后重试。",
                "Could not remove the city. Please try again later.");
        }
    }

    private async Task ReloadSavedLocationsAsync(CancellationToken cancellationToken = default)
    {
        IsUsingCurrentLocation = _defaultLocation?.IsDeviceLocation == true;
        var locations = await locationStore.GetSavedAsync(cancellationToken);
        SavedLocations.Clear();
        foreach (var location in locations)
        {
            var isCurrent = IsSameLocation(location, _defaultLocation);
            SavedLocations.Add(new SavedLocationItem(
                location,
                location.DisplayName,
                isCurrent
                    ? T("当前城市", "Current city")
                    : location.IsDeviceLocation
                        ? T("上次定位 · 点击切换", "Last located · Click to switch")
                        : T("点击切换", "Click to switch"),
                T("正在更新…", "Updating…")));
        }
    }

    private async Task RefreshSavedLocationWeatherAsync(
        CancellationToken cancellationToken = default)
    {
        var items = SavedLocations.ToArray();
        if (items.Length == 0)
        {
            return;
        }

        var temperatureUnit = preferencesService?.Load().TemperatureUnit ??
            TemperatureUnit.Celsius;
        using var concurrency = new SemaphoreSlim(3);
        var refreshTasks = items.Select(item => RefreshSavedLocationWeatherAsync(
            item, temperatureUnit, concurrency, cancellationToken));
        await Task.WhenAll(refreshTasks);
    }

    private async Task RefreshSavedLocationWeatherAsync(
        SavedLocationItem item,
        TemperatureUnit temperatureUnit,
        SemaphoreSlim concurrency,
        CancellationToken cancellationToken)
    {
        await concurrency.WaitAsync(cancellationToken);
        string weatherText;
        try
        {
            var query = new WeatherQuery(
                item.Location,
                languageService.WeatherApiLanguage,
                ForceRefresh: true);
            var result = await weatherFacade.GetWeatherAsync(query, cancellationToken);
            var current = result.Snapshot.Current;
            var formattedTemperature =
                $"{TemperatureFormatter.Format(current.TemperatureCelsius, temperatureUnit)}" +
                (temperatureUnit == TemperatureUnit.Fahrenheit ? "F" : "C");
            weatherText = string.IsNullOrWhiteSpace(current.Description)
                ? formattedTemperature
                : $"{current.Description} · {formattedTemperature}";
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            weatherText = T("天气暂不可用", "Weather unavailable");
        }
        finally
        {
            concurrency.Release();
        }

        var index = SavedLocations.IndexOf(item);
        if (index >= 0)
        {
            SavedLocations[index] = item with { WeatherText = weatherText };
        }
    }

    private static bool IsSameLocation(WeatherLocation location, WeatherLocation? other) =>
        other is not null &&
        Math.Abs(location.Latitude - other.Latitude) < 0.000001 &&
        Math.Abs(location.Longitude - other.Longitude) < 0.000001;

    private static string BuildSecondaryText(LocationSearchResult result) =>
        string.Join(" · ", new[] { result.AdministrativeArea, result.Country }
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase));

    private string T(string simplifiedChinese, string english) =>
        languageService.Localize(simplifiedChinese, english);
}

public sealed record LocationSearchItem(
    WeatherLocation Location,
    string DisplayName,
    string SecondaryText);

public sealed record SavedLocationItem(
    WeatherLocation Location,
    string DisplayName,
    string StateText,
    string WeatherText);
