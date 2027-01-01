using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class GetSchedulesGroupedByLocationUseCaseTests
{
    private static readonly GeoCoordinate TokyoCoordinate = new(35.681236m, 139.767125m);

    private static ScheduleOutlines CreateSchedule(string title, WeatherWarningConditions? warningConditions = null)
    {
        var date = new DateOnly(2026, 11, 23);
        var period = new SchedulePeriod(new ScheduleStartDate(date), date, new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30)));
        return new ScheduleOutlines([new ScheduleOutline(
            new ScheduleId(title),
            new ScheduleTitle(title),
            period,
            warningConditions is null ? null : DateWarningConditions.Create(period, warningConditions))]);
    }

    // 登録済みの場所は東京、未登録の場所は大阪とする
    private static LocationGroupedSchedules CreateSchedules(
        ScheduleOutlines? noLocation = null, ScheduleOutlines? unregistered = null, ScheduleOutlines? registered = null)
    {
        var tokyo = new LocationName("東京");
        return new(
            noLocation,
            new LocationGroupedScheduleOutlines(unregistered is null ? new Dictionary<LocationName, ScheduleOutlines>() : new Dictionary<LocationName, ScheduleOutlines> { [new LocationName("大阪")] = unregistered }),
            new RegisteredLocationScheduleOutlines(
                new LocationGroupedScheduleOutlines(registered is null ? new Dictionary<LocationName, ScheduleOutlines>() : new Dictionary<LocationName, ScheduleOutlines> { [tokyo] = registered }),
                registered is null ? new Dictionary<LocationName, GeoCoordinate>() : new Dictionary<LocationName, GeoCoordinate> { [tokyo] = TokyoCoordinate }));
    }

    private static HashSet<DateOnly> EnumerateDates(DateOnly startDate, DateOnly endDate)
    {
        var dates = new HashSet<DateOnly>();
        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            dates.Add(date);
        }

        return dates;
    }

    private static GetSchedulesGroupedByLocationUseCase CreateUseCase(
        Mock<ILocationGroupedScheduleQueryService> queryServiceMock, Mock<IWeatherQueryRepository>? weatherMock = null)
        => new(queryServiceMock.Object, (weatherMock ?? CreateDefaultWeatherMock()).Object);

    private static Mock<ILocationGroupedScheduleQueryService> CreateQueryServiceMock(LocationGroupedSchedules schedules)
    {
        var mock = new Mock<ILocationGroupedScheduleQueryService>();
        mock.Setup(q => q.GetAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>())).ReturnsAsync(schedules);
        return mock;
    }

    private static Mock<IWeatherQueryRepository> CreateDefaultWeatherMock()
    {
        var mock = new Mock<IWeatherQueryRepository>();
        mock.Setup(a => a.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>>());
        return mock;
    }

    [Fact]
    public async Task 登録済みの場所の予定は登録済みグループに未登録の場所と場所の無い予定は未登録グループに入る()
    {
        var queryServiceMock = CreateQueryServiceMock(CreateSchedules(
            noLocation: CreateSchedule("会議C"), unregistered: CreateSchedule("会議B"), registered: CreateSchedule("会議A")));
        var useCase = CreateUseCase(queryServiceMock);

        var result = await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        var registeredGroup = Assert.Single(result.RegisteredLocationGroups);
        Assert.Equal(new LocationName("東京"), registeredGroup.LocationName);
        Assert.Equal("会議A", Assert.Single(registeredGroup.Schedules).Title?.Value);
        Assert.Equal(
            new (LocationName?, string?)[] { (null, "会議C"), (new LocationName("大阪"), "会議B") },
            result.UnregisteredLocationGroups.Select(group => (group.LocationName, Assert.Single(group.Schedules).Title?.Value)));
    }

    [Fact]
    public async Task 指定した期間とCancellationTokenが予定の取得にそのまま渡される()
    {
        var queryServiceMock = CreateQueryServiceMock(CreateSchedules());
        var useCase = CreateUseCase(queryServiceMock);
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25));
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(period, cancellationTokenSource.Token);

        queryServiceMock.Verify(q => q.GetAsync(period, cancellationTokenSource.Token), Times.Once());
    }

    [Fact]
    public async Task 登録済みグループには場所の座標から取得した天気が詰められる()
    {
        var queryServiceMock = CreateQueryServiceMock(CreateSchedules(registered: CreateSchedule("会議A")));
        var weatherMock = new Mock<IWeatherQueryRepository>();
        var expectedWeathers = new Dictionary<DateOnly, WeatherCondition>
        {
            [new DateOnly(2026, 11, 23)] = WeatherCondition.Clear,
            [new DateOnly(2026, 11, 24)] = WeatherCondition.Rain,
        };
        weatherMock.Setup(a => a.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>> { [TokyoCoordinate] = expectedWeathers });
        var useCase = CreateUseCase(queryServiceMock, weatherMock);

        var result = await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        var group = Assert.Single(result.RegisteredLocationGroups);
        Assert.Equal(expectedWeathers, group.Weathers);
    }

    [Fact]
    public async Task 終了時刻が00時00分の場合終了日の前日までが天気の取得対象になる()
    {
        var queryServiceMock = CreateQueryServiceMock(CreateSchedules(registered: CreateSchedule("会議A")));
        var weatherMock = CreateDefaultWeatherMock();
        var useCase = CreateUseCase(queryServiceMock, weatherMock);

        await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23, 0, 0, 0), new DateTime(2026, 11, 30, 0, 0, 0)));

        var expectedDates = EnumerateDates(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 29));
        weatherMock.Verify(
            a => a.GetDailyForecastAsync(It.Is<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(
                d => d.Count == 1 && d.ContainsKey(TokyoCoordinate) && d[TokyoCoordinate].SetEquals(expectedDates)), It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact]
    public async Task 警告条件の日付がカレンダー表示期間外でもその日付を含めて天気の取得が呼ばれる()
    {
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-3)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
        });
        var queryServiceMock = CreateQueryServiceMock(CreateSchedules(registered: CreateSchedule("会議A", warningConditions)));
        var weatherMock = CreateDefaultWeatherMock();
        var useCase = CreateUseCase(queryServiceMock, weatherMock);

        await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        var expectedDates = EnumerateDates(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 24));
        expectedDates.Add(new DateOnly(2026, 11, 20));
        weatherMock.Verify(
            a => a.GetDailyForecastAsync(It.Is<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(
                d => d.Count == 1 && d.ContainsKey(TokyoCoordinate) && d[TokyoCoordinate].SetEquals(expectedDates)), It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact]
    public async Task 未登録の場所の予定だけの場合天気の取得を呼ばない()
    {
        var queryServiceMock = CreateQueryServiceMock(CreateSchedules(unregistered: CreateSchedule("会議A")));
        var weatherMock = new Mock<IWeatherQueryRepository>();
        var useCase = CreateUseCase(queryServiceMock, weatherMock);

        await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        weatherMock.Verify(a => a.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが天気の取得に渡される()
    {
        var queryServiceMock = CreateQueryServiceMock(CreateSchedules(registered: CreateSchedule("会議A")));
        var weatherMock = CreateDefaultWeatherMock();
        var useCase = CreateUseCase(queryServiceMock, weatherMock);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)), cancellationTokenSource.Token);

        weatherMock.Verify(
            a => a.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), cancellationTokenSource.Token),
            Times.Once());
    }
}
