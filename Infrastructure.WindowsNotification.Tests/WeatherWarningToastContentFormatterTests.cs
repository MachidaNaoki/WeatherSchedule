using Application;
using Domain;

namespace Infrastructure.Tests;

public class WeatherWarningToastContentFormatterTests
{
    private static readonly SchedulePeriod DefaultPeriod =
        new(new ScheduleStartDate(new DateOnly(2026, 12, 8)), new DateOnly(2026, 12, 8), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));

    // WeatherWarningReasonはDomainの外から作れないため、警告条件の判定で作る
    private static WeatherWarningReason CreateReason(
        SchedulePeriod period, Dictionary<DayOffset, WeatherCondition> conditions, Dictionary<DateOnly, WeatherCondition> weathers)
    {
        var warningConditions = new WeatherWarningConditions(conditions.ToDictionary(
            pair => pair.Key, pair => new WarningConditionSet(new[] { pair.Value })));
        var reason = DateWarningConditions.Create(period, warningConditions).FindWarningReason(weathers);
        Assert.NotNull(reason);
        return reason;
    }

    // 期間の開始日の前日に雨が降った、という警告理由
    private static WeatherWarningReason RainOnPreviousDay(SchedulePeriod period)
        => CreateReason(
            period,
            new Dictionary<DayOffset, WeatherCondition> { [new DayOffset(-1)] = WeatherCondition.Rain },
            new Dictionary<DateOnly, WeatherCondition> { [period.StartDate.Value.AddDays(-1)] = WeatherCondition.Rain });

    private static WeatherWarningNotification CreateNotification(
        ScheduleTitle? title, SchedulePeriod? period = null, LocationName? location = null, WeatherWarningReason? reason = null)
    {
        var actualPeriod = period ?? DefaultPeriod;
        return new(title, actualPeriod, location ?? new LocationName("東京"), reason ?? RainOnPreviousDay(actualPeriod));
    }

    [Fact]
    public void タイトルの行は天気警告にタイトルを付けたものになる()
    {
        var content = WeatherWarningToastContentFormatter.Format(CreateNotification(new ScheduleTitle("会議A")));

        Assert.Equal("天気警告: 会議A", content.Title);
    }

    [Fact]
    public void タイトルが無い場合はタイトルなしと表示する()
    {
        var content = WeatherWarningToastContentFormatter.Format(CreateNotification(null));

        Assert.Equal("天気警告: (タイトルなし)", content.Title);
    }

    [Theory]
    // 1日・時刻あり(時は0埋めしない)
    [InlineData("2026-12-08", "2026-12-08", "09:00", "11:00", "12/8(火) 9:00〜11:00 東京")]
    // 複数日・時刻あり
    [InlineData("2026-12-08", "2026-12-09", "10:00", "11:00", "12/8(火) 10:00〜12/9(水) 11:00 東京")]
    // 1日・終日
    [InlineData("2026-12-08", "2026-12-08", null, null, "12/8(火) 終日 東京")]
    // 複数日・終日(終了日は最終日を含む)
    [InlineData("2026-12-08", "2026-12-10", null, null, "12/8(火)〜12/10(木) 東京")]
    public void 予定の行は期間と場所を表示する(string startDate, string endDate, string? startTime, string? endTime, string expected)
    {
        var period = new SchedulePeriod(
            new ScheduleStartDate(DateOnly.Parse(startDate)),
            DateOnly.Parse(endDate),
            new ScheduleTimeRange(
                startTime is null ? null : TimeOnly.Parse(startTime),
                endTime is null ? null : TimeOnly.Parse(endTime)));

        var content = WeatherWarningToastContentFormatter.Format(
            CreateNotification(new ScheduleTitle("会議A"), period, new LocationName("東京")));

        Assert.Equal(expected, content.Schedule);
    }

    [Fact]
    public void 警告理由は見出しに続けて合致した日と天気を表示する()
    {
        var content = WeatherWarningToastContentFormatter.Format(CreateNotification(new ScheduleTitle("会議A")));

        Assert.Equal("警告の理由: 12/7(月) 雨", content.Reason);
    }

    [Theory]
    [InlineData(2, "警告の理由: 12/7(月) 雨 ほか1日")] // 境界値: 残りが1日
    [InlineData(3, "警告の理由: 12/6(日) 曇り ほか2日")]
    public void 合致した日が複数ある場合は最も早い日と残りの日数を表示する(int triggeredDays, string expected)
    {
        // 最も早い日を最後に入れておき、入れた順ではなく日付で選ぶことを確かめる
        var triggered = new (int Offset, WeatherCondition Weather)[]
        {
            (0, WeatherCondition.Snow),
            (-1, WeatherCondition.Rain),
            (-2, WeatherCondition.Cloudy),
        }.Take(triggeredDays).ToList();
        var reason = CreateReason(
            DefaultPeriod,
            triggered.ToDictionary(day => new DayOffset(day.Offset), day => day.Weather),
            triggered.ToDictionary(day => DefaultPeriod.StartDate.Value.AddDays(day.Offset), day => day.Weather));

        var content = WeatherWarningToastContentFormatter.Format(CreateNotification(new ScheduleTitle("会議A"), reason: reason));

        Assert.Equal(expected, content.Reason);
    }

    [Theory]
    [InlineData(WeatherCondition.Clear, "晴れ")]
    [InlineData(WeatherCondition.PartlyCloudy, "晴れ時々曇り")]
    [InlineData(WeatherCondition.Cloudy, "曇り")]
    [InlineData(WeatherCondition.Fog, "霧")]
    [InlineData(WeatherCondition.Rain, "雨")]
    [InlineData(WeatherCondition.Snow, "雪")]
    [InlineData(WeatherCondition.Thunderstorm, "雷雨")]
    public void 天気は日本語の名前で表示する(WeatherCondition weather, string expectedName)
    {
        var reason = CreateReason(
            DefaultPeriod,
            new Dictionary<DayOffset, WeatherCondition> { [new DayOffset(0)] = weather },
            new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 8)] = weather });

        var content = WeatherWarningToastContentFormatter.Format(CreateNotification(new ScheduleTitle("会議A"), reason: reason));

        Assert.Equal($"警告の理由: 12/8(火) {expectedName}", content.Reason);
    }
}
