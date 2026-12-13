using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class CachingOpenMeteoWeatherApiClient(
    OpenMeteoWeatherApiClient innerApiClient, WeatherScheduleDbContext dbContext, TimeProvider timeProvider)
    : IOpenMeteoForecastWeatherApi, IOpenMeteoArchiveWeatherApi
{
    // Open-Meteoの予報モデルの更新間隔(概ね1時間おき)に合わせた有効期間
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

    async Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>> IOpenMeteoForecastWeatherApi.GetDailyForecastAsync(
        IReadOnlySet<GeoCoordinate> coordinates, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
        => await GetAsync(coordinates, startDate, endDate, isPermanent: false,
            missing => ((IOpenMeteoForecastWeatherApi)innerApiClient).GetDailyForecastAsync(missing, startDate, endDate, cancellationToken),
            cancellationToken);

    async Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>> IOpenMeteoArchiveWeatherApi.GetDailyForecastAsync(
        IReadOnlySet<GeoCoordinate> coordinates, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
        // archiveは過去の観測に基づく確定値であり今後変わらないため、永続キャッシュとして保存する
        => await GetAsync(coordinates, startDate, endDate, isPermanent: true,
            missing => ((IOpenMeteoArchiveWeatherApi)innerApiClient).GetDailyForecastAsync(missing, startDate, endDate, cancellationToken),
            cancellationToken);

    private async Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>> GetAsync(
        IReadOnlySet<GeoCoordinate> coordinates, DateOnly startDate, DateOnly endDate, bool isPermanent,
        Func<IReadOnlySet<GeoCoordinate>, Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>>> fetchAsync,
        CancellationToken cancellationToken)
    {
        if (coordinates.Count == 0)
        {
            return new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>();
        }

        var dates = EnumerateDates(startDate, endDate).ToList();
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var result = new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>();
        var missingCoordinates = new HashSet<GeoCoordinate>();

        foreach (var coordinate in coordinates)
        {
            var cachedRecords = await dbContext.OpenMeteoWeatherCacheRecords
                .Where(r => r.Latitude == coordinate.Latitude.Value && r.Longitude == coordinate.Longitude.Value
                    && r.Date >= startDate && r.Date <= endDate)
                .ToListAsync(cancellationToken);
            var validByDate = cachedRecords
                .Where(r => r.IsPermanent || now - r.FetchedAt < CacheDuration)
                .ToDictionary(r => r.Date, r => r.WeatherCode);

            if (dates.All(validByDate.ContainsKey))
            {
                result[coordinate] = validByDate;
            }
            else
            {
                missingCoordinates.Add(coordinate);
            }
        }

        if (missingCoordinates.Count > 0)
        {
            var fetched = await fetchAsync(missingCoordinates);
            foreach (var (coordinate, weathersByDate) in fetched)
            {
                // OPTIMIZE: 件数が増えてこの1件ずつのFindAsync+Upsert方式がボトルネックになったら、
                // EFCore.BulkExtensions等のバルクUPSERTライブラリの導入を検討する。
                foreach (var (date, weatherCode) in weathersByDate)
                {
                    await UpsertAsync(dbContext, coordinate, date, weatherCode, isPermanent, now, cancellationToken);
                }

                result[coordinate] = weathersByDate;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return result;
    }

    private static async Task UpsertAsync(
        WeatherScheduleDbContext dbContext, GeoCoordinate coordinate, DateOnly date, int weatherCode, bool isPermanent, DateTime fetchedAt,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.OpenMeteoWeatherCacheRecords.FindAsync(new object[] { coordinate.Latitude.Value, coordinate.Longitude.Value, date }, cancellationToken);
        if (existing is null)
        {
            dbContext.OpenMeteoWeatherCacheRecords.Add(new OpenMeteoWeatherCacheRecord
            {
                Latitude = coordinate.Latitude.Value,
                Longitude = coordinate.Longitude.Value,
                Date = date,
                WeatherCode = weatherCode,
                FetchedAt = fetchedAt,
                IsPermanent = isPermanent,
            });
        }
        else
        {
            existing.WeatherCode = weatherCode;
            existing.FetchedAt = fetchedAt;
            existing.IsPermanent = isPermanent;
        }
    }

    private static IEnumerable<DateOnly> EnumerateDates(DateOnly startDate, DateOnly endDate)
    {
        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            yield return date;
        }
    }
}
