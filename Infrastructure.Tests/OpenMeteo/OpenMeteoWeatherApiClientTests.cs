using Domain;
using Infrastructure;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace Infrastructure.Tests;

public class OpenMeteoWeatherApiClientTests : IDisposable
{
    private readonly WireMockServer server;

    public OpenMeteoWeatherApiClientTests()
    {
        server = WireMockServer.Start();
    }

    public void Dispose()
    {
        server.Stop();
        server.Dispose();
    }

    private OpenMeteoWeatherApiClient CreateApi()
    {
        var httpClient = new HttpClient { BaseAddress = new Uri(server.Url!) };
        return new OpenMeteoWeatherApiClient(httpClient, httpClient);
    }

    private static string[] ExtractCsvParam(string rawQuery, string paramName)
    {
        var match = System.Text.RegularExpressions.Regex.Match(rawQuery, $"{paramName}=([^&]*)");
        return match.Groups[1].Value.Split(',');
    }

    [Fact]
    public async Task Forecast_複数座標でGetDailyForecastAsyncを呼ぶと座標ごとに日付ごとの生の天気コードが取得される()
    {
        var coordinateA = new GeoCoordinate(35.681236m, 139.767125m);
        var coordinateB = new GeoCoordinate(34.693738m, 135.502165m);
        server.Given(Request.Create().WithPath("/v1/forecast").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new object[]
            {
                new { daily = new { time = new[] { "2026-11-23", "2026-11-24" }, weathercode = new[] { 0, 61 } } },
                new { daily = new { time = new[] { "2026-11-23", "2026-11-24" }, weathercode = new[] { 71, 3 } } },
            }));
        IOpenMeteoForecastWeatherApi api = CreateApi();

