using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class GetSchedulesGroupedByLocationUseCaseTests
{
    private static readonly GeoCoordinate TokyoCoordinate = new(35.681236m, 139.767125m);

    private static ScheduleReadModel CreateData(
        string summary,
        string? location,
        DateOnly? startDate = null,
        TimeOnly? startTime = null,
        string scheduleId = "event-id",
        WeatherWarningConditions? warningConditions = null)
    {
        var date = startDate ?? new DateOnly(2026, 11, 23);
        var endTime = startTime?.AddHours(1);
        var period = new SchedulePeriod(new ScheduleStartDate(date), date, new ScheduleTimeRange(startTime, endTime));
        return new ScheduleReadModel(
            new ScheduleId(scheduleId),
            new ScheduleTitle(summary),
            period,
            location is null ? null : new LocationName(location),
            warningConditions ?? EmptyWarningConditions());
    }

    private static WeatherWarningConditions EmptyWarningConditions() =>
        new(new Dictionary<DayOffset, WarningConditionSet>());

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
        Mock<IScheduleListQueryRepository> scheduleListMock,
        Mock<IRegisteredLocationCoordinatesQueryRepository>? coordinatesMock = null,
        Mock<IWeatherQueryRepository>? weatherMock = null)
        => new(
            scheduleListMock.Object,
            (coordinatesMock ?? CreateCoordinatesMock()).Object,
            (weatherMock ?? CreateDefaultWeatherMock()).Object);

    private static Mock<IScheduleListQueryRepository> CreateScheduleListMock(params ScheduleReadModel[] items)
    {
        var mock = new Mock<IScheduleListQueryRepository>();
        mock.Setup(l => l.ListAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>())).ReturnsAsync(items);
        return mock;
    }

    // 位置情報マスタに登録済みの地点(場所名と座標)を渡し、問い合わせられた場所名のうち登録済みのものだけを返すようにする。
    private static Mock<IRegisteredLocationCoordinatesQueryRepository> CreateCoordinatesMock(params (string Name, GeoCoordinate Coordinate)[] registered)
    {
        var mock = new Mock<IRegisteredLocationCoordinatesQueryRepository>();
        mock.Setup(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlySet<LocationName> names, CancellationToken _) => registered
                .Where(location => names.Contains(new LocationName(location.Name)))
                .ToDictionary(location => new LocationName(location.Name), location => location.Coordinate));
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
    public async Task 期間内の予定が場所で集計され位置情報マスタの登録有無で分類される()
    {
        var scheduleListMock = CreateScheduleListMock(
            CreateData("会議A", "東京", new DateOnly(2026, 11, 23), new TimeOnly(10, 30)),
            CreateData("会議B", "大阪", new DateOnly(2026, 11, 24), new TimeOnly(13, 0)));
        var useCase = CreateUseCase(scheduleListMock, CreateCoordinatesMock(("東京", TokyoCoordinate)));

        var result = await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        var registeredGroup = Assert.Single(result.RegisteredLocationGroups);
        Assert.Equal(new LocationName("東京"), registeredGroup.LocationName);
        Assert.Equal("会議A", Assert.Single(registeredGroup.Schedules).Title?.Value);
        var unregisteredGroup = Assert.Single(result.UnregisteredLocationGroups);
        Assert.Equal(new LocationName("大阪"), unregisteredGroup.LocationName);
        Assert.Equal("会議B", Assert.Single(unregisteredGroup.Schedules).Title?.Value);
    }

    [Fact]
    public async Task 指定した期間が予定一覧の取得にそのまま渡される()
    {
        var scheduleListMock = CreateScheduleListMock();
        var useCase = CreateUseCase(scheduleListMock);
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25));

        await useCase.ExecuteAsync(period);

        scheduleListMock.Verify(l => l.ListAsync(period, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 登録済みグループには場所の座標から取得した天気が詰められる()
    {
        var scheduleListMock = CreateScheduleListMock(CreateData("会議A", "東京", new DateOnly(2026, 11, 23), new TimeOnly(10, 30)));
        var weatherMock = new Mock<IWeatherQueryRepository>();
        var expectedWeathers = new Dictionary<DateOnly, WeatherCondition>
        {
            [new DateOnly(2026, 11, 23)] = WeatherCondition.Clear,
            [new DateOnly(2026, 11, 24)] = WeatherCondition.Rain,
        };
        weatherMock.Setup(a => a.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>> { [TokyoCoordinate] = expectedWeathers });
        var useCase = CreateUseCase(scheduleListMock, CreateCoordinatesMock(("東京", TokyoCoordinate)), weatherMock);

        var result = await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        var group = Assert.Single(result.RegisteredLocationGroups);
        Assert.Equal(expectedWeathers, group.Weathers);
    }

    [Fact]
    public async Task 終了時刻が00時00分の場合終了日の前日までが天気の取得対象になる()
    {
        var scheduleListMock = CreateScheduleListMock(CreateData("会議A", "東京", new DateOnly(2026, 11, 23), new TimeOnly(10, 30)));
        var weatherMock = CreateDefaultWeatherMock();
        var useCase = CreateUseCase(scheduleListMock, CreateCoordinatesMock(("東京", TokyoCoordinate)), weatherMock);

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
        var scheduleListMock = CreateScheduleListMock(CreateData("会議A", "東京", new DateOnly(2026, 11, 23), new TimeOnly(10, 30), warningConditions: warningConditions));
        var weatherMock = CreateDefaultWeatherMock();
        var useCase = CreateUseCase(scheduleListMock, CreateCoordinatesMock(("東京", TokyoCoordinate)), weatherMock);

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
        var scheduleListMock = CreateScheduleListMock(CreateData("会議A", "大阪"));
        var weatherMock = new Mock<IWeatherQueryRepository>();
        var useCase = CreateUseCase(scheduleListMock, weatherMock: weatherMock);

        await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        weatherMock.Verify(a => a.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 場所のある予定が無い場合座標の取得を呼ばない()
    {
        var scheduleListMock = CreateScheduleListMock(CreateData("場所未指定の会議", null));
        var coordinatesMock = new Mock<IRegisteredLocationCoordinatesQueryRepository>();
        var useCase = CreateUseCase(scheduleListMock, coordinatesMock);

        await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        coordinatesMock.Verify(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが予定一覧の取得に渡される()
    {
        var scheduleListMock = CreateScheduleListMock();
        var useCase = CreateUseCase(scheduleListMock);
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25));
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(period, cancellationTokenSource.Token);

        scheduleListMock.Verify(l => l.ListAsync(period, cancellationTokenSource.Token), Times.Once());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが登録地点の座標の取得に渡される()
    {
        var scheduleListMock = CreateScheduleListMock(CreateData("会議A", "東京", new DateOnly(2026, 11, 23), new TimeOnly(10, 30)));
        var coordinatesMock = CreateCoordinatesMock(("東京", TokyoCoordinate));
        var useCase = CreateUseCase(scheduleListMock, coordinatesMock);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)), cancellationTokenSource.Token);

        coordinatesMock.Verify(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), cancellationTokenSource.Token), Times.Once());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが天気の取得に渡される()
    {
        var scheduleListMock = CreateScheduleListMock(CreateData("会議A", "東京", new DateOnly(2026, 11, 23), new TimeOnly(10, 30)));
        var weatherMock = CreateDefaultWeatherMock();
        var useCase = CreateUseCase(scheduleListMock, CreateCoordinatesMock(("東京", TokyoCoordinate)), weatherMock);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)), cancellationTokenSource.Token);

        weatherMock.Verify(
            a => a.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), cancellationTokenSource.Token),
            Times.Once());
    }
}
