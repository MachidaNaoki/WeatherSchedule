using Application;
using Batch;
using Domain;
using Moq;

namespace Batch.Tests;

public class WeatherWarningBatchTests
{
    private static readonly ScheduleRetrievalPeriod Period = new(new DateTime(2026, 12, 1), new DateTime(2027, 1, 1));
    private static readonly DateOnly ScheduleDate = new(2026, 12, 8);
    private static readonly GeoCoordinate TokyoCoordinate = new(35.681236m, 139.767125m);

    private readonly Mock<IGoogleAccountAuthenticator> _authenticatorMock = new();
    private readonly Mock<IScheduleWarningSourceQueryRepository> _scheduleSourceMock = new();
    private readonly Mock<IRegisteredLocationCoordinatesQueryRepository> _coordinatesMock = new();
    private readonly Mock<IWeatherQueryRepository> _weatherMock = new();
    private readonly Mock<IWeatherWarningNotifier> _notifierMock = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    // ログイン済みで、東京だけが登録済みの状態にする。予定と天気はテストごとに渡す
    public WeatherWarningBatchTests()
    {
        _authenticatorMock.Setup(a => a.GetLoginStatusAsync(It.IsAny<CancellationToken>())).ReturnsAsync((LoginStatus)new LoggedIn());
        _coordinatesMock.Setup(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlySet<LocationName> names, CancellationToken _) => names
                .Where(name => name == new LocationName("東京"))
                .ToDictionary(name => name, _ => TokyoCoordinate));
    }

    private void SetupSchedules(params ScheduleWarningSource[] items)
        => _scheduleSourceMock.Setup(l => l.ListAsync(Period, It.IsAny<CancellationToken>())).ReturnsAsync(items);

    private void SetupTokyoWeather(WeatherCondition weather)
        => _weatherMock.Setup(w => w.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>>
            {
                [TokyoCoordinate] = new Dictionary<DateOnly, WeatherCondition> { [ScheduleDate] = weather },
            });

    // 当日(12/8)が雨なら警告する予定
    private static ScheduleWarningSource CreateRainWarningSchedule(string title, string location)
        => new(
            new ScheduleTitle(title),
            new SchedulePeriod(new ScheduleStartDate(ScheduleDate), ScheduleDate, new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0))),
            new LocationName(location),
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
            }));

    private WeatherWarningBatch CreateBatch()
        => new(
            new CheckLoginStatusUseCase(_authenticatorMock.Object),
            new GetWeatherWarningTargetsUseCase(_scheduleSourceMock.Object, _coordinatesMock.Object),
            new NotifyWeatherWarningsUseCase(_weatherMock.Object, _notifierMock.Object),
            _output,
            _error);

    // 警告の有無は天気から判断した情報のため、どちらの場合も同じ文にする
    private const string MatchingFinished = "照合が終わりました。警告する予定がある場合は、Windows の通知でお知らせします";

    private static string Lines(params string[] lines) => string.Concat(lines.Select(line => line + Environment.NewLine));

    private void VerifyWeatherNotFetched()
        => _weatherMock.Verify(
            w => w.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()), Times.Never());

    private void VerifyNotified(Times times)
        => _notifierMock.Verify(n => n.NotifyAsync(It.IsAny<IReadOnlyList<WeatherWarningNotification>>(), It.IsAny<CancellationToken>()), times);

    // 文の書式はBatchOutputFormatterTestsで確かめるため、期待値も同じものを使って作る
    [Fact]
    public async Task 警告する予定がある場合は通知し未登録の場所と照合が終わったことを出力して完了を返す()
    {
        SetupSchedules(
            CreateRainWarningSchedule("会議A", "東京"),
            CreateRainWarningSchedule("会議B", "東京"),
            CreateRainWarningSchedule("会議C", "大阪"));
        SetupTokyoWeather(WeatherCondition.Rain);

        var result = await CreateBatch().ExecuteAsync(Period);

        Assert.IsType<WeatherWarningBatchCompleted>(result.Value);
        VerifyNotified(Times.Once());
        Assert.Equal(
            Lines(
            [
                BatchOutputFormatter.FormatPeriod(Period),
                "ログインを確認しています...",
                "予定を取得しています...",
                .. BatchOutputFormatter.FormatUnregisteredLocations(new HashSet<LocationName> { new("大阪") }),
                // 場所の数ではなく、登録済みの場所にある予定の数
                "2件の予定を天気予報と照合しています...",
                MatchingFinished,
            ]),
            _output.ToString());
        Assert.Empty(_error.ToString());
    }

    [Fact]
    public async Task 場所がすべて登録済みの場合は未登録の場所の見出しを出力しない()
    {
        SetupSchedules(CreateRainWarningSchedule("会議A", "東京"));
        SetupTokyoWeather(WeatherCondition.Rain);

        await CreateBatch().ExecuteAsync(Period);

        var heading = BatchOutputFormatter.FormatUnregisteredLocations(new HashSet<LocationName>())[0];
        Assert.DoesNotContain(heading, _output.ToString());
    }

    [Fact]
    public async Task 警告条件に合致した予定が無い場合は通知せず警告する場合と同じ文を出力して完了を返す()
    {
        SetupSchedules(CreateRainWarningSchedule("会議A", "東京"));
        SetupTokyoWeather(WeatherCondition.Clear);

        var result = await CreateBatch().ExecuteAsync(Period);

        Assert.IsType<WeatherWarningBatchCompleted>(result.Value);
        VerifyNotified(Times.Never());
        Assert.Equal(
            Lines(
                BatchOutputFormatter.FormatPeriod(Period),
                "ログインを確認しています...",
                "予定を取得しています...",
                "1件の予定を天気予報と照合しています...",
                MatchingFinished),
            _output.ToString());
        Assert.Empty(_error.ToString());
    }

    [Fact]
    public async Task 対象の予定が無い場合は天気を取得せず通知もせずその旨を出力して完了を返す()
    {
        SetupSchedules();

        var result = await CreateBatch().ExecuteAsync(Period);

        Assert.IsType<WeatherWarningBatchCompleted>(result.Value);
        VerifyWeatherNotFetched();
        VerifyNotified(Times.Never());
        Assert.Equal(
            Lines(
                BatchOutputFormatter.FormatPeriod(Period),
                "ログインを確認しています...",
                "予定を取得しています...",
                "場所と警告条件が設定された予定はありませんでした"),
            _output.ToString());
        Assert.Empty(_error.ToString());
    }

    [Fact]
    public async Task 場所がすべて未登録の場合は天気を取得せず通知もせず未登録の場所を出力して完了を返す()
    {
        SetupSchedules(CreateRainWarningSchedule("会議A", "大阪"));

        var result = await CreateBatch().ExecuteAsync(Period);

        Assert.IsType<WeatherWarningBatchCompleted>(result.Value);
        VerifyWeatherNotFetched();
        VerifyNotified(Times.Never());
        Assert.Equal(
            Lines(
            [
                BatchOutputFormatter.FormatPeriod(Period),
                "ログインを確認しています...",
                "予定を取得しています...",
                .. BatchOutputFormatter.FormatUnregisteredLocations(new HashSet<LocationName> { new("大阪") }),
                "天気を確認できる予定はありませんでした",
            ]),
            _output.ToString());
        Assert.Empty(_error.ToString());
    }

    [Fact]
    public async Task 未ログインの場合は予定を取得せずエラー出力にログインを促す文を出して未ログインを返す()
    {
        _authenticatorMock.Setup(a => a.GetLoginStatusAsync(It.IsAny<CancellationToken>())).ReturnsAsync((LoginStatus)new NotLoggedIn());

        var result = await CreateBatch().ExecuteAsync(Period);

        Assert.IsType<WeatherWarningBatchNotLoggedIn>(result.Value);
        _scheduleSourceMock.Verify(l => l.ListAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()), Times.Never());
        Assert.Equal(Lines("ログインしていません。WeatherScheduleを起動してログインしてください"), _error.ToString());
        Assert.Equal(Lines(BatchOutputFormatter.FormatPeriod(Period), "ログインを確認しています..."), _output.ToString());
    }

    // 時間のかかる取得を待っている間に、それまでの状態が見えるようにする
    [Fact]
    public async Task ログインの確認と予定と天気の取得を始める前にそれまでの状態が出力されている()
    {
        string? outputBeforeLoginCheck = null;
        string? outputBeforeSchedules = null;
        string? outputBeforeWeather = null;
        _authenticatorMock.Setup(a => a.GetLoginStatusAsync(It.IsAny<CancellationToken>()))
            .Callback(() => outputBeforeLoginCheck = _output.ToString())
            .ReturnsAsync((LoginStatus)new LoggedIn());
        _scheduleSourceMock.Setup(l => l.ListAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()))
            .Callback(() => outputBeforeSchedules = _output.ToString())
            .ReturnsAsync(new[] { CreateRainWarningSchedule("会議A", "東京") });
        _weatherMock.Setup(w => w.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()))
            .Callback(() => outputBeforeWeather = _output.ToString())
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        await CreateBatch().ExecuteAsync(Period);

        Assert.NotNull(outputBeforeLoginCheck);
        Assert.EndsWith(Lines("ログインを確認しています..."), outputBeforeLoginCheck);
        Assert.NotNull(outputBeforeSchedules);
        Assert.EndsWith(Lines("予定を取得しています..."), outputBeforeSchedules);
        Assert.NotNull(outputBeforeWeather);
        Assert.EndsWith(Lines("1件の予定を天気予報と照合しています..."), outputBeforeWeather);
    }
}
