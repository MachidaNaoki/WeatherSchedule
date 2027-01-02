using System.Globalization;
using Application;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public sealed partial class ScheduleViewModel
{
    private static readonly CultureInfo JapaneseCulture = new("ja-JP");

    private readonly ScheduleId scheduleId;
    private readonly DateOnly startDate;
    private readonly DateOnly endDate;
    private readonly Func<ScheduleId, Task> onEditRequested;

    public ScheduleViewModel(ScheduleSummary schedule, ColumnHeaderViewModel columnHeaderViewModel, Func<ScheduleId, Task> onEditRequested)
    {
        Title = schedule.Title?.Value ?? "（タイトルなし）";
        HasWeatherWarning = schedule.WarningReason is not null;
        WarningTooltip = schedule.WarningReason is { } reason ? FormatWarningReason(reason) : null;
        ColumnHeader = columnHeaderViewModel;
        scheduleId = schedule.ScheduleId;
        startDate = schedule.Period.StartDate.Value;
        endDate = schedule.Period.LastDate;
        this.onEditRequested = onEditRequested;

        var displayStart = columnHeaderViewModel.FirstDay;
        var displayEnd = displayStart.AddDays(columnHeaderViewModel.DisplayDayCount - 1);

        var clampedStart = startDate < displayStart ? displayStart : startDate;
        var clampedEnd = endDate > displayEnd ? displayEnd : endDate;

        StartColumnIndex = clampedStart.DayNumber - displayStart.DayNumber;
        ColumnSpan = clampedEnd.DayNumber - clampedStart.DayNumber + 1;
    }

    public string Title { get; }

    public bool HasWeatherWarning { get; }

    public string? WarningTooltip { get; }

    public ColumnHeaderViewModel ColumnHeader { get; }

    public int StartColumnIndex { get; }

    public int ColumnSpan { get; }

    [RelayCommand]
    private Task EditRequested() => onEditRequested(scheduleId);

    private static string FormatWarningReason(WeatherWarningReason reason)
        => "警告の理由: " + string.Join(", ", reason.TriggeredWeathers
            .OrderBy(pair => pair.Key.Value)
            .Select(pair => $"{pair.Key.Value.ToString("M/d(ddd)", JapaneseCulture)} {ToName(pair.Value)}"));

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