        var result = await api.GetDailyForecastAsync(
            new HashSet<GeoCoordinate> { coordinateA, coordinateB }, new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 24));

        var logEntry = Assert.Single(server.LogEntries);
        Assert.NotNull(logEntry.RequestMessage);
        var rawQuery = Uri.UnescapeDataString(logEntry.RequestMessage.RawQuery ?? string.Empty);
        var requestedLatitudes = ExtractCsvParam(rawQuery, "latitude");
        var firstCoordinate = requestedLatitudes[0] == coordinateA.Latitude.Value.ToString() ? coordinateA : coordinateB;
        var secondCoordinate = firstCoordinate == coordinateA ? coordinateB : coordinateA;

        Assert.Equal(0, result[firstCoordinate][new DateOnly(2026, 11, 23)]);
        Assert.Equal(61, result[firstCoordinate][new DateOnly(2026, 11, 24)]);
        Assert.Equal(71, result[secondCoordinate][new DateOnly(2026, 11, 23)]);
        Assert.Equal(3, result[secondCoordinate][new DateOnly(2026, 11, 24)]);
    }

    [Fact]
    public async Task Forecast_緯度経度が複数地点分カンマ区切りのクエリパラメータとして送信される()
    {
        var coordinateA = new GeoCoordinate(35.681236m, 139.767125m);
        var coordinateB = new GeoCoordinate(34.693738m, 135.502165m);
        server.Given(Request.Create().WithPath("/v1/forecast").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new object[]
            {
                new { daily = new { time = Array.Empty<string>(), weathercode = Array.Empty<int>() } },
                new { daily = new { time = Array.Empty<string>(), weathercode = Array.Empty<int>() } },
            }));
        IOpenMeteoForecastWeatherApi api = CreateApi();

        await api.GetDailyForecastAsync(
            new HashSet<GeoCoordinate> { coordinateA, coordinateB }, new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 24));

        var logEntry = Assert.Single(server.LogEntries);
        Assert.NotNull(logEntry.RequestMessage);
        var rawQuery = Uri.UnescapeDataString(logEntry.RequestMessage.RawQuery ?? string.Empty);
        var latitudes = ExtractCsvParam(rawQuery, "latitude");
        var longitudes = ExtractCsvParam(rawQuery, "longitude");
        Assert.Equal(2, latitudes.Length);
        Assert.Equal(2, longitudes.Length);
        var pairs = latitudes.Zip(longitudes, (lat, lon) => (lat, lon)).ToList();
        Assert.Contains(("35.681236", "139.767125"), pairs);
        Assert.Contains(("34.693738", "135.502165"), pairs);
    }

    [Fact]
    public async Task Forecast_座標が空の場合実APIを呼ばずに空の辞書が返る()
    {
        IOpenMeteoForecastWeatherApi api = CreateApi();

        var result = await api.GetDailyForecastAsync(new HashSet<GeoCoordinate>(), new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 24));

        Assert.Empty(result);
        Assert.Empty(server.LogEntries);
    }

    [Fact]
    public async Task Forecast_APIが失敗レスポンスを返した場合HttpRequestExceptionがスローされる()
    {
        server.Given(Request.Create().WithPath("/v1/forecast").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(500));
        IOpenMeteoForecastWeatherApi api = CreateApi();
        var coordinates = new HashSet<GeoCoordinate>
        {
            new GeoCoordinate(35.681236m, 139.767125m),
            new GeoCoordinate(34.693738m, 135.502165m),
        };

        await Assert.ThrowsAsync<HttpRequestException>(
            () => api.GetDailyForecastAsync(coordinates, new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 24)));
    }

    [Fact]
    public async Task Forecast_座標が1つの場合レスポンスが単一オブジェクトで返ってきても取得できる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        server.Given(Request.Create().WithPath("/v1/forecast").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                daily = new { time = new[] { "2026-11-23", "2026-11-24" }, weathercode = new[] { 0, 61 } },
            }));
        IOpenMeteoForecastWeatherApi api = CreateApi();

        var result = await api.GetDailyForecastAsync(
            new HashSet<GeoCoordinate> { coordinate }, new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 24));

        Assert.Equal(0, result[coordinate][new DateOnly(2026, 11, 23)]);
        Assert.Equal(61, result[coordinate][new DateOnly(2026, 11, 24)]);
    }

    [Fact]
    public async Task Archive_複数座標でGetDailyForecastAsyncを呼ぶと座標ごとに日付ごとの生の天気コードが取得される()
    {
        var coordinateA = new GeoCoordinate(35.681236m, 139.767125m);
        var coordinateB = new GeoCoordinate(34.693738m, 135.502165m);
        server.Given(Request.Create().WithPath("/v1/archive").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new object[]
            {
                new { daily = new { time = new[] { "2026-08-01", "2026-08-02" }, weathercode = new[] { 0, 61 } } },
                new { daily = new { time = new[] { "2026-08-01", "2026-08-02" }, weathercode = new[] { 71, 3 } } },
            }));
        IOpenMeteoArchiveWeatherApi api = CreateApi();

        var result = await api.GetDailyForecastAsync(
            new HashSet<GeoCoordinate> { coordinateA, coordinateB }, new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 2));

        Assert.Equal(0, result[coordinateA][new DateOnly(2026, 8, 1)]);
        Assert.Equal(61, result[coordinateA][new DateOnly(2026, 8, 2)]);
        Assert.Equal(71, result[coordinateB][new DateOnly(2026, 8, 1)]);
        Assert.Equal(3, result[coordinateB][new DateOnly(2026, 8, 2)]);
    }

    [Fact]
    public async Task Archive_座標が空の場合実APIを呼ばずに空の辞書が返る()
    {
        IOpenMeteoArchiveWeatherApi api = CreateApi();

        var result = await api.GetDailyForecastAsync(new HashSet<GeoCoordinate>(), new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 2));

        Assert.Empty(result);
        Assert.Empty(server.LogEntries);
    }

    [Fact]
    public async Task Archive_APIが失敗レスポンスを返した場合HttpRequestExceptionがスローされる()
    {
        server.Given(Request.Create().WithPath("/v1/archive").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(500));
        IOpenMeteoArchiveWeatherApi api = CreateApi();
        var coordinates = new HashSet<GeoCoordinate> { new GeoCoordinate(35.681236m, 139.767125m) };

        await Assert.ThrowsAsync<HttpRequestException>(
            () => api.GetDailyForecastAsync(coordinates, new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 2)));
    }

    [Fact]
    public async Task Archive_座標が1つの場合レスポンスが単一オブジェクトで返ってきても取得できる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        server.Given(Request.Create().WithPath("/v1/archive").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                daily = new { time = new[] { "2026-08-01", "2026-08-02" }, weathercode = new[] { 0, 61 } },
            }));
        IOpenMeteoArchiveWeatherApi api = CreateApi();

        var result = await api.GetDailyForecastAsync(
            new HashSet<GeoCoordinate> { coordinate }, new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 2));

        Assert.Equal(0, result[coordinate][new DateOnly(2026, 8, 1)]);
        Assert.Equal(61, result[coordinate][new DateOnly(2026, 8, 2)]);
    }

    [Fact]
    public async Task Archive_取消済みのCancellationTokenを渡すと実APIを呼ばずにOperationCanceledExceptionがスローされる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        server.Given(Request.Create().WithPath("/v1/archive").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200));
        IOpenMeteoArchiveWeatherApi api = CreateApi();
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => api.GetDailyForecastAsync(
                new HashSet<GeoCoordinate> { coordinate }, new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 2), cancellationTokenSource.Token));

        Assert.Empty(server.LogEntries);
    }

    [Fact]
    public async Task Forecast_取消済みのCancellationTokenを渡すと実APIを呼ばずにOperationCanceledExceptionがスローされる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        server.Given(Request.Create().WithPath("/v1/forecast").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200));
        IOpenMeteoForecastWeatherApi api = CreateApi();
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => api.GetDailyForecastAsync(
                new HashSet<GeoCoordinate> { coordinate }, new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 2), cancellationTokenSource.Token));

        Assert.Empty(server.LogEntries);
    }
}
