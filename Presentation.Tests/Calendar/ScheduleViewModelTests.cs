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

    private static ScheduleSummary CreateScheduleSummary(string? title, DateOnly startDate, TimeOnly? startTime, DateOnly endDate, TimeOnly? endTime, string scheduleId, bool hasWeatherWarning = false)
    {
        return new ScheduleSummary(title is null ? null : new ScheduleTitle(title), new SchedulePeriod(new ScheduleStartDate(startDate), endDate, new ScheduleTimeRange(startTime, endTime)), new ScheduleId(scheduleId), hasWeatherWarning);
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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HasWeatherWarningがそのまま公開される(bool hasWeatherWarning)
    {
        var schedule = CreateScheduleSummary("会議", new DateOnly(2026, 11, 23), null, new DateOnly(2026, 11, 23), null, "event-id", hasWeatherWarning);
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new ScheduleViewModel(schedule, columnHeader, _ => Task.CompletedTask);

        Assert.Equal(hasWeatherWarning, viewModel.HasWeatherWarning);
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
