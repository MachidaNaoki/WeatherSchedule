using System.Globalization;
using Application;
using Domain;

namespace Infrastructure;

public static class WeatherWarningToastContentFormatter
{
    private static readonly CultureInfo JapaneseCulture = new("ja-JP");

    public static WeatherWarningToastContent Format(WeatherWarningNotification notification)
        => new(
            $"天気警告: {notification.Title?.Value ?? "(タイトルなし)"}",
            $"{FormatPeriod(notification.Period)} {notification.Location.Value}",
            FormatReason(notification.Reason));

    // 合致した日をすべて並べるとトーストの途中で切れるため、最も早い日だけを代表として出し、残りは日数で示す
    private static string FormatReason(WeatherWarningReason reason)
    {
        var earliest = reason.TriggeredWeathers.MinBy(pair => pair.Key.Value);
        var remainingDays = reason.TriggeredWeathers.Count - 1;
        var remaining = remainingDays > 0 ? $" ほか{remainingDays}日" : "";
        return $"警告の理由: {FormatDate(earliest.Key.Value)} {ToName(earliest.Value)}{remaining}";
    }

    private static string FormatPeriod(SchedulePeriod period)
    {
        var startDate = period.StartDate.Value;
        var isSingleDay = startDate == period.EndDate;
        var timeRange = period.TimeRange;
        if (timeRange.StartTime is not { } startTime || timeRange.EndTime is not { } endTime)
        {
            // 終日の予定の終了日は、最終日を含む
            return isSingleDay
                ? $"{FormatDate(startDate)} 終日"
                : $"{FormatDate(startDate)}〜{FormatDate(period.EndDate)}";
        }

        return isSingleDay
            ? $"{FormatDate(startDate)} {FormatTime(startTime)}〜{FormatTime(endTime)}"
            : $"{FormatDate(startDate)} {FormatTime(startTime)}〜{FormatDate(period.EndDate)} {FormatTime(endTime)}";
    }

    private static string FormatDate(DateOnly date) => date.ToString("M/d(ddd)", JapaneseCulture);

    private static string FormatTime(TimeOnly time) => time.ToString("H:mm", JapaneseCulture);

    private static string ToName(WeatherCondition weather) => weather switch
    {
        WeatherCondition.Clear => "晴れ",
        WeatherCondition.PartlyCloudy => "晴れ時々曇り",
        WeatherCondition.Cloudy => "曇り",
        WeatherCondition.Fog => "霧",
        WeatherCondition.Rain => "雨",
        WeatherCondition.Snow => "雪",
        WeatherCondition.Thunderstorm => "雷雨",
    };
}
