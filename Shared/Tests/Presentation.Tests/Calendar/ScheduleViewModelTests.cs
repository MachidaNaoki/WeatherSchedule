using Application;
using Domain;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class ScheduleViewModelTests
{
    private static ColumnHeaderViewModel CreateColumnHeader(DateOnly firstDay)
    {
        return new ColumnHeaderViewModel(TimeProvider.System) { FirstDay = firstDay };
    }

    private static ScheduleSummary CreateScheduleSummary(string? title, DateOnly startDate, TimeOnly? startTime, DateOnly endDate, TimeOnly? endTime, string scheduleId, WeatherWarningReason? warningReason = null)
    {
        return new ScheduleSummary(title is null ? null : new ScheduleTitle(title), new SchedulePeriod(new ScheduleStartDate(startDate), endDate, new ScheduleTimeRange(startTime, endTime)), new ScheduleId(scheduleId), warningReason);
    }

    // 11/23の予定を、渡した天気がすべて警告条件に合致した状態で作る。WeatherWarningReasonはDomainの外から作れないため、警告条件の判定で作る
    private static ScheduleViewModel CreateWarnedViewModel(Dictionary<DateOnly, WeatherCondition> triggeredWeathers)
    {
        var startDate = new DateOnly(2026, 11, 23);
        var period = new SchedulePeriod(new ScheduleStartDate(startDate), startDate, new ScheduleTimeRange(null, null));
        var warningConditions = new WeatherWarningConditions(triggeredWeathers.ToDictionary(
            pair => new DayOffset(pair.Key.DayNumber - startDate.DayNumber),
            pair => new WarningConditionSet(new[] { pair.Value })));
        var reason = DateWarningConditions.Create(period, warningConditions).FindWarningReason(triggeredWeathers);
        Assert.NotNull(reason);

        var schedule = CreateScheduleSummary("会議", startDate, null, startDate, null, "event-id", reason);
        return new ScheduleViewModel(schedule, CreateColumnHeader(startDate), _ => Task.CompletedTask);
    }

    [Fact]
    public void タイトルがそのまま公開される()
    {
        var schedule = CreateScheduleSummary("会議", new DateOnly(2026, 11, 23), null, new DateOnly(2026, 11, 23), null, "event-id");
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new ScheduleViewModel(schedule, columnHeader, _ => Task.CompletedTask);

        Assert.Equal("会議", viewModel.Title);
    }

    [Fact]
    public void タイトル無しの場合はタイトルなしと表示される()
    {
        var schedule = CreateScheduleSummary(null, new DateOnly(2026, 11, 23), null, new DateOnly(2026, 11, 23), null, "event-id");
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new ScheduleViewModel(schedule, columnHeader, _ => Task.CompletedTask);

        Assert.Equal("（タイトルなし）", viewModel.Title);
    }

    [Fact]
    public void 表示範囲内の1日のスケジュールは開始列0スパン1になる()
    {
        var schedule = CreateScheduleSummary("会議", new DateOnly(2026, 11, 23), null, new DateOnly(2026, 11, 23), null, "event-id");
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new ScheduleViewModel(schedule, columnHeader, _ => Task.CompletedTask);

        Assert.Equal(0, viewModel.StartColumnIndex);
        Assert.Equal(1, viewModel.ColumnSpan);
    }

    [Fact]
    public void 先頭日より後に開始するスケジュールは開始列がその日数分ずれる()
    {
        var schedule = CreateScheduleSummary("会議", new DateOnly(2026, 11, 25), null, new DateOnly(2026, 11, 25), null, "event-id");
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new ScheduleViewModel(schedule, columnHeader, _ => Task.CompletedTask);

        Assert.Equal(2, viewModel.StartColumnIndex);
        Assert.Equal(1, viewModel.ColumnSpan);
    }

    [Fact]
    public void 複数日に跨るスケジュールはスパンが日数分になる()
    {
        var schedule = CreateScheduleSummary("出張", new DateOnly(2026, 11, 24), null, new DateOnly(2026, 11, 26), null, "event-id");
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new ScheduleViewModel(schedule, columnHeader, _ => Task.CompletedTask);

        Assert.Equal(1, viewModel.StartColumnIndex);
        Assert.Equal(3, viewModel.ColumnSpan);
    }

    [Fact]
    public void 表示開始日より前に開始するスケジュールは開始列0にクランプされる()
    {
        var schedule = CreateScheduleSummary("出張", new DateOnly(2026, 11, 20), null, new DateOnly(2026, 11, 24), null, "event-id");
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new ScheduleViewModel(schedule, columnHeader, _ => Task.CompletedTask);

        Assert.Equal(0, viewModel.StartColumnIndex);
        Assert.Equal(2, viewModel.ColumnSpan);
    }

    [Fact]
    public void 表示終了日より後まで続くスケジュールは表示最終列までにクランプされる()
    {
        var schedule = CreateScheduleSummary("出張", new DateOnly(2026, 11, 28), null, new DateOnly(2026, 12, 5), null, "event-id");
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new ScheduleViewModel(schedule, columnHeader, _ => Task.CompletedTask);

        Assert.Equal(5, viewModel.StartColumnIndex);
        Assert.Equal(2, viewModel.ColumnSpan);
    }

    [Fact]
    public void 終日のスケジュールは日付のみで列が計算される()
    {
        var schedule = CreateScheduleSummary("出張", new DateOnly(2026, 11, 24), null, new DateOnly(2026, 11, 25), null, "event-id");
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new ScheduleViewModel(schedule, columnHeader, _ => Task.CompletedTask);

        Assert.Equal(1, viewModel.StartColumnIndex);
        Assert.Equal(2, viewModel.ColumnSpan);
    }

    [Fact]
    public void 開始日と終了日が異なり終了時刻が0時の場合は前日終了と見なされる()
    {
        var schedule = CreateScheduleSummary("出張", new DateOnly(2026, 11, 24), new TimeOnly(9, 0), new DateOnly(2026, 11, 26), new TimeOnly(0, 0), "event-id");
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new ScheduleViewModel(schedule, columnHeader, _ => Task.CompletedTask);

        Assert.Equal(1, viewModel.StartColumnIndex);
        Assert.Equal(2, viewModel.ColumnSpan);
    }

    [Fact]
    public void 警告理由があればHasWeatherWarningがtrueになりWarningTooltipは合致した日と天気を日付順に表示する()
    {
        // 日付の逆順に渡し、渡した順ではなく日付順に並べることを確かめる
        var viewModel = CreateWarnedViewModel(new()
        {
            [new DateOnly(2026, 11, 23)] = WeatherCondition.Snow,
            [new DateOnly(2026, 11, 22)] = WeatherCondition.Rain,
        });

        Assert.True(viewModel.HasWeatherWarning);
        Assert.Equal("警告の理由: 11/22(日) 雨, 11/23(月) 雪", viewModel.WarningTooltip);
    }

    [Fact]
    public void 警告理由が無ければHasWeatherWarningがfalseになりWarningTooltipがnullになる()
    {
        var schedule = CreateScheduleSummary("会議", new DateOnly(2026, 11, 23), null, new DateOnly(2026, 11, 23), null, "event-id", warningReason: null);
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new ScheduleViewModel(schedule, columnHeader, _ => Task.CompletedTask);

        Assert.False(viewModel.HasWeatherWarning);
        Assert.Null(viewModel.WarningTooltip);
    }

    [Theory]
    [InlineData(WeatherCondition.Clear, "晴れ")]
    [InlineData(WeatherCondition.PartlyCloudy, "晴れ時々曇り")]
    [InlineData(WeatherCondition.Cloudy, "曇り")]
    [InlineData(WeatherCondition.Fog, "霧")]
    [InlineData(WeatherCondition.Rain, "雨")]
    [InlineData(WeatherCondition.Snow, "雪")]
    [InlineData(WeatherCondition.Thunderstorm, "雷雨")]
    public void WarningTooltipは天気を日本語の名前で表示する(WeatherCondition weather, string expectedName)
    {
        var viewModel = CreateWarnedViewModel(new() { [new DateOnly(2026, 11, 23)] = weather });

        Assert.Equal($"警告の理由: 11/23(月) {expectedName}", viewModel.WarningTooltip);
    }

    [Fact]
    public async Task EditRequestedCommand実行で渡された関数オブジェクトにScheduleIdを渡して呼び出す()
    {
        var schedule = CreateScheduleSummary("会議", new DateOnly(2026, 11, 23), null, new DateOnly(2026, 11, 23), null, "event-id");
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        ScheduleId? capturedId = null;
        var viewModel = new ScheduleViewModel(schedule, columnHeader, id =>
        {
            capturedId = id;
            return Task.CompletedTask;
        });

        await viewModel.EditRequestedCommand.ExecuteAsync(null);

        Assert.Equal(new ScheduleId("event-id"), capturedId);
    }
}
