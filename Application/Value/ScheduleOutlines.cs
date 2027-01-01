using Domain;

namespace Application;

public sealed record ScheduleOutlines
{
    public IReadOnlyCollection<ScheduleOutline> Outlines { get; }

    public IReadOnlySet<WarningJudgmentDate> WarningDates => Outlines.SelectMany(schedule => schedule.WarningConditions?.WarningDates ?? Enumerable.Empty<WarningJudgmentDate>()).ToHashSet();

    public ScheduleOutlines(IEnumerable<ScheduleOutline> outlines)
    {
        Outlines = outlines.ToList();
    }
}
