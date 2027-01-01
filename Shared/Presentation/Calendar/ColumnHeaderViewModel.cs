using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Presentation;

public partial class ColumnHeaderViewModel(TimeProvider timeProvider) : ObservableObject
{
    public int DisplayDayCount { get; } = 7;

    public ColumnWidthViewModel RowHeaderWidthBoundary { get; } = new() { Width = 100 };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Dates))]
    [NotifyPropertyChangedFor(nameof(DateLabels))]
    private DateOnly firstDay;

    public IReadOnlyList<DateOnly> Dates => Enumerable.Range(0, DisplayDayCount)
        .Select(offset => FirstDay.AddDays(offset))
        .ToList();

    private static readonly CultureInfo JapaneseCulture = new("ja-JP");

    public IReadOnlyList<string> DateLabels => Dates
        .Select(date => date.ToString("M/d(ddd)", JapaneseCulture))
        .ToList();

    [RelayCommand]
    private void MoveToPreviousWeek() => FirstDay = FirstDay.AddDays(-7);

    [RelayCommand]
    private void MoveToPreviousDay() => FirstDay = FirstDay.AddDays(-1);

    [RelayCommand]
    private void MoveToToday() => FirstDay = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

    [RelayCommand]
    private void MoveToNextDay() => FirstDay = FirstDay.AddDays(1);

    [RelayCommand]
    private void MoveToNextWeek() => FirstDay = FirstDay.AddDays(7);
}
