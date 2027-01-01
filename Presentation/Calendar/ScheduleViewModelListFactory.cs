using Application;
using Domain;

namespace Presentation;

internal static class ScheduleViewModelListFactory
{
    public static IReadOnlyList<ScheduleViewModel> Create(IReadOnlyList<ScheduleSummary> schedules, ColumnHeaderViewModel columnHeaderViewModel, Func<ScheduleId, Task> onEditRequested)
    {
        return schedules
            .Select(schedule => new ScheduleViewModel(schedule, columnHeaderViewModel, onEditRequested))
            .ToList();
    }
}
