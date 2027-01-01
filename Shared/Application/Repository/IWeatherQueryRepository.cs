using Domain;

namespace Application;

public interface IWeatherQueryRepository
{
    Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>>> GetDailyForecastAsync(
        IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> datesByCoordinate, CancellationToken cancellationToken = default);
}
