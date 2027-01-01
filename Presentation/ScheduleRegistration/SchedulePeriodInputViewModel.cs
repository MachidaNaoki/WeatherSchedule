using System.Runtime.CompilerServices;
using Application;
using CommunityToolkit.Mvvm.ComponentModel;
using Domain;

namespace Presentation;

public partial class SchedulePeriodInputViewModel : ObservableObject
{
    private DateOnly startDate;
    private DateOnly endDate;
    private int startHour;
    private int startMinute;
    private int endHour;
    private int endMinute;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TimeVisible))]
    private bool isAllDay;

    public SchedulePeriodInputViewModel(SchedulePeriod period)
    {
        var startTime = period.TimeRange.StartTime ?? TimeOnly.MinValue;
        var endTime = period.TimeRange.EndTime ?? TimeOnly.MinValue;

        startDate = period.StartDate.Value;
        startHour = startTime.Hour;
        startMinute = startTime.Minute;
        endDate = period.EndDate;
        endHour = endTime.Hour;
        endMinute = endTime.Minute;
        isAllDay = period.TimeRange.IsAllDay;
    }

    public event EventHandler? Changed;

    public static SchedulePeriodInputViewModel CreateDefault(DateTime now)
    {
        var (start, end) = ScheduleDefaultTimeRangeCalculator.CalculateDefaultRange(now);
        return new SchedulePeriodInputViewModel(new SchedulePeriod(
            new ScheduleStartDate(DateOnly.FromDateTime(start)),
            DateOnly.FromDateTime(end),
            ScheduleTimeRange.Create(TimeOnly.FromDateTime(start), TimeOnly.FromDateTime(end))));
    }

    public bool TimeVisible => !IsAllDay;

    public IReadOnlyList<int> HourOptions { get; } = Enumerable.Range(0, 24).ToList();

    public IReadOnlyList<int> MinuteOptions { get; } = Enumerable.Range(0, 60).ToList();

    public DateOnly StartDate
    {
        get => startDate;
        set => SetAndNotifyChanged(ref startDate, value);
    }

    public int StartHour
    {
        get => startHour;
        set => SetAndNotifyChanged(ref startHour, value);
    }

    public int StartMinute
    {
        get => startMinute;
        set => SetAndNotifyChanged(ref startMinute, value);
    }

    public DateOnly EndDate
    {
        get => endDate;
        set => SetAndNotifyChanged(ref endDate, value);
    }

    public int EndHour
    {
        get => endHour;
        set => SetAndNotifyChanged(ref endHour, value);
    }

    public int EndMinute
    {
        get => endMinute;
        set => SetAndNotifyChanged(ref endMinute, value);
    }

    public SchedulePeriodResult BuildPeriod()
    {
        var timeRange = IsAllDay
            ? ScheduleTimeRange.CreateAllDay()
            : ScheduleTimeRange.Create(new TimeOnly(startHour, startMinute), new TimeOnly(endHour, endMinute));
        return SchedulePeriod.Create(new ScheduleStartDate(startDate), endDate, timeRange);
    }


    partial void OnIsAllDayChanged(bool value) => Changed?.Invoke(this, EventArgs.Empty);

    private void SetAndNotifyChanged<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (SetProperty(ref field, value, propertyName))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
