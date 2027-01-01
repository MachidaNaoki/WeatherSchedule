using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class GetWeatherWarningTargetsUseCaseTests
{
    private static readonly GeoCoordinate TokyoCoordinate = new(35.681236m, 139.767125m);
    private static readonly ScheduleRetrievalPeriod Period = new(new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));

    private static ScheduleWarningTarget CreateTarget(string title)
    {
        var date = new DateOnly(2026, 12, 8);
        var period = new SchedulePeriod(new ScheduleStartDate(date), date, new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var conditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
        });
        return new(new ScheduleTitle(title), period, DateWarningConditions.Create(period, conditions));
    }

    // 場所ごとに、予定が1件ずつある状態を作る
    private static LocationGroupedScheduleWarningTargets CreateGroups(params (string Location, string Title)[] schedules)
        => new(schedules.ToDictionary(
            schedule => new LocationName(schedule.Location),
            schedule => new ScheduleWarningTargets(new[] { CreateTarget(schedule.Title) })));

    private static WeatherWarningTargets NoRegistered() => new(CreateGroups(), new Dictionary<LocationName, GeoCoordinate>());

    private static WeatherWarningTargets TokyoRegistered()
        => new(CreateGroups(("東京", "会議A")), new Dictionary<LocationName, GeoCoordinate> { [new LocationName("東京")] = TokyoCoordinate });

    private static Mock<IWeatherWarningTargetQueryService> CreateQueryServiceMock(
        WeatherWarningTargets registered, LocationGroupedScheduleWarningTargets unregistered)
    {
        var mock = new Mock<IWeatherWarningTargetQueryService>();
        mock.Setup(s => s.GetAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WeatherWarningTargetSchedules(registered, unregistered));
        return mock;
    }

    [Fact]
    public async Task 登録済みの場所の予定がある場合はその予定と座標とともに未登録の場所名が返される()
    {
        var registered = TokyoRegistered();
        var useCase = new GetWeatherWarningTargetsUseCase(CreateQueryServiceMock(registered, CreateGroups(("大阪", "会議B"))).Object);

        var result = await useCase.ExecuteAsync(Period);

        var found = result switch
        {
            WeatherWarningTargetsFound value => value,
            NoWeatherWarningTargetSchedules => null,
            AllWeatherWarningLocationsUnregistered => null,
        };
        Assert.NotNull(found);
        Assert.Equal(registered, found.Targets);
        Assert.Equal(new HashSet<LocationName> { new("大阪") }, found.UnregisteredLocations);
    }

    [Fact]
    public async Task 場所がすべて登録済みの場合は未登録の場所名が空になる()
    {
        var useCase = new GetWeatherWarningTargetsUseCase(CreateQueryServiceMock(TokyoRegistered(), CreateGroups()).Object);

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
    public async Task 登録済みの場所の予定も未登録の場所の予定も無い場合は対象の予定なしを返す()
    {
        var useCase = new GetWeatherWarningTargetsUseCase(CreateQueryServiceMock(NoRegistered(), CreateGroups()).Object);

        var result = await useCase.ExecuteAsync(Period);

        Assert.True(result is NoWeatherWarningTargetSchedules);
    }

    [Fact]
    public async Task 未登録の場所の予定だけがある場合はその場所名とともに全て未登録を返す()
    {
        var useCase = new GetWeatherWarningTargetsUseCase(
            CreateQueryServiceMock(NoRegistered(), CreateGroups(("大阪", "会議A"), ("名古屋", "会議B"))).Object);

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
    public async Task 指定した期間とCancellationTokenが対象の取得にそのまま渡される()
    {
        var queryServiceMock = CreateQueryServiceMock(NoRegistered(), CreateGroups());
        var useCase = new GetWeatherWarningTargetsUseCase(queryServiceMock.Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(Period, cancellationTokenSource.Token);

        queryServiceMock.Verify(s => s.GetAsync(Period, cancellationTokenSource.Token), Times.Once());
    }
}
