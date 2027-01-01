using Domain;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class CachingOpenMeteoWeatherApiClientTests : IDisposable
{
    private readonly WireMockServer server;
    private readonly DbContextOptions<WeatherScheduleDbContext> dbContextOptions;
    private static readonly DateTimeOffset Now = new(2026, 11, 23, 10, 0, 0, TimeSpan.FromHours(9));

    private readonly List<WeatherScheduleDbContext> apiClientDbContexts = new();

    public CachingOpenMeteoWeatherApiClientTests(SqliteTestDatabaseFixture fixture)
    {
        server = WireMockServer.Start();

        dbContextOptions = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
            .UseSqlite(fixture.Connection)
            .Options;
        fixture.ResetData();
    }

    public void Dispose()
    {
        foreach (var apiClientDbContext in apiClientDbContexts)
        {
            apiClientDbContext.Dispose();
        }

        server.Stop();
        server.Dispose();
    }

    private CachingOpenMeteoWeatherApiClient CreateApiClient()
    {
        var httpClient = new HttpClient { BaseAddress = new Uri(server.Url!) };
        var inner = new OpenMeteoWeatherApiClient(httpClient, httpClient);
        var apiClientDbContext = new WeatherScheduleDbContext(dbContextOptions, TimeProvider.System);
        apiClientDbContexts.Add(apiClientDbContext);
        return new CachingOpenMeteoWeatherApiClient(inner, apiClientDbContext, TestTimeProvider.At(Now));
    }

    private void SeedCache(GeoCoordinate coordinate, DateOnly date, int weatherCode, bool isPermanent, DateTime fetchedAt)
    {
        using var dbContext = new WeatherScheduleDbContext(dbContextOptions, TimeProvider.System);
        dbContext.OpenMeteoWeatherCacheRecords.Add(new OpenMeteoWeatherCacheRecord
        {
            Latitude = coordinate.Latitude.Value,
            Longitude = coordinate.Longitude.Value,
            Date = date,
            WeatherCode = weatherCode,
            FetchedAt = fetchedAt,
            IsPermanent = isPermanent,
        });
        dbContext.SaveChanges();
    }

    private OpenMeteoWeatherCacheRecord? FindCache(GeoCoordinate coordinate, DateOnly date)
    {
        using var dbContext = new WeatherScheduleDbContext(dbContextOptions, TimeProvider.System);
        return dbContext.OpenMeteoWeatherCacheRecords.SingleOrDefault(
            r => r.Latitude == coordinate.Latitude.Value && r.Longitude == coordinate.Longitude.Value && r.Date == date);
    }

    [Fact]
    public async Task Forecast_要求した座標と日付が全て有効なキャッシュ済みの場合実APIを呼ばずキャッシュから返る()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var date1 = new DateOnly(2026, 11, 20);
        var date2 = new DateOnly(2026, 11, 21);
        SeedCache(coordinate, date1, 0, isPermanent: false, Now.UtcDateTime);
        SeedCache(coordinate, date2, 61, isPermanent: false, Now.UtcDateTime);
        IOpenMeteoForecastWeatherApi apiClient = CreateApiClient();

        var result = await apiClient.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, date1, date2);

        Assert.Equal(0, result[coordinate][date1]);
        Assert.Equal(61, result[coordinate][date2]);
        Assert.Empty(server.LogEntries);
    }

    [Fact]
    public async Task Forecast_非永続キャッシュが1時間より古い場合実APIを呼び直し非永続で更新する()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var date = new DateOnly(2026, 11, 20);
        SeedCache(coordinate, date, 0, isPermanent: false, Now.UtcDateTime.AddHours(-2));
        server.Given(Request.Create().WithPath("/v1/forecast").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                daily = new { time = new[] { date.ToString("yyyy-MM-dd") }, weathercode = new[] { 61 } },
            }));
        IOpenMeteoForecastWeatherApi apiClient = CreateApiClient();

        var result = await apiClient.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, date, date);

        Assert.Equal(61, result[coordinate][date]);
        Assert.Single(server.LogEntries);
        var cached = FindCache(coordinate, date);
        Assert.Equal(61, cached!.WeatherCode);
        Assert.False(cached.IsPermanent);
    }

    [Fact]
    public async Task Forecast_永続キャッシュは取得から1時間より古くても実APIを呼ばずキャッシュから返る()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var date = new DateOnly(2026, 11, 20);
        SeedCache(coordinate, date, 71, isPermanent: true, Now.UtcDateTime.AddDays(-30));
        IOpenMeteoForecastWeatherApi apiClient = CreateApiClient();

        var result = await apiClient.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, date, date);

        Assert.Equal(71, result[coordinate][date]);
        Assert.Empty(server.LogEntries);
    }

    [Fact]
    public async Task Forecast_一部の日付が未キャッシュの場合要求範囲全体を実APIに問い合わせ非永続で保存する()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var cachedDate = new DateOnly(2026, 11, 20);
        var missingDate = new DateOnly(2026, 11, 21);
        SeedCache(coordinate, cachedDate, 71, isPermanent: false, Now.UtcDateTime);
        server.Given(Request.Create().WithPath("/v1/forecast").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                daily = new { time = new[] { cachedDate.ToString("yyyy-MM-dd"), missingDate.ToString("yyyy-MM-dd") }, weathercode = new[] { 0, 61 } },
            }));
        IOpenMeteoForecastWeatherApi apiClient = CreateApiClient();

        var result = await apiClient.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, cachedDate, missingDate);

        Assert.Equal(0, result[coordinate][cachedDate]);
        Assert.Equal(61, result[coordinate][missingDate]);
        var logEntry = Assert.Single(server.LogEntries);
        Assert.NotNull(logEntry.RequestMessage);
        var rawQuery = Uri.UnescapeDataString(logEntry.RequestMessage.RawQuery ?? string.Empty);
        Assert.Contains($"start_date={cachedDate:yyyy-MM-dd}", rawQuery);
        Assert.Contains($"end_date={missingDate:yyyy-MM-dd}", rawQuery);
        Assert.False(FindCache(coordinate, cachedDate)!.IsPermanent);
        Assert.False(FindCache(coordinate, missingDate)!.IsPermanent);
    }

    [Fact]
    public async Task Forecast_複数座標で一部の座標だけキャッシュ未完備の場合その座標だけ実APIに問い合わせる()
    {
        var cachedCoordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var missingCoordinate = new GeoCoordinate(34.693738m, 135.502165m);
        var date = new DateOnly(2026, 11, 20);
        SeedCache(cachedCoordinate, date, 71, isPermanent: false, Now.UtcDateTime);
        server.Given(Request.Create().WithPath("/v1/forecast").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                daily = new { time = new[] { date.ToString("yyyy-MM-dd") }, weathercode = new[] { 61 } },
            }));
        IOpenMeteoForecastWeatherApi apiClient = CreateApiClient();

        var result = await apiClient.GetDailyForecastAsync(new HashSet<GeoCoordinate> { cachedCoordinate, missingCoordinate }, date, date);

        Assert.Equal(71, result[cachedCoordinate][date]);
        Assert.Equal(61, result[missingCoordinate][date]);
        var logEntry = Assert.Single(server.LogEntries);
        Assert.NotNull(logEntry.RequestMessage);
        var rawQuery = Uri.UnescapeDataString(logEntry.RequestMessage.RawQuery ?? string.Empty);
        Assert.Contains(missingCoordinate.Latitude.Value.ToString()!, rawQuery);
        Assert.DoesNotContain(cachedCoordinate.Latitude.Value.ToString()!, rawQuery);
    }

    [Fact]
    public async Task Archive_実APIから取得したデータは永続でキャッシュに保存される()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var date = new DateOnly(2026, 8, 1);
        server.Given(Request.Create().WithPath("/v1/archive").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                daily = new { time = new[] { date.ToString("yyyy-MM-dd") }, weathercode = new[] { 0 } },
            }));
        IOpenMeteoArchiveWeatherApi apiClient = CreateApiClient();

        var result = await apiClient.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, date, date);

        Assert.Equal(0, result[coordinate][date]);
        Assert.True(FindCache(coordinate, date)!.IsPermanent);
    }

    [Fact]
    public async Task Archive_APIが失敗レスポンスを返した場合HttpRequestExceptionがスローされキャッシュは変更されない()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var date = new DateOnly(2026, 8, 1);
        server.Given(Request.Create().WithPath("/v1/archive").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(500));
        IOpenMeteoArchiveWeatherApi apiClient = CreateApiClient();

        await Assert.ThrowsAsync<HttpRequestException>(
            () => apiClient.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, date, date));

        Assert.Null(FindCache(coordinate, date));
    }

    [Fact]
    public async Task Forecast_座標が空の場合実APIを呼ばずに空の辞書が返る()
    {
        IOpenMeteoForecastWeatherApi apiClient = CreateApiClient();

        var result = await apiClient.GetDailyForecastAsync(new HashSet<GeoCoordinate>(), new DateOnly(2026, 11, 20), new DateOnly(2026, 11, 21));

        Assert.Empty(result);
        Assert.Empty(server.LogEntries);
    }

    [Fact]
    public async Task Forecast_取消済みのCancellationTokenを渡すと実APIを呼ばずにOperationCanceledExceptionがスローされる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var date = new DateOnly(2026, 11, 20);
        server.Given(Request.Create().WithPath("/v1/forecast").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200));
        IOpenMeteoForecastWeatherApi apiClient = CreateApiClient();
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => apiClient.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, date, date, cancellationTokenSource.Token));

        Assert.Empty(server.LogEntries);
    }

    [Fact]
    public async Task Forecast_APIが失敗レスポンスを返した場合HttpRequestExceptionがスローされキャッシュは変更されない()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var date = new DateOnly(2026, 8, 1);
        server.Given(Request.Create().WithPath("/v1/forecast").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(500));
        IOpenMeteoForecastWeatherApi apiClient = CreateApiClient();

        await Assert.ThrowsAsync<HttpRequestException>(
            () => apiClient.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, date, date));

        Assert.Null(FindCache(coordinate, date));
    }
}
