using Domain;

namespace Infrastructure;

public interface IOpenMeteoArchiveWeatherApi
{
    Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>> GetDailyForecastAsync(
        IReadOnlySet<GeoCoordinate> coordinates, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);
}
