using Domain;

namespace Application;

public static class ScheduleWarningTargetAssembler
{
    public static LocationGroupedScheduleWarningTargets Assemble(IReadOnlyList<ScheduleWarningSource> items)
        => new(items
            .Select(ToLocatedTarget)
            .OfType<(LocationName Location, ScheduleWarningTarget Target)>()
            .GroupBy(pair => pair.Location)
            .ToDictionary(group => group.Key, group => new ScheduleWarningTargets(group.Select(pair => pair.Target))));

    // 場所と警告条件の両方がある予定だけを、非nullの型に移す。どちらかが無い予定は対象外としてnullを返す
    private static (LocationName Location, ScheduleWarningTarget Target)? ToLocatedTarget(ScheduleWarningSource item)
        => item is { Location: { } location, WarningConditions: { } conditions }
            ? (location, new ScheduleWarningTarget(item.Title, item.Period, DateWarningConditions.Create(item.Period, conditions)))
            : null;
}
