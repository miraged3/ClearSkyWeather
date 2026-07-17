using System.Collections.ObjectModel;
using System.Globalization;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClearSky.Weather.ViewModels;

public partial class CitiesViewModel(
    IWeatherFacade weatherFacade,
    IWeatherLocationStore locationStore,
    IDeviceLocationService deviceLocationService) : ObservableObject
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
        ? "重新定位"
        : "立即定位";

    public string CurrentLocationDescription => IsUsingCurrentLocation
        ? "当前天气正在跟随设备位置，可重新定位以更新。"
        : "通过设备的大致位置快速切换到当地天气。";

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
    }

    [RelayCommand(CanExecute = nameof(CanUseCurrentLocation), IncludeCancelCommand = true)]
    private async Task UseCurrentLocationAsync(CancellationToken cancellationToken)
    {
        try
        {
            IsLocating = true;
            StatusMessage = "正在获取当前位置…";
            var result = await deviceLocationService.GetCurrentLocationAsync(cancellationToken);
            if (result.Status == DeviceLocationStatus.AccessDenied)
            {
                StatusMessage = "无法使用当前位置，请在 Windows 设置中开启位置权限。";
                return;
            }

            if (result.Status != DeviceLocationStatus.Success || result.Location is null)
            {
                StatusMessage = "暂时无法获取当前位置，请稍后重试或手动选择城市。";
                return;
            }

            var resolvedLocation = await ResolveDeviceLocationNameAsync(
                result.Location, cancellationToken);
            await locationStore.SaveAndSetDefaultAsync(resolvedLocation, cancellationToken);
            _defaultLocation = resolvedLocation;
            StatusMessage = "已切换到当前位置。";
            await ReloadSavedLocationsAsync(cancellationToken);
            CurrentLocationChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            StatusMessage = "暂时无法获取当前位置，请稍后重试或手动选择城市。";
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
            var coordinates = string.Create(
                CultureInfo.InvariantCulture,
                $"{location.Longitude:0.00},{location.Latitude:0.00}");
            var results = await weatherFacade.SearchLocationsAsync(
                coordinates, "zh", cancellationToken);
            var match = results.Count > 0 ? results[0] : null;
            if (match is not null && !string.IsNullOrWhiteSpace(match.Location.DisplayName))
            {
                return location with
                {
                    DisplayName = match.Location.DisplayName,
                    TimeZoneId = match.Location.TimeZoneId,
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
            StatusMessage = "请输入城市名称。";
            return;
        }

        try
        {
            IsSearching = true;
            StatusMessage = string.Empty;
            SearchResults.Clear();
            HasSearchResults = false;
            var results = await weatherFacade.SearchLocationsAsync(keyword, "zh", cancellationToken);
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
                StatusMessage = "没有找到匹配的城市，请换个关键词试试。";
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            StatusMessage = "城市搜索暂时不可用，请稍后重试。";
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
            StatusMessage = $"已切换到{locationToSave.DisplayName}。";
            await ReloadSavedLocationsAsync();
            CurrentLocationChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception)
        {
            StatusMessage = "暂时无法切换城市，请稍后重试。";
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
            StatusMessage = $"已切换到{item.Location.DisplayName}。";
            await ReloadSavedLocationsAsync();
            CurrentLocationChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception)
        {
            StatusMessage = "暂时无法切换城市，请稍后重试。";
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
            await locationStore.RemoveAsync(item.Location);
            _defaultLocation = await locationStore.GetDefaultAsync();
            StatusMessage = $"已移除{item.Location.DisplayName}。";
            await ReloadSavedLocationsAsync();
        }
        catch (Exception)
        {
            StatusMessage = "暂时无法移除城市，请稍后重试。";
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
                    ? "当前城市"
                    : location.IsDeviceLocation
                        ? "上次定位 · 点击切换"
                        : "点击切换"));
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
}

public sealed record LocationSearchItem(
    WeatherLocation Location,
    string DisplayName,
    string SecondaryText);

public sealed record SavedLocationItem(
    WeatherLocation Location,
    string DisplayName,
    string StateText);
