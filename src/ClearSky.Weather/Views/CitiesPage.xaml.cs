using ClearSky.Weather.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace ClearSky.Weather.Views;

public sealed partial class CitiesPage : Page
{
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

    private void OnSearchBoxKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter && ViewModel.SearchCommand.CanExecute(null))
        {
            ViewModel.SearchCommand.Execute(null);
        }
    }

    private void OnSearchResultClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is LocationSearchItem item)
        {
            ViewModel.UseSearchResultCommand.Execute(item);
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
