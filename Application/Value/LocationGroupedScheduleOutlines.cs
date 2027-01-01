using Domain;

namespace Application;

// 場所は常に、場所名の順に並ぶ
public sealed record LocationGroupedScheduleOutlines
{
    public IReadOnlyList<LocationScheduleOutlines> Groups { get; }

    public IReadOnlyDictionary<LocationName, IReadOnlySet<WarningJudgmentDate>> WarningDatesByLocation
        => Groups.ToDictionary(group => group.LocationName, group => group.Schedules.WarningDates);

    // 同じ場所が重複しないよう、Dictionaryで受け取る
    public LocationGroupedScheduleOutlines(IReadOnlyDictionary<LocationName, ScheduleOutlines> groups)
    {
        Groups = groups
            .Select(pair => new LocationScheduleOutlines(pair.Key, pair.Value))
            .OrderBy(group => group.LocationName.Value, StringComparer.Ordinal)
            .ToList();
    }
}
