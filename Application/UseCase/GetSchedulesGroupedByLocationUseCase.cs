using Domain;

namespace Application;

public interface IGetSchedulesGroupedByLocationUseCase
{
    Task<GroupedSchedules> ExecuteAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default);
}

public sealed class GetSchedulesGroupedByLocationUseCase(
    ILocationGroupedScheduleQueryService locationGroupedScheduleQueryService,
    IWeatherQueryRepository weatherQueryRepository) : IGetSchedulesGroupedByLocationUseCase
{
    public async Task<GroupedSchedules> ExecuteAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
    {
        var schedules = await locationGroupedScheduleQueryService.GetAsync(period, cancellationToken);
        var weathersByLocation = schedules.Registered.Coordinates.Count > 0
            ? await FetchWeathersAsync(schedules.Registered, period, cancellationToken)
            : new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>();

        return ScheduleLocationGrouping.Group(schedules, weathersByLocation);
    }

    private async Task<IReadOnlyDictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>> FetchWeathersAsync(
        RegisteredLocationScheduleOutlines registered, ScheduleRetrievalPeriod period, CancellationToken cancellationToken)
    {
        var datesByLocation = LocationWeatherDatesResolver.Resolve(registered.Schedules.WarningDatesByLocation, period);
        var datesByCoordinate = CoordinateDatesResolver.ResolveByCoordinate(registered.Coordinates, datesByLocation);
        var weathersByCoordinate = await weatherQueryRepository.GetDailyForecastAsync(
            datesByCoordinate.ToDictionary(pair => pair.Key, pair => (IReadOnlySet<DateOnly>)pair.Value.ToHashSet()),
            cancellationToken);

        return LocationWeatherResolver.ResolveByLocation(registered.Coordinates, weathersByCoordinate);
    }
}
