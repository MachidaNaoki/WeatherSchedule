using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class WarningConditionTableViewModelTests
{
    private static WarningConditionTableViewModel CreateTable(SchedulePeriodInputViewModel period)
    {
        var repositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        repositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>());
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));
        return new WarningConditionTableViewModel(period, weathers);
    }

    private static SchedulePeriodInputViewModel CreatePeriod(DateOnly startDate)
    {
        return new SchedulePeriodInputViewModel(new SchedulePeriod(
            new ScheduleStartDate(startDate),
            startDate,
            new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0))));
    }

    private static void AddRow(WarningConditionTableViewModel table, int offset)
    {
        table.AddWarningConditionRowButtonClickedCommand.Execute(null);
        table.WarningConditionRows[^1].Offset = new DayOffset(offset);
    }

    [Fact]
    public void 行を追加するとオフセット変更イベントが発火し行が1つ増える()
    {
        var table = CreateTable(CreatePeriod(new DateOnly(2026, 11, 23)));
        var fireCount = 0;
        table.OffsetsChanged += (_, _) => fireCount++;

        table.AddWarningConditionRowButtonClickedCommand.Execute(null);

        Assert.Single(table.WarningConditionRows);
        Assert.Equal(1, fireCount);
    }

    [Fact]
    public void 行のOffsetを変更するとオフセット変更イベントが発火する()
    {
        var table = CreateTable(CreatePeriod(new DateOnly(2026, 11, 23)));
        table.AddWarningConditionRowButtonClickedCommand.Execute(null);
        var fireCount = 0;
        table.OffsetsChanged += (_, _) => fireCount++;

        table.WarningConditionRows[0].Offset = new DayOffset(2);

        Assert.Equal(1, fireCount);
    }

    [Fact]
    public void 行を削除するとオフセット変更イベントが発火し行が除かれる()
    {
        var table = CreateTable(CreatePeriod(new DateOnly(2026, 11, 23)));
        table.AddWarningConditionRowButtonClickedCommand.Execute(null);
        var row = table.WarningConditionRows[0];
        var fireCount = 0;
        table.OffsetsChanged += (_, _) => fireCount++;

        row.DeleteButtonClickedCommand.Execute(null);

        Assert.Empty(table.WarningConditionRows);
        Assert.Equal(1, fireCount);
    }

    [Fact]
    public void JudgmentDatesは各行の開始日とOffsetから求めた判定日を行の順で返す()
    {
        var table = CreateTable(CreatePeriod(new DateOnly(2026, 11, 23)));
        AddRow(table, -1);
        AddRow(table, 2);

        Assert.Equal(
            new List<DateOnly> { new(2026, 11, 22), new(2026, 11, 25) },
            table.JudgmentDates);
    }

    [Fact]
    public void 期間入力の開始日を変更してもオフセット変更イベントは発火しない()
    {
        var period = CreatePeriod(new DateOnly(2026, 11, 23));
        var table = CreateTable(period);
        AddRow(table, 1);
        var fireCount = 0;
        table.OffsetsChanged += (_, _) => fireCount++;

        period.StartDate = new DateOnly(2026, 12, 1);

        Assert.Equal(0, fireCount);
    }

    [Fact]
    public void BuildWarningConditionsは成功し条件が空の行を含めない()
    {
        var table = CreateTable(CreatePeriod(new DateOnly(2026, 11, 23)));
        AddRow(table, 1);
        table.WarningConditionRows[0].WeatherCheck(WeatherCondition.Rain).IsChecked = true;
        AddRow(table, 2);

        var result = table.BuildWarningConditions();
        var warningConditions = Assert.IsType<WeatherWarningConditions>(result.Value);

        Assert.Single(warningConditions.Conditions);
        Assert.True(warningConditions.Conditions.ContainsKey(new DayOffset(1)));
    }

    [Fact]
    public void BuildWarningConditionsは同じOffsetの条件行が複数あるとDuplicateOffsetで失敗する()
    {
        var table = CreateTable(CreatePeriod(new DateOnly(2026, 11, 23)));
        AddRow(table, 0);
        table.WarningConditionRows[0].WeatherCheck(WeatherCondition.Rain).IsChecked = true;
        AddRow(table, 0);
        table.WarningConditionRows[1].WeatherCheck(WeatherCondition.Snow).IsChecked = true;

        var result = table.BuildWarningConditions();

        Assert.True(result is WarningConditionInputDuplicateOffset);
    }

    [Fact]
    public void BuildWarningConditionsは同じOffsetでも条件が空の行は重複に数えない()
    {
        var table = CreateTable(CreatePeriod(new DateOnly(2026, 11, 23)));
        AddRow(table, 0);
        table.WarningConditionRows[0].WeatherCheck(WeatherCondition.Rain).IsChecked = true;
        AddRow(table, 0);

        var result = table.BuildWarningConditions();

        Assert.True(Assert.IsType<WeatherWarningConditions>(result.Value).Conditions.ContainsKey(new DayOffset(0)));
    }

    [Fact]
    public void BuildWarningConditionsは条件が空の行だけだとEmptyを返す()
    {
        var table = CreateTable(CreatePeriod(new DateOnly(2026, 11, 23)));
        AddRow(table, 0);
        AddRow(table, 1);

        var result = table.BuildWarningConditions();

        Assert.IsType<EmptyWeatherWarningConditions>(result.Value);
    }

    [Fact]
    public void LoadWarningConditionsに警告条件無しのnullを渡すと行を作らない()
    {
        var table = CreateTable(CreatePeriod(new DateOnly(2026, 11, 23)));

        table.LoadWarningConditions(null);

        Assert.Empty(table.WarningConditionRows);
    }

    [Fact]
    public void LoadWarningConditionsに警告条件を渡すとOffsetと天気ごとに行を作る()
    {
        var table = CreateTable(CreatePeriod(new DateOnly(2026, 11, 23)));
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
            [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Snow, WeatherCondition.Thunderstorm }),
        });

        table.LoadWarningConditions(warningConditions);

        Assert.Equal(2, table.WarningConditionRows.Count);
        var rowsByOffset = table.WarningConditionRows.ToDictionary(row => row.Offset);
        Assert.True(rowsByOffset[new DayOffset(-1)].Conditions.SetEquals(new[] { WeatherCondition.Rain }));
        Assert.True(rowsByOffset[new DayOffset(0)].Conditions.SetEquals(new[] { WeatherCondition.Snow, WeatherCondition.Thunderstorm }));
    }
}
