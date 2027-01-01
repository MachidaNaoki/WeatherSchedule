using Domain;

namespace Application;

public sealed record ScheduleWarningTargets
{
    public IReadOnlyCollection<ScheduleWarningTarget> Targets { get; }

    public IReadOnlySet<WarningJudgmentDate> WarningDates => Targets.SelectMany(target => target.WarningConditions.WarningDates).ToHashSet();

    public ScheduleWarningTargets(IEnumerable<ScheduleWarningTarget> targets)
    {
        Targets = targets.ToList();
    }
}
