using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class GetWeatherWarningTargetsUseCaseTests
{
    private static readonly GeoCoordinate TokyoCoordinate = new(35.681236m, 139.767125m);
    private static readonly ScheduleRetrievalPeriod Period = new(new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));

    private static WeatherWarningConditions RainOnTheDay() => new(new Dictionary<DayOffset, WarningConditionSet>
    {
        [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
    });

    private static ScheduleWarningSource CreateSource(string title, string location, WeatherWarningConditions? warningConditions)
    {
        var date = new DateOnly(2026, 12, 8);
        return new(
            new ScheduleTitle(title),
            new SchedulePeriod(new ScheduleStartDate(date), date, new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0))),
            new LocationName(location),
            warningConditions);
    }

    private static Mock<IScheduleWarningSourceQueryRepository> CreateScheduleSourceMock(params ScheduleWarningSource[] items)
    {
        var mock = new Mock<IScheduleWarningSourceQueryRepository>();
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

    [Fact]
    public async Task 登録済みの場所の予定だけが座標とともに対象になり未登録の場所名も返される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            CreateSource("会議A", "東京", RainOnTheDay()),
            CreateSource("会議B", "大阪", RainOnTheDay()),
            // 警告条件が無い予定の場所は、未登録でも利用者に知らせる必要が無い
            CreateSource("会議C", "名古屋", null));
        var useCase = new GetWeatherWarningTargetsUseCase(scheduleSourceMock.Object, CreateCoordinatesMock(("東京", TokyoCoordinate)).Object);

        var result = await useCase.ExecuteAsync(Period);

        var found = result switch
        {
            WeatherWarningTargetsFound value => value,
            NoWeatherWarningTargetSchedules => null,
            AllWeatherWarningLocationsUnregistered => null,
        };
        Assert.NotNull(found);
        var group = Assert.Single(found.Targets.Schedules.Groups);
        Assert.Equal(new LocationName("東京"), group.Key);
        Assert.Equal(new ScheduleTitle("会議A"), Assert.Single(group.Value.Targets).Title);
        Assert.Equal(new Dictionary<LocationName, GeoCoordinate> { [new LocationName("東京")] = TokyoCoordinate }, found.Targets.Coordinates);
        Assert.Equal(new HashSet<LocationName> { new("大阪") }, found.UnregisteredLocations);
    }

    [Fact]
    public async Task 場所がすべて登録済みの場合は未登録の場所名が空になる()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(CreateSource("会議A", "東京", RainOnTheDay()));
        var useCase = new GetWeatherWarningTargetsUseCase(scheduleSourceMock.Object, CreateCoordinatesMock(("東京", TokyoCoordinate)).Object);

        var result = await useCase.ExecuteAsync(Period);

        var found = result switch
        {
            WeatherWarningTargetsFound value => value,
            NoWeatherWarningTargetSchedules => null,
            AllWeatherWarningLocationsUnregistered => null,
        };
        Assert.NotNull(found);
        Assert.Empty(found.UnregisteredLocations);
    }

    [Fact]
    public async Task 場所と警告条件の両方がある予定が無い場合は座標を取得せず対象の予定なしを返す()
    {
        // 場所だけで絞ると対象になってしまう予定
        var scheduleSourceMock = CreateScheduleSourceMock(CreateSource("会議A", "東京", null));
        var coordinatesMock = CreateCoordinatesMock(("東京", TokyoCoordinate));
        var useCase = new GetWeatherWarningTargetsUseCase(scheduleSourceMock.Object, coordinatesMock.Object);

        var result = await useCase.ExecuteAsync(Period);

        Assert.True(result is NoWeatherWarningTargetSchedules);
        coordinatesMock.Verify(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 対象の予定の場所がすべて未登録の場合はその場所名とともに全て未登録を返す()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            CreateSource("会議A", "大阪", RainOnTheDay()),
            CreateSource("会議B", "名古屋", RainOnTheDay()));
        var useCase = new GetWeatherWarningTargetsUseCase(scheduleSourceMock.Object, CreateCoordinatesMock(("東京", TokyoCoordinate)).Object);

        var result = await useCase.ExecuteAsync(Period);

        var unregistered = result switch
        {
            WeatherWarningTargetsFound => null,
            NoWeatherWarningTargetSchedules => null,
            AllWeatherWarningLocationsUnregistered value => value,
        };
        Assert.NotNull(unregistered);
        Assert.Equal(new HashSet<LocationName> { new("大阪"), new("名古屋") }, unregistered.Locations);
    }

    [Fact]
    public async Task 指定した期間が予定一覧の取得にそのまま渡される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock();
        var useCase = new GetWeatherWarningTargetsUseCase(scheduleSourceMock.Object, CreateCoordinatesMock().Object);

        await useCase.ExecuteAsync(Period);

        scheduleSourceMock.Verify(l => l.ListAsync(Period, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが予定一覧の取得に渡される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock();
        var useCase = new GetWeatherWarningTargetsUseCase(scheduleSourceMock.Object, CreateCoordinatesMock().Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(Period, cancellationTokenSource.Token);

        scheduleSourceMock.Verify(l => l.ListAsync(Period, cancellationTokenSource.Token), Times.Once());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが登録地点の座標の取得に渡される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(CreateSource("会議A", "東京", RainOnTheDay()));
        var coordinatesMock = CreateCoordinatesMock(("東京", TokyoCoordinate));
        var useCase = new GetWeatherWarningTargetsUseCase(scheduleSourceMock.Object, coordinatesMock.Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(Period, cancellationTokenSource.Token);

        coordinatesMock.Verify(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), cancellationTokenSource.Token), Times.Once());
    }
}
