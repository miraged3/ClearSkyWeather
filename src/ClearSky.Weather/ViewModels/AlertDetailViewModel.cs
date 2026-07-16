using System.Collections.ObjectModel;
using ClearSky.Weather.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;

namespace ClearSky.Weather.ViewModels;

public partial class AlertDetailViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string Headline { get; set; } = "天气预警";

    [ObservableProperty]
    public partial string SeverityAndType { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Sender { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string IssuedAt { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Validity { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UpdateNotice { get; set; } = string.Empty;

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
        SeverityAndType = $"{HomeViewModel.GetAlertSeverityText(alert.Severity)} · {alert.EventName}";
        Sender = string.IsNullOrWhiteSpace(alert.SenderName) ? "官方预警信息" : alert.SenderName;
        IssuedAt = $"发布时间：{alert.IssuedAt:yyyy-MM-dd HH:mm}";
        Validity = BuildValidityText(alert);
        UpdateNotice = string.Equals(alert.MessageType, "update", StringComparison.OrdinalIgnoreCase)
            ? "此预警为更新信息。"
            : string.Empty;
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
                isLink ? $"查看预警数据来源{(index == 0 ? string.Empty : $" {index + 1}")}" : attribution,
                isLink ? attributionUri : null));
        }
    }

    private static string BuildValidityText(WeatherAlert alert)
    {
        var startsAt = alert.OnsetAt ?? alert.EffectiveAt;
        return (startsAt, alert.ExpiresAt) switch
        {
            (not null, not null) => $"有效时间：{startsAt:MM-dd HH:mm} 至 {alert.ExpiresAt:MM-dd HH:mm}",
            (not null, null) => $"生效时间：{startsAt:MM-dd HH:mm}",
            (null, not null) => $"失效时间：{alert.ExpiresAt:MM-dd HH:mm}",
            _ => string.Empty,
        };
    }
}
