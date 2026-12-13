using Domain;

namespace Application;

public sealed class GetLocationWeatherUseCase(
    IRegisteredLocationCoordinateQueryRepository registeredLocationCoordinateQueryRepository,
    ISingleCoordinateWeatherQueryRepository singleCoordinateWeatherQueryRepository)
{
    public async Task<IReadOnlyDictionary<DateOnly, WeatherCondition>> ExecuteAsync(
        LocationName location, IReadOnlySet<DateOnly> dates, CancellationToken cancellationToken = default)
        => (await registeredLocationCoordinateQueryRepository.GetRegisteredCoordinateAsync(location, cancellationToken)) switch
        {
            GeoCoordinate coordinate => await singleCoordinateWeatherQueryRepository.GetDailyForecastAsync(
                coordinate, dates, cancellationToken),
            RegisteredLocationCoordinateQueryNotFound => new Dictionary<DateOnly, WeatherCondition>(),
        };
}
