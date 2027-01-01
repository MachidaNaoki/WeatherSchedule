using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class NotifyWeatherWarningsUseCaseTests
{
    private static readonly GeoCoordinate TokyoCoordinate = new(35.681236m, 139.767125m);
    private static readonly GeoCoordinate OsakaCoordinate = new(34.702485m, 135.495951m);

    private static SchedulePeriod CreatePeriod(DateOnly startDate)
        => new(new ScheduleStartDate(startDate), startDate, new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));

    private static ScheduleWarningTarget CreateTarget(string title, DateOnly startDate, params (int Offset, WeatherCondition Weather)[] conditions)
    {
        var period = CreatePeriod(startDate);
        var warningConditions = new WeatherWarningConditions(conditions.ToDictionary(
            condition => new DayOffset(condition.Offset),
            condition => new WarningConditionSet(new[] { condition.Weather })));
        return new(new ScheduleTitle(title), period, DateWarningConditions.Create(period, warningConditions));
    }

    private static WeatherWarningTargets CreateTargets(params (string Location, GeoCoordinate Coordinate, ScheduleWarningTarget[] Targets)[] groups)
        => new(
            new LocationGroupedScheduleWarningTargets(groups.ToDictionary(
                group => new LocationName(group.Location), group => new ScheduleWarningTargets(group.Targets))),
            groups.ToDictionary(group => new LocationName(group.Location), group => group.Coordinate));

    // 問い合わせられた座標のうち、天気を渡した座標の天気だけを返すようにする。
    private static Mock<IWeatherQueryRepository> CreateWeatherMock(params (GeoCoordinate Coordinate, Dictionary<DateOnly, WeatherCondition> Weathers)[] weathers)
    {
        var mock = new Mock<IWeatherQueryRepository>();
        mock.Setup(w => w.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> datesByCoordinate, CancellationToken _) => weathers
                .Where(weather => datesByCoordinate.ContainsKey(weather.Coordinate))
                .ToDictionary(weather => weather.Coordinate, weather => (IReadOnlyDictionary<DateOnly, WeatherCondition>)weather.Weathers));
        return mock;
    }

    [Fact]
    public async Task 警告条件に合致した予定だけがタイトルと期間と場所と警告理由とともにまとめて通知され通知したことが返される()
    {
        var targets = CreateTargets(
            ("東京", TokyoCoordinate,
            [
                // 合致する: 前日(12/7)が雨
                CreateTarget("会議A", new DateOnly(2026, 12, 8), (-1, WeatherCondition.Rain)),
                // 合致しない: 当日(12/8)は晴れ
                CreateTarget("会議B", new DateOnly(2026, 12, 8), (0, WeatherCondition.Snow)),
            ]),
            // 合致する: 当日(12/10)が雪
            ("大阪", OsakaCoordinate, [CreateTarget("会議C", new DateOnly(2026, 12, 10), (0, WeatherCondition.Snow))]));
        var weatherMock = CreateWeatherMock(
            (TokyoCoordinate, new Dictionary<DateOnly, WeatherCondition>
            {
                [new DateOnly(2026, 12, 7)] = WeatherCondition.Rain,
                [new DateOnly(2026, 12, 8)] = WeatherCondition.Clear,
            }),
            (OsakaCoordinate, new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 10)] = WeatherCondition.Snow }));
        var notifierMock = new Mock<IWeatherWarningNotifier>();
        IReadOnlyList<WeatherWarningNotification>? notified = null;
        notifierMock.Setup(n => n.NotifyAsync(It.IsAny<IReadOnlyList<WeatherWarningNotification>>(), It.IsAny<CancellationToken>()))
            .Callback((IReadOnlyList<WeatherWarningNotification> notifications, CancellationToken _) => notified = notifications)
            .Returns(Task.CompletedTask);
        var useCase = new NotifyWeatherWarningsUseCase(weatherMock.Object, notifierMock.Object);

        var result = await useCase.ExecuteAsync(targets);

        notifierMock.Verify(n => n.NotifyAsync(It.IsAny<IReadOnlyList<WeatherWarningNotification>>(), It.IsAny<CancellationToken>()), Times.Once());
        Assert.NotNull(notified);
        Assert.Equal(2, notified.Count);
        var tokyo = Assert.Single(notified, notification => notification.Location == new LocationName("東京"));
        Assert.Equal(new ScheduleTitle("会議A"), tokyo.Title);
        Assert.Equal(CreatePeriod(new DateOnly(2026, 12, 8)), tokyo.Period);
        Assert.Equal(
            new Dictionary<WarningJudgmentDate, WeatherCondition> { [new WarningJudgmentDate(new DateOnly(2026, 12, 7))] = WeatherCondition.Rain },
            tokyo.Reason.TriggeredWeathers);
        var osaka = Assert.Single(notified, notification => notification.Location == new LocationName("大阪"));
        Assert.Equal(new ScheduleTitle("会議C"), osaka.Title);
        Assert.Equal(CreatePeriod(new DateOnly(2026, 12, 10)), osaka.Period);
        Assert.Equal(
            new Dictionary<WarningJudgmentDate, WeatherCondition> { [new WarningJudgmentDate(new DateOnly(2026, 12, 10))] = WeatherCondition.Snow },
            osaka.Reason.TriggeredWeathers);
        Assert.True(result is WeatherWarningsNotified);
    }

    [Fact]
    public async Task 警告条件に合致した予定が無い場合は通知せず警告なしを返す()
    {
        var targets = CreateTargets(("東京", TokyoCoordinate, [CreateTarget("会議A", new DateOnly(2026, 12, 8), (0, WeatherCondition.Rain))]));
        var weatherMock = CreateWeatherMock(
            (TokyoCoordinate, new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 8)] = WeatherCondition.Clear }));
        var notifierMock = new Mock<IWeatherWarningNotifier>();
        var useCase = new NotifyWeatherWarningsUseCase(weatherMock.Object, notifierMock.Object);

        var result = await useCase.ExecuteAsync(targets);

        Assert.True(result is NoWeatherWarnings);
        notifierMock.Verify(n => n.NotifyAsync(It.IsAny<IReadOnlyList<WeatherWarningNotification>>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 天気取得には予定の判定日だけが座標ごとにまとめて渡される()
    {
        var targets = CreateTargets(
            ("東京", TokyoCoordinate, [CreateTarget("会議A", new DateOnly(2026, 12, 8), (-1, WeatherCondition.Rain), (0, WeatherCondition.Rain))]),
            // 東京と同じ座標の別名。判定日は同じ座標にまとめられる
            ("東京駅", TokyoCoordinate, [CreateTarget("会議B", new DateOnly(2026, 12, 20), (0, WeatherCondition.Rain))]));
        var weatherMock = CreateWeatherMock();
        var useCase = new NotifyWeatherWarningsUseCase(weatherMock.Object, new Mock<IWeatherWarningNotifier>().Object);

        await useCase.ExecuteAsync(targets);

        weatherMock.Verify(w => w.GetDailyForecastAsync(
            It.Is<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(datesByCoordinate =>
                datesByCoordinate.Count == 1
                && datesByCoordinate[TokyoCoordinate].SetEquals(new[] { new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 8), new DateOnly(2026, 12, 20) })),
            It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが天気の取得に渡される()
    {
        var targets = CreateTargets(("東京", TokyoCoordinate, [CreateTarget("会議A", new DateOnly(2026, 12, 8), (0, WeatherCondition.Rain))]));
        var weatherMock = CreateWeatherMock();
        var useCase = new NotifyWeatherWarningsUseCase(weatherMock.Object, new Mock<IWeatherWarningNotifier>().Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(targets, cancellationTokenSource.Token);

        weatherMock.Verify(
            w => w.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), cancellationTokenSource.Token),
            Times.Once());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが通知に渡される()
    {
        var targets = CreateTargets(("東京", TokyoCoordinate, [CreateTarget("会議A", new DateOnly(2026, 12, 8), (0, WeatherCondition.Rain))]));
        var weatherMock = CreateWeatherMock(
            (TokyoCoordinate, new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 8)] = WeatherCondition.Rain }));
        var notifierMock = new Mock<IWeatherWarningNotifier>();
        var useCase = new NotifyWeatherWarningsUseCase(weatherMock.Object, notifierMock.Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(targets, cancellationTokenSource.Token);

        notifierMock.Verify(
            n => n.NotifyAsync(It.IsAny<IReadOnlyList<WeatherWarningNotification>>(), cancellationTokenSource.Token),
            Times.Once());
    }
}
