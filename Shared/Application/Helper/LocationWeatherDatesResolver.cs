using Domain;

namespace Application;

public static class LocationWeatherDatesResolver
{
    public static IReadOnlyDictionary<LocationName, IReadOnlySet<DateOnly>> Resolve(
        IReadOnlyDictionary<LocationName, IReadOnlySet<WarningJudgmentDate>> warningDatesByLocation,
        ScheduleRetrievalPeriod period)
        => warningDatesByLocation.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlySet<DateOnly>)period.Dates.Concat(pair.Value.Select(date => date.Value)).ToHashSet());
}
