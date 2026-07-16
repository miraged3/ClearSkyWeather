using Microsoft.UI.Xaml;

namespace ClearSky.Weather.Services;

public interface IWindowPlacementService
{
    void Attach(Window window);
}
