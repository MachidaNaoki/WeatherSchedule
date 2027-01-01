using Domain;

namespace Application;

// 予定(Google Calendar)と座標(DB)は取得元が違い、まとめて取得できないため、順に取得して組み立てる
public sealed class LocationGroupedScheduleQueryService(
    IScheduleListQueryRepository scheduleListQueryRepository,
    IRegisteredLocationCoordinatesQueryRepository registeredLocationCoordinatesQueryRepository) : ILocationGroupedScheduleQueryService
{
    public async Task<LocationGroupedSchedules> GetAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
    {
        var items = await scheduleListQueryRepository.ListAsync(period, cancellationToken);
        var (noLocationSchedules, locatedSchedules) = ScheduleOutlineAssembler.Assemble(items);

        var coordinates = locatedSchedules.Groups.Count > 0
            ? await registeredLocationCoordinatesQueryRepository.GetRegisteredCoordinatesAsync(locatedSchedules.Groups.Select(group => group.LocationName).ToHashSet(), cancellationToken)
            : new Dictionary<LocationName, GeoCoordinate>();

        return new LocationGroupedSchedules(
            noLocationSchedules,
            SelectGroups(locatedSchedules, location => !coordinates.ContainsKey(location)),
            new RegisteredLocationScheduleOutlines(SelectGroups(locatedSchedules, coordinates.ContainsKey), coordinates));
    }

    private static LocationGroupedScheduleOutlines SelectGroups(
        LocationGroupedScheduleOutlines schedules, Func<LocationName, bool> predicate)
        => new(schedules.Groups
            .Where(group => predicate(group.LocationName))
            .ToDictionary(group => group.LocationName, group => group.Schedules));
}
