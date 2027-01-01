using Domain;

namespace Application;

public sealed record LocationGroupedScheduleWarningTargets
{
    public IReadOnlyDictionary<LocationName, ScheduleWarningTargets> Groups { get; }

    public IReadOnlyDictionary<LocationName, IReadOnlySet<WarningJudgmentDate>> WarningDatesByLocation
        => Groups.ToDictionary(pair => pair.Key, pair => pair.Value.WarningDates);

    public LocationGroupedScheduleWarningTargets(IReadOnlyDictionary<LocationName, ScheduleWarningTargets> groups)
    {
        Groups = new Dictionary<LocationName, ScheduleWarningTargets>(groups);
    }
}
