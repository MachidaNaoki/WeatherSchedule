using Domain;

namespace Application;

public sealed record LocationGroupedScheduleOutlines
{
    public IReadOnlyDictionary<LocationName, ScheduleOutlines> Groups { get; }

    public IReadOnlyDictionary<LocationName, IReadOnlySet<WarningJudgmentDate>> WarningDatesByLocation
        => Groups.ToDictionary(pair => pair.Key, pair => pair.Value.WarningDates);

    public LocationGroupedScheduleOutlines(IReadOnlyDictionary<LocationName, ScheduleOutlines> groups)
    {
        Groups = new Dictionary<LocationName, ScheduleOutlines>(groups);
    }
}
