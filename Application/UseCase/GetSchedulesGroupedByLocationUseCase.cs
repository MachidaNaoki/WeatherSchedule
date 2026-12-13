using Domain;

namespace Application;

public sealed class GetSchedulesGroupedByLocationUseCase(
    IScheduleListQueryRepository scheduleListQueryRepository,
    IRegisteredLocationCoordinatesQueryRepository registeredLocationCoordinatesQueryRepository,
    IWeatherQueryRepository weatherQueryRepository)
{
    public async Task<GroupedSchedules> ExecuteAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
    {
        var items = await scheduleListQueryRepository.ListAsync(period, cancellationToken);
        var (noLocationSchedules, locatedSchedules) = ScheduleOutlineAssembler.Assemble(items);

        var locationNames = locatedSchedules.Groups.Keys.ToHashSet();
        var registeredLocations = locationNames.Count > 0
            ? await registeredLocationCoordinatesQueryRepository.GetRegisteredCoordinatesAsync(locationNames, cancellationToken)
            : new Dictionary<LocationName, GeoCoordinate>();
        var weathersByLocation = registeredLocations.Count > 0
            ? await FetchWeathersAsync(registeredLocations, period, cancellationToken)
            : new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>();

        return ScheduleLocationGrouping.Group(noLocationSchedules, locatedSchedules, weathersByLocation);
    }

    private async Task<IReadOnlyDictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>> FetchWeathersAsync(
        IReadOnlyDictionary<LocationName, GeoCoordinate> registeredLocations, ScheduleRetrievalPeriod period, CancellationToken cancellationToken)
    {
        var coordinates = registeredLocations.Values.ToHashSet();
        var weathersByCoordinate = await weatherQueryRepository.GetDailyForecastAsync(coordinates, period.StartDate, period.LastDate, cancellationToken);

        return LocationWeatherResolver.ResolveByLocation(registeredLocations, weathersByCoordinate);
    }
}
