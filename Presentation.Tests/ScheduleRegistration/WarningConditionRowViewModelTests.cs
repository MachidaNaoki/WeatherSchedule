using System.ComponentModel;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class WarningConditionRowViewModelTests
{
    private static readonly IReadOnlyDictionary<DateOnly, WeatherCondition> EmptyWeathersByDate = new Dictionary<DateOnly, WeatherCondition>();
    private static readonly Action<WarningConditionRowViewModel> NoOpRow = _ => { };
    private static readonly Action NoOp = () => { };

    private static SchedulePeriodInputViewModel CreatePeriod(DateOnly startDate)
    {
        return new SchedulePeriodInputViewModel(new SchedulePeriod(
            new ScheduleStartDate(startDate),
            startDate,
            new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0))));
    }

    private static SchedulePeriodInputViewModel CreateDefaultPeriod() => CreatePeriod(new DateOnly(2026, 11, 23));

    [Fact]
    public void Offsetと天気を渡して生成すると指定した値が設定される()
    {
        var viewModel = new WarningConditionRowViewModel(CreateDefaultPeriod(), EmptyWeathersByDate, NoOpRow, NoOp, new DayOffset(-3), new[] { WeatherCondition.Rain, WeatherCondition.Snow });

        Assert.Equal(new DayOffset(-3), viewModel.Offset);
        Assert.True(viewModel.WeatherCheck(WeatherCondition.Rain).IsChecked);
        Assert.True(viewModel.WeatherCheck(WeatherCondition.Snow).IsChecked);
        Assert.False(viewModel.WeatherCheck(WeatherCondition.Clear).IsChecked);
        Assert.Equal(new HashSet<WeatherCondition> { WeatherCondition.Rain, WeatherCondition.Snow }, viewModel.Conditions);
    }

    [Fact]
    public void WeatherChecksは全ての天気をenumの定義順に持つ()
    {
        var viewModel = new WarningConditionRowViewModel(CreateDefaultPeriod(), EmptyWeathersByDate, NoOpRow, NoOp);

        Assert.Equal(Enum.GetValues<WeatherCondition>(), viewModel.WeatherChecks.Select(check => check.Weather));
    }

    [Fact]
    public void WeatherChecksの天気にチェックを付けるとConditionsに追加される()
    {
        var viewModel = new WarningConditionRowViewModel(CreateDefaultPeriod(), EmptyWeathersByDate, NoOpRow, NoOp);

        viewModel.WeatherCheck(WeatherCondition.Rain).IsChecked = true;

        Assert.Equal(new HashSet<WeatherCondition> { WeatherCondition.Rain }, viewModel.Conditions);
    }

    [Fact]
    public void DeleteButtonClickedCommandを実行すると自身を引数にコールバックが呼ばれる()
    {
        WarningConditionRowViewModel? deletedRow = null;
        var viewModel = new WarningConditionRowViewModel(CreateDefaultPeriod(), EmptyWeathersByDate, row => deletedRow = row, NoOp);

        viewModel.DeleteButtonClickedCommand.Execute(null);

        Assert.Same(viewModel, deletedRow);
    }

    [Fact]
    public void Offsetを変更すると注入されたオフセット変更の関数オブジェクトが呼ばれる()
    {
        var fireCount = 0;
        var viewModel = new WarningConditionRowViewModel(CreateDefaultPeriod(), EmptyWeathersByDate, NoOpRow, () => fireCount++);

        viewModel.Offset = new DayOffset(3);

        Assert.Equal(1, fireCount);
    }

    [Fact]
    public void JudgmentDateはOffsetと期間入力の開始日から計算される()
    {
        var period = CreatePeriod(new DateOnly(2026, 11, 23));
        var viewModel = new WarningConditionRowViewModel(period, EmptyWeathersByDate, NoOpRow, NoOp, new DayOffset(3));

        Assert.Equal(new WarningJudgmentDate(new DateOnly(2026, 11, 26)), viewModel.JudgmentDate);
    }

    [Fact]
    public void 期間入力の開始日が変更されるとJudgmentDateも更新される()
    {
        var period = CreatePeriod(new DateOnly(2026, 11, 23));
        var viewModel = new WarningConditionRowViewModel(period, EmptyWeathersByDate, NoOpRow, NoOp, new DayOffset(3));

        period.StartDate = new DateOnly(2026, 12, 1);

        Assert.Equal(new WarningJudgmentDate(new DateOnly(2026, 12, 4)), viewModel.JudgmentDate);
    }

    [Fact]
    public void JudgmentDateWeatherはJudgmentDateに対応する天気を返す()
    {
        var period = CreatePeriod(new DateOnly(2026, 11, 23));
        var weathersByDate = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 26)] = WeatherCondition.Rain };
        var viewModel = new WarningConditionRowViewModel(period, weathersByDate, NoOpRow, NoOp, new DayOffset(3));

        Assert.Equal(WeatherCondition.Rain, viewModel.JudgmentDateWeather);
    }

    [Fact]
    public void JudgmentDateの天気が無い場合JudgmentDateWeatherはnullを返す()
    {
        var viewModel = new WarningConditionRowViewModel(CreateDefaultPeriod(), EmptyWeathersByDate, NoOpRow, NoOp);

        Assert.Null(viewModel.JudgmentDateWeather);
    }

    [Fact]
    public void weathersByDateのPropertyChangedが発火するとJudgmentDateWeatherのPropertyChangedも発火する()
    {
        var weathersMock = new Mock<IReadOnlyDictionary<DateOnly, WeatherCondition>>();
        var notifyMock = weathersMock.As<INotifyPropertyChanged>();
        var viewModel = new WarningConditionRowViewModel(CreateDefaultPeriod(), weathersMock.Object, NoOpRow, NoOp);
        var raisedPropertyNames = new List<string?>();
        viewModel.PropertyChanged += (_, e) => raisedPropertyNames.Add(e.PropertyName);

        notifyMock.Raise(n => n.PropertyChanged += null, notifyMock.Object, new PropertyChangedEventArgs(null));

        Assert.Contains(nameof(WarningConditionRowViewModel.JudgmentDateWeather), raisedPropertyNames);
    }
}
