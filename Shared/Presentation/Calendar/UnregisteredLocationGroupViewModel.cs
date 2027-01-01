using Application;
using Domain;

namespace Presentation;

public sealed class UnregisteredLocationGroupViewModel
{
    public UnregisteredLocationGroupViewModel(UnregisteredLocationSchedules group, ColumnHeaderViewModel columnHeaderViewModel, Func<ScheduleId, Task> onEditRequested)
    {
        LocationName = group.LocationName?.Value ?? string.Empty;
        ColumnHeader = columnHeaderViewModel;
        Schedules = ScheduleViewModelListFactory.Create(group.Schedules, columnHeaderViewModel, onEditRequested);
    }

    public string LocationName { get; }

    public ColumnHeaderViewModel ColumnHeader { get; }

    public IReadOnlyList<ScheduleViewModel> Schedules { get; }
}
