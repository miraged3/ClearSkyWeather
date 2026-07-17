using ClearSky.Weather.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ClearSky.Weather.Views;

public sealed partial class CitiesPage : Page
{
    private int _searchRequestVersion;

    public CitiesPage()
    {
        ViewModel = App.Services.GetRequiredService<CitiesViewModel>();
        ViewModel.CurrentLocationChanged += OnCurrentLocationChanged;
        InitializeComponent();
        Loaded += OnLoaded;
    }

    public CitiesViewModel ViewModel { get; }

    private void OnCurrentLocationChanged(object? sender, EventArgs e)
    {
        Frame.Navigate(typeof(HomePage));
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await ViewModel.LoadAsync();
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

    private void OnSavedLocationClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is SavedLocationItem item)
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
}
