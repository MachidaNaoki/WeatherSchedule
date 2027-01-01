using Domain;

namespace Application;

// 予定(Google Calendar)と座標(DB)は取得元が違い、まとめて取得できないため、順に取得して組み立てる
public sealed class WeatherWarningTargetQueryService(
    IScheduleWarningSourceQueryRepository scheduleWarningSourceQueryRepository,
    IRegisteredLocationCoordinatesQueryRepository registeredLocationCoordinatesQueryRepository) : IWeatherWarningTargetQueryService
{
    public async Task<WeatherWarningTargetSchedules> GetAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
    {
        var items = await scheduleWarningSourceQueryRepository.ListAsync(period, cancellationToken);
        var schedules = ScheduleWarningTargetAssembler.Assemble(items);

        var coordinates = schedules.Groups.Count > 0
            ? await registeredLocationCoordinatesQueryRepository.GetRegisteredCoordinatesAsync(schedules.Groups.Keys.ToHashSet(), cancellationToken)
            : new Dictionary<LocationName, GeoCoordinate>();

        return new WeatherWarningTargetSchedules(
            new WeatherWarningTargets(SelectGroups(schedules, coordinates.ContainsKey), coordinates),
            SelectGroups(schedules, location => !coordinates.ContainsKey(location)));
    }

    private static LocationGroupedScheduleWarningTargets SelectGroups(
        LocationGroupedScheduleWarningTargets schedules, Func<LocationName, bool> predicate)
        => new(schedules.Groups
            .Where(pair => predicate(pair.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value));
}
