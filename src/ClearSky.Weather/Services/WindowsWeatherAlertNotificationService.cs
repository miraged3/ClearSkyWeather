using System.Runtime.InteropServices;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Core.Localization;
using ClearSky.Weather.Infrastructure.Providers;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace ClearSky.Weather.Services;

public sealed class WindowsWeatherAlertNotificationService(
    IWeatherProviderSettingsService settingsService,
    IWeatherAlertNotificationStore notificationStore,
    IAppLanguageService languageService) : IWeatherAlertNotificationService
{
    public string AvailabilityMessage
    {
        get
        {
            try
            {
                var manager = AppNotificationManager.Default;
                if (!AppNotificationManager.IsSupported())
                {
                    return T("此设备暂不支持天气预警通知。",
                        "This device does not support weather alert notifications.");
                }

                return manager.Setting switch
                {
                    AppNotificationSetting.Enabled => string.Empty,
                    AppNotificationSetting.DisabledForApplication =>
                        T("Windows 已关闭此应用的通知，请在系统设置中开启。",
                            "Notifications for this app are disabled in Windows Settings."),
                    AppNotificationSetting.DisabledForUser =>
                        T("Windows 当前已关闭通知，请在系统设置中开启。",
                            "Notifications are disabled in Windows Settings."),
                    AppNotificationSetting.DisabledByGroupPolicy =>
                        T("通知已由设备管理设置关闭。",
                            "Notifications are disabled by device management."),
                    AppNotificationSetting.DisabledByManifest =>
                        T("当前安装版本无法发送通知。",
                            "This installation cannot send notifications."),
                    _ => T("此设备暂不支持天气预警通知。",
                        "This device does not support weather alert notifications."),
                };
            }
            catch (COMException)
            {
                return T("此设备暂不支持天气预警通知。",
                    "This device does not support weather alert notifications.");
            }
        }
    }

    public async Task ShowNewAlertsAsync(
        string providerId,
        WeatherAlertSet? weatherAlerts,
        CancellationToken cancellationToken = default)
    {
        if (weatherAlerts is null ||
            !settingsService.Load().WeatherAlertNotificationsEnabled ||
            !string.IsNullOrEmpty(AvailabilityMessage))
        {
            return;
        }

        var now = DateTimeOffset.Now;
        foreach (var alert in weatherAlerts.Alerts ?? [])
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (alert.ExpiresAt is not null && alert.ExpiresAt <= now)
            {
                continue;
            }

            if (!await notificationStore.TryMarkNotifiedAsync(
                    providerId, alert.Id, alert.IssuedAt, cancellationToken))
            {
                continue;
            }

            try
            {
                var notification = new AppNotificationBuilder()
                    .AddArgument("action", "weatherAlert")
                    .AddArgument("providerId", providerId)
                    .AddArgument("alertId", alert.Id)
                    .AddText(alert.Headline)
                    .AddText(BuildSummary(alert))
                    .AddText(Truncate(alert.Description, 160))
                    .BuildNotification();
                var maximumExpiration = now.AddDays(3);
                notification.Expiration = alert.ExpiresAt is not null && alert.ExpiresAt < maximumExpiration
                    ? alert.ExpiresAt.Value
                    : maximumExpiration;
                AppNotificationManager.Default.Show(notification);
            }
            catch (COMException)
            {
                // The in-app alert remains available when Windows cannot display a notification.
            }
        }
    }

    private string BuildSummary(WeatherAlert alert)
    {
        var severity = alert.Severity switch
        {
            WeatherAlertSeverity.Minor => T("一般预警", "Minor alert"),
            WeatherAlertSeverity.Moderate => T("较重预警", "Moderate alert"),
            WeatherAlertSeverity.Severe => T("严重预警", "Severe alert"),
            WeatherAlertSeverity.Extreme => T("特别严重预警", "Extreme alert"),
            _ => T("天气预警", "Weather alert"),
        };
        return string.IsNullOrWhiteSpace(alert.SenderName)
            ? $"{severity} · {alert.EventName}"
            : $"{severity} · {alert.EventName} · {alert.SenderName}";
    }

    private static string Truncate(string value, int maximumLength) =>
        value.Length <= maximumLength ? value : $"{value[..(maximumLength - 1)]}…";

    private string T(string simplifiedChinese, string english) =>
        languageService.Localize(simplifiedChinese, english);
}
