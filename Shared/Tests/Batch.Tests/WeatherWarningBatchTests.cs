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

    private readonly Mock<IWeatherWarningTargetQueryService> _targetQueryServiceMock = new();
    private readonly Mock<IWeatherQueryRepository> _weatherMock = new();
    private readonly Mock<IWeatherWarningNotifier> _notifierMock = new();
    private readonly StringWriter _output = new();

    private void SetupSchedules(string[] tokyoTitles, string[] osakaTitles)
        => _targetQueryServiceMock.Setup(s => s.GetAsync(Period, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateSchedules(tokyoTitles, osakaTitles));

    // 東京は登録済み、大阪は未登録とし、どちらも当日(12/8)が雨なら警告する予定を作る
    private static WeatherWarningTargetSchedules CreateSchedules(string[] tokyoTitles, string[] osakaTitles)
        => new(
            new WeatherWarningTargets(
                CreateGroup("東京", tokyoTitles),
                tokyoTitles.Length > 0
                    ? new Dictionary<LocationName, GeoCoordinate> { [new LocationName("東京")] = TokyoCoordinate }
                    : new Dictionary<LocationName, GeoCoordinate>()),
            CreateGroup("大阪", osakaTitles));

    private static LocationGroupedScheduleWarningTargets CreateGroup(string location, string[] titles)
        => new(titles.Length > 0
            ? new Dictionary<LocationName, ScheduleWarningTargets> { [new LocationName(location)] = new(titles.Select(CreateRainWarningTarget)) }
            : new Dictionary<LocationName, ScheduleWarningTargets>());

    private void SetupTokyoWeather(WeatherCondition weather)
        => _weatherMock.Setup(w => w.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>>
            {
                [TokyoCoordinate] = new Dictionary<DateOnly, WeatherCondition> { [ScheduleDate] = weather },
            });

    private static ScheduleWarningTarget CreateRainWarningTarget(string title)
    {
        var period = new SchedulePeriod(new ScheduleStartDate(ScheduleDate), ScheduleDate, new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var conditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
        });
        return new(new ScheduleTitle(title), period, DateWarningConditions.Create(period, conditions));
    }

    private WeatherWarningBatch CreateBatch()
        => new(
            new GetWeatherWarningTargetsUseCase(_targetQueryServiceMock.Object),
            new NotifyWeatherWarningsUseCase(_weatherMock.Object, _notifierMock.Object),
            _output);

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
    public async Task 警告する予定がある場合は通知し未登録の場所と照合が終わったことを出力する()
    {
        SetupSchedules(tokyoTitles: ["会議A", "会議B"], osakaTitles: ["会議C"]);
        SetupTokyoWeather(WeatherCondition.Rain);

        await CreateBatch().ExecuteAsync(Period);

        VerifyNotified(Times.Once());
        Assert.Equal(
            Lines(
            [
                "予定を取得しています...",
                .. BatchOutputFormatter.FormatUnregisteredLocations(new HashSet<LocationName> { new("大阪") }),
                // 場所の数ではなく、登録済みの場所にある予定の数
                "2件の予定を天気予報と照合しています...",
                MatchingFinished,
            ]),
            _output.ToString());
    }

    [Fact]
    public async Task 場所がすべて登録済みの場合は未登録の場所の見出しを出力しない()
    {
        SetupSchedules(tokyoTitles: ["会議A"], osakaTitles: []);
        SetupTokyoWeather(WeatherCondition.Rain);

        await CreateBatch().ExecuteAsync(Period);

        var heading = BatchOutputFormatter.FormatUnregisteredLocations(new HashSet<LocationName>())[0];
        Assert.DoesNotContain(heading, _output.ToString());
    }

    [Fact]
    public async Task 警告条件に合致した予定が無い場合は通知せず警告する場合と同じ文を出力する()
    {
        SetupSchedules(tokyoTitles: ["会議A"], osakaTitles: []);
        SetupTokyoWeather(WeatherCondition.Clear);

        await CreateBatch().ExecuteAsync(Period);

        VerifyNotified(Times.Never());
        Assert.Equal(
            Lines(
                "予定を取得しています...",
                "1件の予定を天気予報と照合しています...",
                MatchingFinished),
            _output.ToString());
    }

    [Fact]
    public async Task 対象の予定が無い場合は天気を取得せず通知もせずその旨を出力する()
    {
        SetupSchedules(tokyoTitles: [], osakaTitles: []);

        await CreateBatch().ExecuteAsync(Period);

        VerifyWeatherNotFetched();
        VerifyNotified(Times.Never());
        Assert.Equal(
            Lines(
                "予定を取得しています...",
                "場所と警告条件が設定された予定はありませんでした"),
            _output.ToString());
    }

    [Fact]
    public async Task 場所がすべて未登録の場合は天気を取得せず通知もせず未登録の場所を出力する()
    {
        SetupSchedules(tokyoTitles: [], osakaTitles: ["会議A"]);

        await CreateBatch().ExecuteAsync(Period);

        VerifyWeatherNotFetched();
        VerifyNotified(Times.Never());
        Assert.Equal(
            Lines(
            [
                "予定を取得しています...",
                .. BatchOutputFormatter.FormatUnregisteredLocations(new HashSet<LocationName> { new("大阪") }),
                "天気を確認できる予定はありませんでした",
            ]),
            _output.ToString());
    }

    // 時間のかかる取得を待っている間に、それまでの状態が見えるようにする
    [Fact]
    public async Task 予定と天気の取得を始める前にそれまでの状態が出力されている()
    {
        string? outputBeforeSchedules = null;
        string? outputBeforeWeather = null;
        _targetQueryServiceMock.Setup(s => s.GetAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()))
            .Callback(() => outputBeforeSchedules = _output.ToString())
            .ReturnsAsync(CreateSchedules(tokyoTitles: ["会議A"], osakaTitles: []));
        _weatherMock.Setup(w => w.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()))
            .Callback(() => outputBeforeWeather = _output.ToString())
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        await CreateBatch().ExecuteAsync(Period);

        Assert.NotNull(outputBeforeSchedules);
        Assert.EndsWith(Lines("予定を取得しています..."), outputBeforeSchedules);
        Assert.NotNull(outputBeforeWeather);
        Assert.EndsWith(Lines("1件の予定を天気予報と照合しています..."), outputBeforeWeather);
    }
}
