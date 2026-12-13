using Domain;

namespace Application;

public interface ISingleCoordinateWeatherQueryRepository
{
    Task<IReadOnlyDictionary<DateOnly, WeatherCondition>> GetDailyForecastAsync(
        GeoCoordinate coordinate, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);
}
