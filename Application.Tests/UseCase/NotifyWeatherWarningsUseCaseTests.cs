using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class NotifyWeatherWarningsUseCaseTests
{
    private static readonly GeoCoordinate TokyoCoordinate = new(35.681236m, 139.767125m);
    private static readonly GeoCoordinate OsakaCoordinate = new(34.702485m, 135.495951m);
    private static readonly ScheduleRetrievalPeriod Period = new(new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));

    private static SchedulePeriod CreatePeriod(DateOnly startDate)
        => new(new ScheduleStartDate(startDate), startDate, new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));

    private static WeatherWarningConditions CreateConditions(params (int Offset, WeatherCondition Weather)[] conditions)
        => new(conditions.ToDictionary(
            condition => new DayOffset(condition.Offset),
            condition => new WarningConditionSet(new[] { condition.Weather })));

    private static ScheduleWarningSource CreateData(string title, string? location, DateOnly startDate, WeatherWarningConditions? warningConditions)
        => new(
            new ScheduleTitle(title),
            CreatePeriod(startDate),
            location is null ? null : new LocationName(location),
            warningConditions);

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

    private static NotifyWeatherWarningsUseCase CreateUseCase(
        Mock<IScheduleWarningSourceQueryRepository> scheduleSourceMock,
        Mock<IRegisteredLocationCoordinatesQueryRepository> coordinatesMock,
        Mock<IWeatherQueryRepository> weatherMock,
        Mock<IWeatherWarningNotifier> notifierMock)
        => new(scheduleSourceMock.Object, coordinatesMock.Object, weatherMock.Object, notifierMock.Object);

    [Fact]
    public async Task 警告条件に合致した予定だけがタイトルと期間と場所と警告理由とともにまとめて通知される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            // 合致する: 前日(12/7)が雨
            CreateData("会議A", "東京", new DateOnly(2026, 12, 8), CreateConditions((-1, WeatherCondition.Rain))),
            // 合致しない: 当日(12/8)は晴れ
            CreateData("会議B", "東京", new DateOnly(2026, 12, 8), CreateConditions((0, WeatherCondition.Snow))),
            // 合致する: 当日(12/10)が雪
            CreateData("会議C", "大阪", new DateOnly(2026, 12, 10), CreateConditions((0, WeatherCondition.Snow))));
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
        var useCase = CreateUseCase(
            scheduleSourceMock, CreateCoordinatesMock(("東京", TokyoCoordinate), ("大阪", OsakaCoordinate)), weatherMock, notifierMock);

        await useCase.ExecuteAsync(Period);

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
    }

    [Fact]
    public async Task 指定した期間が予定一覧の取得にそのまま渡される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock();
        var useCase = CreateUseCase(scheduleSourceMock, CreateCoordinatesMock(), CreateWeatherMock(), new Mock<IWeatherWarningNotifier>());

        await useCase.ExecuteAsync(Period);

        scheduleSourceMock.Verify(l => l.ListAsync(Period, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 天気取得には予定の判定日だけが登録済みの場所の座標ごとにまとめて渡される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            CreateData("会議A", "東京", new DateOnly(2026, 12, 8), CreateConditions((-1, WeatherCondition.Rain), (0, WeatherCondition.Rain))),
            // 東京と同じ座標の別名。判定日は同じ座標にまとめられる
            CreateData("会議B", "東京駅", new DateOnly(2026, 12, 20), CreateConditions((0, WeatherCondition.Rain))),
            // 未登録の場所は天気を取得しない
            CreateData("会議C", "名古屋", new DateOnly(2026, 12, 15), CreateConditions((0, WeatherCondition.Rain))));
        var weatherMock = CreateWeatherMock();
        var useCase = CreateUseCase(
            scheduleSourceMock,
            CreateCoordinatesMock(("東京", TokyoCoordinate), ("東京駅", TokyoCoordinate)),
            weatherMock,
            new Mock<IWeatherWarningNotifier>());

        await useCase.ExecuteAsync(Period);

        weatherMock.Verify(w => w.GetDailyForecastAsync(
            It.Is<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(datesByCoordinate =>
                datesByCoordinate.Count == 1
                && datesByCoordinate[TokyoCoordinate].SetEquals(new[] { new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 8), new DateOnly(2026, 12, 20) })),
            It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 未登録の場所の予定は警告条件に合致する天気でも通知されない()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            CreateData("会議A", "東京", new DateOnly(2026, 12, 8), CreateConditions((0, WeatherCondition.Rain))),
            CreateData("会議B", "大阪", new DateOnly(2026, 12, 8), CreateConditions((0, WeatherCondition.Rain))));
        var rain = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 8)] = WeatherCondition.Rain };
        var notifierMock = new Mock<IWeatherWarningNotifier>();
        var useCase = CreateUseCase(
            scheduleSourceMock,
            CreateCoordinatesMock(("東京", TokyoCoordinate)),
            CreateWeatherMock((TokyoCoordinate, rain), (OsakaCoordinate, rain)),
            notifierMock);

        await useCase.ExecuteAsync(Period);

        notifierMock.Verify(n => n.NotifyAsync(
            It.Is<IReadOnlyList<WeatherWarningNotification>>(notifications =>
                notifications.Count == 1 && notifications[0].Location == new LocationName("東京")),
            It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 警告条件に合致した予定が無い場合は通知しない()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            CreateData("会議A", "東京", new DateOnly(2026, 12, 8), CreateConditions((0, WeatherCondition.Rain))));
        var notifierMock = new Mock<IWeatherWarningNotifier>();
        var useCase = CreateUseCase(
            scheduleSourceMock,
            CreateCoordinatesMock(("東京", TokyoCoordinate)),
            CreateWeatherMock((TokyoCoordinate, new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 8)] = WeatherCondition.Clear })),
            notifierMock);

        await useCase.ExecuteAsync(Period);

        notifierMock.Verify(n => n.NotifyAsync(It.IsAny<IReadOnlyList<WeatherWarningNotification>>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 場所と警告条件の両方がある予定が無い場合は座標と天気を取得せず通知もしない()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            // 場所だけで絞ると対象になってしまう予定
            CreateData("会議A", "東京", new DateOnly(2026, 12, 8), null));
        var coordinatesMock = CreateCoordinatesMock(("東京", TokyoCoordinate));
        var weatherMock = CreateWeatherMock();
        var notifierMock = new Mock<IWeatherWarningNotifier>();
        var useCase = CreateUseCase(scheduleSourceMock, coordinatesMock, weatherMock, notifierMock);

        await useCase.ExecuteAsync(Period);

        coordinatesMock.Verify(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), It.IsAny<CancellationToken>()), Times.Never());
        weatherMock.Verify(w => w.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()), Times.Never());
        notifierMock.Verify(n => n.NotifyAsync(It.IsAny<IReadOnlyList<WeatherWarningNotification>>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 場所が全て未登録の場合は天気を取得せず通知もしない()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            CreateData("会議A", "大阪", new DateOnly(2026, 12, 8), CreateConditions((0, WeatherCondition.Rain))));
        var weatherMock = CreateWeatherMock();
        var notifierMock = new Mock<IWeatherWarningNotifier>();
        var useCase = CreateUseCase(scheduleSourceMock, CreateCoordinatesMock(("東京", TokyoCoordinate)), weatherMock, notifierMock);

        await useCase.ExecuteAsync(Period);

        weatherMock.Verify(w => w.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()), Times.Never());
        notifierMock.Verify(n => n.NotifyAsync(It.IsAny<IReadOnlyList<WeatherWarningNotification>>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが予定一覧の取得に渡される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock();
        var useCase = CreateUseCase(scheduleSourceMock, CreateCoordinatesMock(), CreateWeatherMock(), new Mock<IWeatherWarningNotifier>());
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(Period, cancellationTokenSource.Token);

        scheduleSourceMock.Verify(l => l.ListAsync(Period, cancellationTokenSource.Token), Times.Once());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが登録地点の座標の取得に渡される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            CreateData("会議A", "東京", new DateOnly(2026, 12, 8), CreateConditions((0, WeatherCondition.Rain))));
        var coordinatesMock = CreateCoordinatesMock(("東京", TokyoCoordinate));
        var useCase = CreateUseCase(scheduleSourceMock, coordinatesMock, CreateWeatherMock(), new Mock<IWeatherWarningNotifier>());
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(Period, cancellationTokenSource.Token);

        coordinatesMock.Verify(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), cancellationTokenSource.Token), Times.Once());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが天気の取得に渡される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            CreateData("会議A", "東京", new DateOnly(2026, 12, 8), CreateConditions((0, WeatherCondition.Rain))));
        var weatherMock = CreateWeatherMock();
        var useCase = CreateUseCase(scheduleSourceMock, CreateCoordinatesMock(("東京", TokyoCoordinate)), weatherMock, new Mock<IWeatherWarningNotifier>());
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(Period, cancellationTokenSource.Token);

        weatherMock.Verify(
            w => w.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), cancellationTokenSource.Token),
            Times.Once());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが通知に渡される()
    {
        var scheduleSourceMock = CreateScheduleSourceMock(
            CreateData("会議A", "東京", new DateOnly(2026, 12, 8), CreateConditions((0, WeatherCondition.Rain))));
        var notifierMock = new Mock<IWeatherWarningNotifier>();
        var useCase = CreateUseCase(
            scheduleSourceMock,
            CreateCoordinatesMock(("東京", TokyoCoordinate)),
            CreateWeatherMock((TokyoCoordinate, new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 8)] = WeatherCondition.Rain })),
            notifierMock);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(Period, cancellationTokenSource.Token);

        notifierMock.Verify(
            n => n.NotifyAsync(It.IsAny<IReadOnlyList<WeatherWarningNotification>>(), cancellationTokenSource.Token),
            Times.Once());
    }
}
