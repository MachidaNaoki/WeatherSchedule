using Domain;

namespace Application;

public interface ISingleCoordinateWeatherQueryRepository
{
    Task<IReadOnlyDictionary<DateOnly, WeatherCondition>> GetDailyForecastAsync(
        GeoCoordinate coordinate, IReadOnlySet<DateOnly> dates, CancellationToken cancellationToken = default);
}
