using Domain;

namespace Application;

public sealed record LocationGroupedScheduleOutlines
{
    public IReadOnlyDictionary<LocationName, ScheduleOutlines> Groups { get; }

    public LocationGroupedScheduleOutlines(IReadOnlyDictionary<LocationName, ScheduleOutlines> groups)
    {
        Groups = new Dictionary<LocationName, ScheduleOutlines>(groups);
    }
}
