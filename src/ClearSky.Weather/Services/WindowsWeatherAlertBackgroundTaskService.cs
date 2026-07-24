using Windows.ApplicationModel.Background;
using ClearSky.Weather.Core.Localization;

namespace ClearSky.Weather.Services;

public sealed class WindowsWeatherAlertBackgroundTaskService(IAppLanguageService languageService)
    : IWeatherAlertBackgroundTaskService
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
                return T("设置已保存，但 Windows 当前不允许在后台检查预警。",
                    "Settings were saved, but Windows does not currently allow background alert checks.");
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
            return T("设置已保存，但 Windows 当前不允许在后台检查预警。",
                "Settings were saved, but Windows does not currently allow background alert checks.");
        }
        catch (Exception)
        {
            return T("设置已保存，但后台预警检查暂时无法启用。",
                "Settings were saved, but background alert checks could not be enabled.");
        }
    }

    private string T(string simplifiedChinese, string english) =>
        languageService.Localize(simplifiedChinese, english);
}
