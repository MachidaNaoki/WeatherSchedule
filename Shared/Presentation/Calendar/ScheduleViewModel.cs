using Application;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public sealed partial class ScheduleViewModel
{
    private readonly ScheduleId scheduleId;
    private readonly DateOnly startDate;
    private readonly DateOnly endDate;
    private readonly Func<ScheduleId, Task> onEditRequested;

    public ScheduleViewModel(ScheduleSummary schedule, ColumnHeaderViewModel columnHeaderViewModel, Func<ScheduleId, Task> onEditRequested)
    {
        Title = schedule.Title?.Value ?? "（タイトルなし）";
        HasWeatherWarning = schedule.HasWeatherWarning;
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

    public ColumnHeaderViewModel ColumnHeader { get; }

    public int StartColumnIndex { get; }

    public int ColumnSpan { get; }

    [RelayCommand]
    private Task EditRequested() => onEditRequested(scheduleId);
}
