using Domain;

namespace Application;

// 予定は常に、開始日、終日が先、開始時刻、Idの順に並ぶ
public sealed record ScheduleOutlines
{
    public IReadOnlyList<ScheduleOutline> Outlines { get; }

    public IReadOnlySet<WarningJudgmentDate> WarningDates => Outlines.SelectMany(schedule => schedule.WarningConditions?.WarningDates ?? Enumerable.Empty<WarningJudgmentDate>()).ToHashSet();

    public ScheduleOutlines(IEnumerable<ScheduleOutline> outlines)
    {
        Outlines = outlines
            .OrderBy(outline => outline.Period.StartDate.Value)
            .ThenBy(outline => outline.Period.TimeRange.IsAllDay ? 0 : 1)
            .ThenBy(outline => outline.Period.TimeRange.StartTime)
            .ThenBy(outline => outline.ScheduleId.Value, StringComparer.Ordinal)
            .ToList();
    }
}
