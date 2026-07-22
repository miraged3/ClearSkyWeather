using System.Runtime.InteropServices;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Persistence;
using ClearSky.Weather.Services;
using Microsoft.Extensions.DependencyInjection;
using Windows.ApplicationModel.Background;

namespace ClearSky.Weather;

[ComVisible(true)]
[ClassInterface(ClassInterfaceType.None)]
[Guid(TaskClassId)]
[ComSourceInterfaces(typeof(IBackgroundTask))]
public sealed partial class WeatherAlertBackgroundTask : IBackgroundTask
{
    public const string TaskClassId = "2E1BCB66-EAB6-4E3D-845F-260EF64A4B10";
    public const string ServerArgument = "-RegisterForWeatherAlertTaskServer";
    public const string RegistrationName = "ClearSky.Weather.AlertCheck.v1";
    [MTAThread]
    public void Run(IBackgroundTaskInstance taskInstance)
    {
        var deferral = taskInstance.GetDeferral();
        var cancellationTokenSource = new CancellationTokenSource();
        taskInstance.Canceled += (_, _) => cancellationTokenSource.Cancel();
        _ = RunAsync(deferral, cancellationTokenSource);
    }

    private static async Task RunAsync(
        BackgroundTaskDeferral deferral,
        CancellationTokenSource cancellationTokenSource)
    {
        var cancellationToken = cancellationTokenSource.Token;
        try
        {
            using var host = WeatherAppHost.Create();
            await host.StartAsync(cancellationToken);
            await host.Services.GetRequiredService<WeatherDatabase>()
                .InitializeAsync(cancellationToken);
            var result = await host.Services.GetRequiredService<IWeatherAlertMonitor>()
                .CheckDefaultLocationAsync(cancellationToken);
            if (result is not null)
            {
                await host.Services.GetRequiredService<IWeatherAlertNotificationService>()
                    .ShowNewAlertsAsync(
                        result.ProviderId,
                        result.WeatherAlerts,
                        cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            // Background checks fail quietly and will be retried by Windows later.
        }
        finally
        {
            cancellationTokenSource.Dispose();
            try
            {
                deferral.Complete();
            }
            catch (COMException)
            {
                // Windows may already have canceled and released the task instance.
            }
            finally
            {
                Program.SignalBackgroundTaskServerExit();
            }
        }
    }
}
