using Application;
using Domain;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class RegisteredLocationGroupViewModelTests
{
    private static ColumnHeaderViewModel CreateColumnHeader(DateOnly firstDay)
    {
        return new ColumnHeaderViewModel(TimeProvider.System) { FirstDay = firstDay };
    }

    private static ScheduleSummary CreateScheduleSummary(string title, DateOnly startDate, DateOnly endDate, string scheduleId)
    {
        return new ScheduleSummary(new ScheduleTitle(title), new SchedulePeriod(new ScheduleStartDate(startDate), endDate, new ScheduleTimeRange(null, null)), new ScheduleId(scheduleId));
    }

    [Fact]
    public void 場所名がそのまま公開される()
    {
        var group = new RegisteredLocationWeatherSchedules(new LocationName("東京"), new List<ScheduleSummary>(), new Dictionary<DateOnly, WeatherCondition>());
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new RegisteredLocationGroupViewModel(group, columnHeader, _ => Task.CompletedTask);

        Assert.Equal("東京", viewModel.LocationName);
    }

    [Fact]
    public void スケジュールのリストが列ヘッダーVMを反映したScheduleViewModelのリストとして公開される()
    {
        var schedules = new List<ScheduleSummary>
        {
            CreateScheduleSummary("会議A", new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), "event-id-1"),
            CreateScheduleSummary("会議B", new DateOnly(2026, 11, 25), new DateOnly(2026, 11, 25), "event-id-2"),
        };
        var group = new RegisteredLocationWeatherSchedules(new LocationName("東京"), schedules, new Dictionary<DateOnly, WeatherCondition>());
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new RegisteredLocationGroupViewModel(group, columnHeader, _ => Task.CompletedTask);

        Assert.Equal(2, viewModel.Schedules.Count);
        Assert.Equal("会議A", viewModel.Schedules[0].Title);
        Assert.Equal(0, viewModel.Schedules[0].StartColumnIndex);
        Assert.Equal("会議B", viewModel.Schedules[1].Title);
        Assert.Equal(2, viewModel.Schedules[1].StartColumnIndex);
    }

    [Fact]
    public void 天気情報が無い日付のWeathersはnullになる()
    {
        var group = new RegisteredLocationWeatherSchedules(new LocationName("東京"), new List<ScheduleSummary>(), new Dictionary<DateOnly, WeatherCondition>());
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new RegisteredLocationGroupViewModel(group, columnHeader, _ => Task.CompletedTask);

        Assert.Equal(7, viewModel.Weathers.Count);
        Assert.All(viewModel.Weathers, weather => Assert.Null(weather));
    }

    [Fact]
    public void Weathersは列ヘッダーVMの日付に対応する天気をその日付の列位置に公開する()
    {
        var weathers = new Dictionary<DateOnly, WeatherCondition>
        {
            [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain,
            [new DateOnly(2026, 11, 25)] = WeatherCondition.Clear,
        };
        var group = new RegisteredLocationWeatherSchedules(new LocationName("東京"), new List<ScheduleSummary>(), weathers);
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));

        var viewModel = new RegisteredLocationGroupViewModel(group, columnHeader, _ => Task.CompletedTask);

        Assert.Equal(WeatherCondition.Rain, viewModel.Weathers[0]);
        Assert.Null(viewModel.Weathers[1]);
        Assert.Equal(WeatherCondition.Clear, viewModel.Weathers[2]);
        Assert.Null(viewModel.Weathers[3]);
    }

    [Fact]
    public async Task 子ScheduleVMのEditRequestedCommand実行で渡された関数オブジェクトがそのまま呼び出される()
    {
        var schedules = new List<ScheduleSummary>
        {
            CreateScheduleSummary("会議", new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), "event-id"),
        };
        var group = new RegisteredLocationWeatherSchedules(new LocationName("東京"), schedules, new Dictionary<DateOnly, WeatherCondition>());
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        ScheduleId? capturedId = null;
        var viewModel = new RegisteredLocationGroupViewModel(group, columnHeader, id =>
        {
            capturedId = id;
            return Task.CompletedTask;
        });

        await viewModel.Schedules[0].EditRequestedCommand.ExecuteAsync(null);

        Assert.Equal(new ScheduleId("event-id"), capturedId);
    }
}
