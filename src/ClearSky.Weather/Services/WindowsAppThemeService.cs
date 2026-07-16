using Microsoft.UI.Xaml;

namespace ClearSky.Weather.Services;

public sealed class WindowsAppThemeService : IAppThemeService
{
    public void Apply(AppThemePreference preference)
    {
        if (App.Current is App app)
        {
            app.ApplyTheme(preference);
        }
    }
}
