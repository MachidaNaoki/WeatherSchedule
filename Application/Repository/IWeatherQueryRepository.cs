using Domain;

namespace Application;

public interface IWeatherQueryRepository
{
    Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>>> GetDailyForecastAsync(
        IReadOnlySet<GeoCoordinate> coordinates, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);
}
