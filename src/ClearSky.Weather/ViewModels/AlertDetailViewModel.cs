using System.Collections.ObjectModel;
using ClearSky.Weather.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace ClearSky.Weather.ViewModels;

public partial class AlertDetailViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string Headline { get; set; } = "天气预警";

    [ObservableProperty]
    public partial string SeverityAndType { get; set; } = string.Empty;

    [ObservableProperty]
    public partial SolidColorBrush AlertAccentBrush { get; set; } = new(
        Color.FromArgb(255, 112, 112, 112));

    [ObservableProperty]
    public partial string Sender { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string IssuedAt { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Validity { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Visibility ValidityVisibility { get; set; } = Visibility.Collapsed;

    [ObservableProperty]
    public partial string UpdateNotice { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Visibility UpdateNoticeVisibility { get; set; } = Visibility.Collapsed;

    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Criteria { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Visibility CriteriaVisibility { get; set; } = Visibility.Collapsed;

    [ObservableProperty]
    public partial string Instruction { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Visibility InstructionVisibility { get; set; } = Visibility.Collapsed;

    public ObservableCollection<WeatherAlertAttributionItem> Attributions { get; } = [];

    public void Load(WeatherAlertItem item)
    {
        var alert = item.Alert;
        Headline = alert.Headline;
        SeverityAndType = $"{HomeViewModel.GetAlertSeverityText(alert.Severity, item.Language)} · {alert.EventName}";
        AlertAccentBrush = item.ForegroundBrush;
        Sender = string.IsNullOrWhiteSpace(alert.SenderName)
            ? T(item, "官方预警信息", "Official alert information")
            : alert.SenderName;
        IssuedAt = $"{alert.IssuedAt:yyyy-MM-dd HH:mm}";
        Validity = BuildValidityText(alert, item.Language);
        ValidityVisibility = string.IsNullOrWhiteSpace(Validity)
            ? Visibility.Collapsed
            : Visibility.Visible;
        UpdateNotice = string.Equals(alert.MessageType, "update", StringComparison.OrdinalIgnoreCase)
            ? T(item, "此预警为更新信息。", "This alert is an update.")
            : string.Empty;
        UpdateNoticeVisibility = string.IsNullOrWhiteSpace(UpdateNotice)
            ? Visibility.Collapsed
            : Visibility.Visible;
        Description = alert.Description;
        Criteria = alert.Criteria ?? string.Empty;
        CriteriaVisibility = string.IsNullOrWhiteSpace(alert.Criteria)
            ? Visibility.Collapsed
            : Visibility.Visible;
        Instruction = alert.Instruction ?? string.Empty;
        InstructionVisibility = string.IsNullOrWhiteSpace(alert.Instruction)
            ? Visibility.Collapsed
            : Visibility.Visible;

        Attributions.Clear();
        for (var index = 0; index < item.Attributions.Count; index++)
        {
            var attribution = item.Attributions[index];
            var isLink = Uri.TryCreate(attribution, UriKind.Absolute, out var attributionUri);
            Attributions.Add(new WeatherAlertAttributionItem(
                isLink
                    ? T(item,
                        $"查看预警数据来源{(index == 0 ? string.Empty : $" {index + 1}")}",
                        $"View alert data source{(index == 0 ? string.Empty : $" {index + 1}")}")
                    : attribution,
                isLink ? attributionUri : null));
        }
    }

    private static string BuildValidityText(WeatherAlert alert, string language)
    {
        var startsAt = alert.OnsetAt ?? alert.EffectiveAt;
        return (startsAt, alert.ExpiresAt) switch
        {
            (not null, not null) => language == "zh"
                ? $"{startsAt:MM-dd HH:mm} 至 {alert.ExpiresAt:MM-dd HH:mm}"
                : $"{startsAt:MMM dd HH:mm} to {alert.ExpiresAt:MMM dd HH:mm}",
            (not null, null) => language == "zh"
                ? $"{startsAt:MM-dd HH:mm} 起生效"
                : $"Effective from {startsAt:MMM dd HH:mm}",
            (null, not null) => language == "zh"
                ? $"至 {alert.ExpiresAt:MM-dd HH:mm}"
                : $"Until {alert.ExpiresAt:MMM dd HH:mm}",
            _ => string.Empty,
        };
    }

    private static string T(
        WeatherAlertItem item,
        string simplifiedChinese,
        string english) => item.Language == "zh" ? simplifiedChinese : english;
}
