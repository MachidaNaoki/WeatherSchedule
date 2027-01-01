using Domain;

namespace Application;

public interface IGetSchedulesGroupedByLocationUseCase
{
    Task<GroupedSchedules> ExecuteAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default);
}

public sealed class GetSchedulesGroupedByLocationUseCase(
    IScheduleListQueryRepository scheduleListQueryRepository,
    IRegisteredLocationCoordinatesQueryRepository registeredLocationCoordinatesQueryRepository,
    IWeatherQueryRepository weatherQueryRepository) : IGetSchedulesGroupedByLocationUseCase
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
            ? await FetchWeathersAsync(locatedSchedules, registeredLocations, period, cancellationToken)
            : new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>();

        return ScheduleLocationGrouping.Group(noLocationSchedules, locatedSchedules, weathersByLocation);
    }

    private async Task<IReadOnlyDictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>> FetchWeathersAsync(
        LocationGroupedScheduleOutlines locatedSchedules,
        IReadOnlyDictionary<LocationName, GeoCoordinate> registeredLocations, ScheduleRetrievalPeriod period, CancellationToken cancellationToken)
    {
        var datesByLocation = LocationWeatherDatesResolver.Resolve(locatedSchedules.WarningDatesByLocation, period);
        var datesByCoordinate = CoordinateDatesResolver.ResolveByCoordinate(registeredLocations, datesByLocation);
        var weathersByCoordinate = await weatherQueryRepository.GetDailyForecastAsync(
            datesByCoordinate.ToDictionary(pair => pair.Key, pair => (IReadOnlySet<DateOnly>)pair.Value.ToHashSet()),
            cancellationToken);

        return LocationWeatherResolver.ResolveByLocation(registeredLocations, weathersByCoordinate);
    }
}
