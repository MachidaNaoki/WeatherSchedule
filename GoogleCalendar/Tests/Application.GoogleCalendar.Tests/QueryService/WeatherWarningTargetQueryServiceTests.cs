using Application;
using Domain;
using Moq;

namespace Application.Tests;

public class WeatherWarningTargetQueryServiceTests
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

    // 東京だけが登録済みの状態にし、問い合わせられた場所名のうち登録済みのものだけを返すようにする
    private static Mock<IRegisteredLocationCoordinatesQueryRepository> CreateCoordinatesMock()
    {
        var mock = new Mock<IRegisteredLocationCoordinatesQueryRepository>();
        mock.Setup(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlySet<LocationName> names, CancellationToken _) => names
                .Where(name => name == new LocationName("東京"))
                .ToDictionary(name => name, _ => TokyoCoordinate));
        return mock;
    }

    [Fact]
    public async Task 警告条件がある予定が登録済みの場所は座標付きで未登録の場所は座標無しで場所ごとにまとめられる()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            CreateSource("会議A", "東京", RainOnTheDay()),
            CreateSource("会議B", "大阪", RainOnTheDay()),
            CreateSource("会議C", "東京", RainOnTheDay()),
            CreateSource("会議D", "大阪", RainOnTheDay()),
            // 場所だけで選ぶと、未登録の場所に入ってしまう予定
            CreateSource("会議E", "名古屋", null));
        var queryService = new WeatherWarningTargetQueryService(scheduleSourceMock.Object, CreateCoordinatesMock().Object);

        var result = await queryService.GetAsync(Period);

        var registered = Assert.Single(result.Registered.Schedules.Groups);
        Assert.Equal(new LocationName("東京"), registered.Key);
        Assert.Equal(new[] { new ScheduleTitle("会議A"), new ScheduleTitle("会議C") }, registered.Value.Targets.Select(target => target.Title));
        Assert.Equal(new Dictionary<LocationName, GeoCoordinate> { [new LocationName("東京")] = TokyoCoordinate }, result.Registered.Coordinates);
        var unregistered = Assert.Single(result.Unregistered.Groups);
        Assert.Equal(new LocationName("大阪"), unregistered.Key);
        Assert.Equal(new[] { new ScheduleTitle("会議B"), new ScheduleTitle("会議D") }, unregistered.Value.Targets.Select(target => target.Title));
    }

    [Fact]
    public async Task 場所と警告条件の両方がある予定が無い場合は座標を取得せずどちらも空になる()
    {
        var coordinatesMock = CreateCoordinatesMock();
        var queryService = new WeatherWarningTargetQueryService(
            CreateScheduleSourceMock(CreateSource("会議A", "東京", null)).Object, coordinatesMock.Object);

        var result = await queryService.GetAsync(Period);

        Assert.Empty(result.Registered.Schedules.Groups);
        Assert.Empty(result.Registered.Coordinates);
        Assert.Empty(result.Unregistered.Groups);
        coordinatesMock.Verify(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 指定した期間が予定の取得に渡されCancellationTokenが予定と座標の両方の取得に渡される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(CreateSource("会議A", "東京", RainOnTheDay()));
        var coordinatesMock = CreateCoordinatesMock();
        var queryService = new WeatherWarningTargetQueryService(scheduleSourceMock.Object, coordinatesMock.Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await queryService.GetAsync(Period, cancellationTokenSource.Token);

        scheduleSourceMock.Verify(l => l.ListAsync(Period, cancellationTokenSource.Token), Times.Once());
        coordinatesMock.Verify(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), cancellationTokenSource.Token), Times.Once());
    }
}
