using Domain;

namespace Application;

public interface IGetLocationWeatherUseCase
{
    Task<IReadOnlyDictionary<DateOnly, WeatherCondition>> ExecuteAsync(
        LocationName location, IReadOnlySet<DateOnly> dates, CancellationToken cancellationToken = default);
}

public sealed class GetLocationWeatherUseCase(
    IRegisteredLocationCoordinateQueryRepository registeredLocationCoordinateQueryRepository,
    ISingleCoordinateWeatherQueryRepository singleCoordinateWeatherQueryRepository) : IGetLocationWeatherUseCase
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
