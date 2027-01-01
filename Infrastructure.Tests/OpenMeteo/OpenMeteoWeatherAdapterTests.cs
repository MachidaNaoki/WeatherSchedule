using Domain;
using Infrastructure;
using Moq;
using Xunit;

namespace Infrastructure.Tests;

public class OpenMeteoWeatherAdapterTests
{
    private readonly Mock<IOpenMeteoForecastWeatherApi> forecastApiMock = new();
    private readonly Mock<IOpenMeteoArchiveWeatherApi> archiveApiMock = new();

    private static readonly DateTimeOffset Now = new(2026, 11, 23, 10, 0, 0, TimeSpan.FromHours(9));
    private static readonly DateOnly Today = new(2026, 11, 23);

    private OpenMeteoWeatherAdapter CreateAdapter() => new(forecastApiMock.Object, archiveApiMock.Object, TestTimeProvider.At(Now));

    private static IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>> SingleResult(
        GeoCoordinate coordinate, DateOnly date, int weatherCode) => new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>
        {
            [coordinate] = new Dictionary<DateOnly, int> { [date] = weatherCode },
        };

    [Theory]
    [InlineData(0, WeatherCondition.Clear)]
    [InlineData(1, WeatherCondition.PartlyCloudy)]
    [InlineData(2, WeatherCondition.PartlyCloudy)]
    [InlineData(3, WeatherCondition.Cloudy)]
    [InlineData(45, WeatherCondition.Fog)]
    [InlineData(48, WeatherCondition.Fog)]
    [InlineData(51, WeatherCondition.Rain)]
    [InlineData(56, WeatherCondition.Rain)]
    [InlineData(61, WeatherCondition.Rain)]
    [InlineData(66, WeatherCondition.Rain)]
    [InlineData(80, WeatherCondition.Rain)]
    [InlineData(71, WeatherCondition.Snow)]
    [InlineData(77, WeatherCondition.Snow)]
    [InlineData(85, WeatherCondition.Snow)]
    [InlineData(95, WeatherCondition.Thunderstorm)]
    [InlineData(96, WeatherCondition.Thunderstorm)]
    [InlineData(99, WeatherCondition.Thunderstorm)]
    public async Task WMO天気コードがWeatherConditionに変換される(int code, WeatherCondition expected)
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var today = Today;
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), today, today, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, today, code));
        var adapter = CreateAdapter();

        var result = await adapter.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, today, today);

        Assert.Equal(expected, result[coordinate][today]);
    }

    [Fact]
    public async Task endDateが現在日時から14日より先の場合end_dateが14日後に切り詰められてforecastApiが呼ばれる()
    {
        var today = Today;
        var clampedEnd = today.AddDays(14);
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), today, clampedEnd, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>());
        var adapter = CreateAdapter();
        var coordinates = new HashSet<GeoCoordinate> { new GeoCoordinate(35.681236m, 139.767125m) };

        await adapter.GetDailyForecastAsync(coordinates, today, today.AddDays(30));

        forecastApiMock.Verify(api => api.GetDailyForecastAsync(coordinates, today, clampedEnd, It.IsAny<CancellationToken>()), Times.Once());
        archiveApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task startDateが現在日時から14日より先の場合どちらのAPIも呼ばずに空の結果が返る()
    {
        var adapter = CreateAdapter();
        var startDate = Today.AddDays(20);
        var coordinates = new HashSet<GeoCoordinate> { new GeoCoordinate(35.681236m, 139.767125m) };

        var result = await adapter.GetDailyForecastAsync(coordinates, startDate, startDate.AddDays(5));

        Assert.Empty(result);
        forecastApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
        archiveApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 日付範囲が全て7日より前の場合archiveApiのみ呼ばれる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var startDate = Today.AddDays(-20);
        var endDate = Today.AddDays(-10);
        archiveApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), startDate, endDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, startDate, 0));
        var adapter = CreateAdapter();

        var result = await adapter.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, startDate, endDate);

        Assert.Equal(WeatherCondition.Clear, result[coordinate][startDate]);
        forecastApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 日付範囲が7日境界をまたぐ場合forecastApiとarchiveApiの両方が呼ばれ結果がマージされる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var today = Today;
        var startDate = today.AddDays(-10);
        var endDate = today.AddDays(-3);
        var boundaryDate = today.AddDays(-7);
        var archiveEndDate = boundaryDate.AddDays(-1);
        archiveApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), startDate, archiveEndDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, startDate, 0));
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), boundaryDate, endDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, endDate, 61));
        var adapter = CreateAdapter();

        var result = await adapter.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, startDate, endDate);

        Assert.Equal(WeatherCondition.Clear, result[coordinate][startDate]);
        Assert.Equal(WeatherCondition.Rain, result[coordinate][endDate]);
    }

    [Fact]
    public async Task 開始日と終了日がちょうど7日前の場合forecastApiのみ呼ばれる()
    {
        var date = Today.AddDays(-7);
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), date, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>());
        var adapter = CreateAdapter();
        var coordinates = new HashSet<GeoCoordinate> { new GeoCoordinate(35.681236m, 139.767125m) };

        await adapter.GetDailyForecastAsync(coordinates, date, date);

        archiveApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
        forecastApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), date, date, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 開始日と終了日がちょうど8日前の場合archiveApiのみ呼ばれる()
    {
        var date = Today.AddDays(-8);
        archiveApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), date, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>());
        var adapter = CreateAdapter();
        var coordinates = new HashSet<GeoCoordinate> { new GeoCoordinate(35.681236m, 139.767125m) };

        await adapter.GetDailyForecastAsync(coordinates, date, date);

        forecastApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
        archiveApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), date, date, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 未知の天気コードが返された場合ArgumentOutOfRangeExceptionがスローされる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var startDate = Today.AddDays(-20);
        var endDate = Today.AddDays(-10);
        archiveApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), startDate, endDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, startDate, 999));
        var adapter = CreateAdapter();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => adapter.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, startDate, endDate));
    }

    [Fact]
    public async Task 複数地点の天気取得に渡されたCancellationTokenがforecastApiに渡される()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var today = Today;
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), today, today, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, today, 0));
        var adapter = CreateAdapter();
        using var cancellationTokenSource = new CancellationTokenSource();

        await adapter.GetDailyForecastAsync(new HashSet<GeoCoordinate> { coordinate }, today, today, cancellationTokenSource.Token);

        forecastApiMock.Verify(
            api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), today, today, cancellationTokenSource.Token), Times.Once());
    }

    [Fact]
    public async Task 単一地点の天気取得で指定した座標の天気が返される()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var today = Today;
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(
                It.Is<IReadOnlySet<GeoCoordinate>>(s => s.Count == 1 && s.Contains(coordinate)), today, today, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, today, 61));
        var adapter = CreateAdapter();

        var result = await adapter.GetDailyForecastAsync(coordinate, today, today);

        Assert.Equal(new Dictionary<DateOnly, WeatherCondition> { [today] = WeatherCondition.Rain }, result);
    }

    [Fact]
    public async Task 単一地点の天気取得でAPIの結果に座標が含まれない場合空の辞書が返される()
    {
        var today = Today;
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<IReadOnlySet<GeoCoordinate>>(), today, today, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>());
        var adapter = CreateAdapter();

        var result = await adapter.GetDailyForecastAsync(new GeoCoordinate(35.681236m, 139.767125m), today, today);

        Assert.Empty(result);
    }

    [Fact]
    public async Task 単一地点の天気取得に渡されたCancellationTokenがforecastApiに渡される()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var today = Today;
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<IReadOnlySet<GeoCoordinate>>(), today, today, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, today, 0));
        var adapter = CreateAdapter();
        using var cancellationTokenSource = new CancellationTokenSource();

        await adapter.GetDailyForecastAsync(coordinate, today, today, cancellationTokenSource.Token);

        forecastApiMock.Verify(
            api => api.GetDailyForecastAsync(It.IsAny<IReadOnlySet<GeoCoordinate>>(), today, today, cancellationTokenSource.Token), Times.Once());
    }
}
