using Application;
using Domain;

namespace Presentation;

public sealed class RegisteredLocationGroupViewModel
{
    public RegisteredLocationGroupViewModel(RegisteredLocationWeatherSchedules group, ColumnHeaderViewModel columnHeaderViewModel, Func<ScheduleId, Task> onEditRequested)
    {
        LocationName = group.LocationName.Value;
        ColumnHeader = columnHeaderViewModel;
        Schedules = ScheduleViewModelListFactory.Create(group.Schedules, columnHeaderViewModel, onEditRequested);
        Weathers = columnHeaderViewModel.Dates
            .Select(date => group.Weathers.TryGetValue(date, out var weather) ? (WeatherCondition?)weather : null)
            .ToList();
    }

    public string LocationName { get; }

    public ColumnHeaderViewModel ColumnHeader { get; }

    public IReadOnlyList<ScheduleViewModel> Schedules { get; }

    public IReadOnlyList<WeatherCondition?> Weathers { get; }
}
