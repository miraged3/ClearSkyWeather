using Windows.ApplicationModel.Background;

namespace ClearSky.Weather.Services;

public sealed class WindowsWeatherAlertBackgroundTaskService : IWeatherAlertBackgroundTaskService
{
    public async Task<string> SynchronizeAsync(
        bool enabled,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var existing = BackgroundTaskRegistration.AllTasks.Values
            .Where(task => string.Equals(
                task.Name,
                WeatherAlertBackgroundTask.RegistrationName,
                StringComparison.Ordinal))
            .ToArray();

        if (!enabled)
        {
            foreach (var task in existing)
            {
                task.Unregister(cancelTask: true);
            }

            return string.Empty;
        }

        if (existing.Length > 0)
        {
            return string.Empty;
        }

        try
        {
            var access = await BackgroundExecutionManager.RequestAccessAsync();
            cancellationToken.ThrowIfCancellationRequested();
            if (access is BackgroundAccessStatus.DeniedBySystemPolicy or
                BackgroundAccessStatus.DeniedByUser)
            {
                return "设置已保存，但 Windows 当前不允许在后台检查预警。";
            }

            var builder = new Microsoft.Windows.ApplicationModel.Background.BackgroundTaskBuilder
            {
                Name = WeatherAlertBackgroundTask.RegistrationName,
            };
            builder.SetTrigger(new TimeTrigger(30, oneShot: false));
            builder.AddCondition(new SystemCondition(SystemConditionType.InternetAvailable));
            builder.SetTaskEntryPointClsid(typeof(WeatherAlertBackgroundTask).GUID);
            builder.Register();
            return string.Empty;
        }
        catch (UnauthorizedAccessException)
        {
            return "设置已保存，但 Windows 当前不允许在后台检查预警。";
        }
        catch (Exception)
        {
            return "设置已保存，但后台预警检查暂时无法启用。";
        }
    }
}
