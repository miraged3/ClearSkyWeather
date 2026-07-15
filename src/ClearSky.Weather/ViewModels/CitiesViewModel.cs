using System.Collections.ObjectModel;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClearSky.Weather.ViewModels;

public partial class CitiesViewModel(
    IWeatherFacade weatherFacade,
    IWeatherLocationStore locationStore) : ObservableObject
{
    private WeatherLocation? _defaultLocation;

    public event EventHandler? CurrentLocationChanged;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
    public partial bool IsSearching { get; set; }

    public ObservableCollection<LocationSearchItem> SearchResults { get; } = [];

    public ObservableCollection<SavedLocationItem> SavedLocations { get; } = [];

    private bool CanSearch() => !IsSearching;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        _defaultLocation = await locationStore.GetDefaultAsync(cancellationToken);
        await ReloadSavedLocationsAsync(cancellationToken);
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
            var results = await weatherFacade.SearchLocationsAsync(keyword, "zh", cancellationToken);
            foreach (var result in results)
            {
                SearchResults.Add(new LocationSearchItem(
                    result.Location,
                    result.Location.DisplayName,
                    BuildSecondaryText(result)));
            }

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
        var locations = await locationStore.GetSavedAsync(cancellationToken);
        SavedLocations.Clear();
        foreach (var location in locations)
        {
            var isCurrent = IsSameLocation(location, _defaultLocation);
            SavedLocations.Add(new SavedLocationItem(
                location,
                location.DisplayName,
                isCurrent ? "当前城市" : "点击切换"));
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
