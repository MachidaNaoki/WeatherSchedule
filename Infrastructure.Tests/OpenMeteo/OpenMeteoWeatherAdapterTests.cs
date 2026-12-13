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

    private static HashSet<GeoCoordinate> SingleCoordinateSet(GeoCoordinate coordinate) => new() { coordinate };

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

        var result = await adapter.GetDailyForecastAsync(
            new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>> { [coordinate] = new HashSet<DateOnly> { today } });

        Assert.Equal(expected, result[coordinate][today]);
    }

    [Fact]
    public async Task 日付がMaxForecastDaysAheadを超えるものだけの場合どちらのAPIも呼ばれず空の結果になる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var today = Today;
        var adapter = CreateAdapter();

        var result = await adapter.GetDailyForecastAsync(
            new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>> { [coordinate] = new HashSet<DateOnly> { today.AddDays(20) } });

        Assert.Empty(result);
        forecastApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
        archiveApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 日付にMaxForecastDaysAheadを超えるものが混在する場合は超えた日付を除いた範囲でforecastApiが呼ばれる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var today = Today;
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(It.Is<HashSet<GeoCoordinate>>(s => s.SetEquals(SingleCoordinateSet(coordinate))), today, today, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, today, 0));
        var adapter = CreateAdapter();

        var result = await adapter.GetDailyForecastAsync(
            new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>> { [coordinate] = new HashSet<DateOnly> { today, today.AddDays(20) } });

        Assert.Equal(WeatherCondition.Clear, result[coordinate][today]);
        archiveApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 日付が全てArchiveThresholdDaysAgoより前の場合archiveApiのみがその場所の日付集合のMinMaxで呼ばれる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var today = Today;
        var oldDate = today.AddDays(-20);
        var newDate = today.AddDays(-10);
        archiveApiMock
            .Setup(api => api.GetDailyForecastAsync(It.Is<HashSet<GeoCoordinate>>(s => s.SetEquals(SingleCoordinateSet(coordinate))), oldDate, newDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, oldDate, 0));
        var adapter = CreateAdapter();

        var result = await adapter.GetDailyForecastAsync(
            new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>> { [coordinate] = new HashSet<DateOnly> { oldDate, newDate } });

        Assert.Equal(WeatherCondition.Clear, result[coordinate][oldDate]);
        forecastApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 日付が境界をまたぐ場合forecastApiとarchiveApiの両方が呼ばれ結果がマージされる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var today = Today;
        var archiveDate = today.AddDays(-10);
        var forecastDate = today.AddDays(-3);
        archiveApiMock
            .Setup(api => api.GetDailyForecastAsync(It.Is<HashSet<GeoCoordinate>>(s => s.SetEquals(SingleCoordinateSet(coordinate))), archiveDate, archiveDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, archiveDate, 0));
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(It.Is<HashSet<GeoCoordinate>>(s => s.SetEquals(SingleCoordinateSet(coordinate))), forecastDate, forecastDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, forecastDate, 61));
        var adapter = CreateAdapter();

        var result = await adapter.GetDailyForecastAsync(
            new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>> { [coordinate] = new HashSet<DateOnly> { archiveDate, forecastDate } });

        Assert.Equal(WeatherCondition.Clear, result[coordinate][archiveDate]);
        Assert.Equal(WeatherCondition.Rain, result[coordinate][forecastDate]);
    }

    [Fact]
    public async Task 複数の場所がある場合場所ごとに1件ずつ別の期間でAPIが呼ばれる()
    {
        var coordinateA = new GeoCoordinate(35.681236m, 139.767125m);
        var coordinateB = new GeoCoordinate(34.681236m, 138.767125m);
        var today = Today;
        var archiveDate = today.AddDays(-10);
        var forecastDate = today.AddDays(-3);
        archiveApiMock
            .Setup(api => api.GetDailyForecastAsync(It.Is<HashSet<GeoCoordinate>>(s => s.SetEquals(SingleCoordinateSet(coordinateA))), archiveDate, archiveDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinateA, archiveDate, 0));
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(It.Is<HashSet<GeoCoordinate>>(s => s.SetEquals(SingleCoordinateSet(coordinateB))), forecastDate, forecastDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinateB, forecastDate, 61));
        var adapter = CreateAdapter();

        var result = await adapter.GetDailyForecastAsync(new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>>
        {
            [coordinateA] = new HashSet<DateOnly> { archiveDate },
            [coordinateB] = new HashSet<DateOnly> { forecastDate },
        });

        Assert.Equal(WeatherCondition.Clear, result[coordinateA][archiveDate]);
        Assert.Equal(WeatherCondition.Rain, result[coordinateB][forecastDate]);
        archiveApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once());
        forecastApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task APIが範囲内の要求していない日付も返す場合求められた日付だけに絞り込まれる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var today = Today;
        var requestedOld = today.AddDays(-10);
        var requestedNew = today.AddDays(-8);
        var gapDate = today.AddDays(-9);
        archiveApiMock
            .Setup(api => api.GetDailyForecastAsync(It.Is<HashSet<GeoCoordinate>>(s => s.SetEquals(SingleCoordinateSet(coordinate))), requestedOld, requestedNew, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>
            {
                [coordinate] = new Dictionary<DateOnly, int>
                {
                    [requestedOld] = 0,
                    [gapDate] = 61,
                    [requestedNew] = 71,
                },
            });
        var adapter = CreateAdapter();

        var result = await adapter.GetDailyForecastAsync(
            new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>> { [coordinate] = new HashSet<DateOnly> { requestedOld, requestedNew } });

        Assert.Equal(new[] { requestedOld, requestedNew }.OrderBy(d => d), result[coordinate].Keys.OrderBy(d => d));
    }

    [Fact]
    public async Task 日付がちょうど7日前の場合forecastApiのみ呼ばれる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var date = Today.AddDays(-7);
        forecastApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), date, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>());
        var adapter = CreateAdapter();

        await adapter.GetDailyForecastAsync(new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>> { [coordinate] = new HashSet<DateOnly> { date } });

        archiveApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
        forecastApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), date, date, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 日付がちょうど8日前の場合archiveApiのみ呼ばれる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var date = Today.AddDays(-8);
        archiveApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), date, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>());
        var adapter = CreateAdapter();

        await adapter.GetDailyForecastAsync(new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>> { [coordinate] = new HashSet<DateOnly> { date } });

        forecastApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
        archiveApiMock.Verify(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), date, date, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 未知の天気コードが返された場合ArgumentOutOfRangeExceptionがスローされる()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);
        var today = Today;
        var date = today.AddDays(-20);
        archiveApiMock
            .Setup(api => api.GetDailyForecastAsync(It.IsAny<HashSet<GeoCoordinate>>(), date, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SingleResult(coordinate, date, 999));
        var adapter = CreateAdapter();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => adapter.GetDailyForecastAsync(new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>> { [coordinate] = new HashSet<DateOnly> { date } }));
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

        await adapter.GetDailyForecastAsync(
            new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>> { [coordinate] = new HashSet<DateOnly> { today } },
            cancellationTokenSource.Token);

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

        var result = await adapter.GetDailyForecastAsync(coordinate, new HashSet<DateOnly> { today });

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

        var result = await adapter.GetDailyForecastAsync(new GeoCoordinate(35.681236m, 139.767125m), new HashSet<DateOnly> { today });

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

        await adapter.GetDailyForecastAsync(coordinate, new HashSet<DateOnly> { today }, cancellationTokenSource.Token);

        forecastApiMock.Verify(
            api => api.GetDailyForecastAsync(It.IsAny<IReadOnlySet<GeoCoordinate>>(), today, today, cancellationTokenSource.Token), Times.Once());
    }
}
