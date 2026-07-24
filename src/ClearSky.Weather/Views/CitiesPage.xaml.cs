using ClearSky.Weather.ViewModels;
using ClearSky.Weather.Core.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Windows.System;

namespace ClearSky.Weather.Views;

public sealed partial class CitiesPage : Page, IDisposable
{
    private int _searchRequestVersion;
    private readonly IAppLanguageService _languageService;
    private CancellationTokenSource? _loadCancellation;
    private bool _focusSearchOnLoad;

    public CitiesPage()
    {
        ViewModel = App.Services.GetRequiredService<CitiesViewModel>();
        _languageService = App.Services.GetRequiredService<IAppLanguageService>();
        ViewModel.CurrentLocationChanged += OnCurrentLocationChanged;
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public CitiesViewModel ViewModel { get; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _focusSearchOnLoad = Equals(e.Parameter, CitiesNavigationMode.FocusSearch);
    }

    private void OnCurrentLocationChanged(object? sender, EventArgs e)
    {
        Frame.Navigate(typeof(HomePage), HomeNavigationMode.RefreshWeather);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _loadCancellation?.Cancel();
        _loadCancellation?.Dispose();
        _loadCancellation = new CancellationTokenSource();
        try
        {
            await ViewModel.LoadAsync(_loadCancellation.Token);
            if (_focusSearchOnLoad)
            {
                CitySearchBox.Focus(FocusState.Programmatic);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CancelPendingLoad();
    }

    public void Dispose()
    {
        Loaded -= OnLoaded;
        Unloaded -= OnUnloaded;
        ViewModel.CurrentLocationChanged -= OnCurrentLocationChanged;
        CancelPendingLoad();
    }

    private void CancelPendingLoad()
    {
        _loadCancellation?.Cancel();
        _loadCancellation?.Dispose();
        _loadCancellation = null;
    }

    private async void OnCitySearchTextChanged(
        AutoSuggestBox sender,
        AutoSuggestBoxTextChangedEventArgs e)
    {
        if (e.Reason != AutoSuggestionBoxTextChangeReason.UserInput)
        {
            return;
        }

        var searchRequestVersion = ++_searchRequestVersion;

        ViewModel.SearchCancelCommand.Execute(null);
        ViewModel.ClearSearchSuggestions();
        ViewModel.SearchText = sender.Text;
        if (string.IsNullOrWhiteSpace(sender.Text))
        {
            return;
        }

        try
        {
            await Task.Delay(300);
            if (searchRequestVersion != _searchRequestVersion)
            {
                return;
            }

            while (ViewModel.IsSearching)
            {
                await Task.Delay(25);
                if (searchRequestVersion != _searchRequestVersion)
                {
                    return;
                }
            }

            if (ViewModel.SearchCommand.CanExecute(null))
            {
                await ViewModel.SearchCommand.ExecuteAsync(null);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void OnCitySearchQuerySubmitted(
        AutoSuggestBox sender,
        AutoSuggestBoxQuerySubmittedEventArgs e)
    {
        _searchRequestVersion++;
        if (e.ChosenSuggestion is LocationSearchItem item)
        {
            ViewModel.UseSearchResultCommand.Execute(item);
            return;
        }

        ViewModel.SearchText = e.QueryText;
        if (ViewModel.SearchCommand.CanExecute(null))
        {
            ViewModel.SearchCommand.Execute(null);
        }
    }

    private void OnSavedLocationClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: SavedLocationItem item })
        {
            ViewModel.UseSavedLocationCommand.Execute(item);
        }
    }

    private void OnRemoveLocationClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: SavedLocationItem item })
        {
            ViewModel.RemoveSavedLocationCommand.Execute(item);
        }
    }

    private async void OnLocationSettingsClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var launched = await Launcher.LaunchUriAsync(
                new Uri("ms-settings:privacy-location"));
            if (!launched)
            {
                ViewModel.StatusMessage = T("无法打开 Windows 位置设置。",
                    "Windows location settings could not be opened.");
            }
        }
        catch (Exception)
        {
            ViewModel.StatusMessage = T("无法打开 Windows 位置设置。",
                "Windows location settings could not be opened.");
        }
    }

    private string T(string simplifiedChinese, string english) =>
        _languageService.Localize(simplifiedChinese, english);
}
