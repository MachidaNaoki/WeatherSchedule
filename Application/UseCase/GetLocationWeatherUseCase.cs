using Domain;

namespace Application;

public sealed class GetLocationWeatherUseCase(
    IRegisteredLocationCoordinateQueryRepository registeredLocationCoordinateQueryRepository,
    ISingleCoordinateWeatherQueryRepository singleCoordinateWeatherQueryRepository)
{
    public async Task<IReadOnlyDictionary<DateOnly, WeatherCondition>> ExecuteAsync(
        LocationName location, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
        => (await registeredLocationCoordinateQueryRepository.GetRegisteredCoordinateAsync(location, cancellationToken)) switch
        {
            GeoCoordinate coordinate => await singleCoordinateWeatherQueryRepository.GetDailyForecastAsync(
                coordinate, startDate, endDate, cancellationToken),
            RegisteredLocationCoordinateQueryNotFound => new Dictionary<DateOnly, WeatherCondition>(),
        };
}
