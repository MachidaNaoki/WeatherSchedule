using Domain;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class SchedulePeriodInputViewModelTests
{
    [Fact]
    public void 現在時刻が30分単位でない場合開始日時は次の30分単位に繰り上げられ終了日時はその1時間後になる()
    {
        var viewModel = SchedulePeriodInputViewModel.CreateDefault(new DateTime(2026, 11, 23, 10, 5, 0));

        Assert.Equal(new DateOnly(2026, 11, 23), viewModel.StartDate);
        Assert.Equal(10, viewModel.StartHour);
        Assert.Equal(30, viewModel.StartMinute);
        Assert.Equal(new DateOnly(2026, 11, 23), viewModel.EndDate);
        Assert.Equal(11, viewModel.EndHour);
        Assert.Equal(30, viewModel.EndMinute);
    }

    [Fact]
    public void 期間から生成すると開始終了日時と終日フラグが設定される()
    {
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)),
            new DateOnly(2026, 11, 24),
            new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30)));

        var viewModel = new SchedulePeriodInputViewModel(period);

        Assert.Equal(new DateOnly(2026, 11, 23), viewModel.StartDate);
        Assert.Equal(10, viewModel.StartHour);
        Assert.Equal(30, viewModel.StartMinute);
        Assert.Equal(new DateOnly(2026, 11, 24), viewModel.EndDate);
        Assert.Equal(11, viewModel.EndHour);
        Assert.Equal(30, viewModel.EndMinute);
        Assert.False(viewModel.IsAllDay);
    }

    [Fact]
    public void 時刻がnullの期間から生成するとIsAllDayがtrueになる()
    {
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)),
            new DateOnly(2026, 11, 24),
            new ScheduleTimeRange(null, null));

        var viewModel = new SchedulePeriodInputViewModel(period);

        Assert.True(viewModel.IsAllDay);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void IsAllDayの値に応じてTimeVisibleが反転する(bool isAllDay, bool expectedTimeVisible)
    {
        var viewModel = CreateTimedViewModel();

        viewModel.IsAllDay = isAllDay;

        Assert.Equal(expectedTimeVisible, viewModel.TimeVisible);
    }

    [Fact]
    public void 開始時刻を変更するとChangedイベントが発火する()
    {
        var viewModel = CreateTimedViewModel();
        var raised = false;
        viewModel.Changed += (_, _) => raised = true;

        viewModel.StartHour = 14;

        Assert.True(raised);
    }

    [Fact]
    public void 終日の場合BuildPeriodは時刻を持たない期間を返す()
    {
        var viewModel = CreateTimedViewModel();
        viewModel.IsAllDay = true;

        var result = viewModel.BuildPeriod();
        var period = Assert.IsType<SchedulePeriod>(result.Value);

        Assert.Equal(new DateOnly(2026, 11, 23), period.StartDate.Value);
        Assert.Equal(new DateOnly(2026, 11, 23), period.EndDate);
        Assert.True(period.TimeRange.IsAllDay);
    }

    [Fact]
    public void 時刻指定の場合BuildPeriodは入力した日時を持つ期間を返す()
    {
        var viewModel = CreateTimedViewModel();

        var result = viewModel.BuildPeriod();
        var period = Assert.IsType<SchedulePeriod>(result.Value);

        Assert.Equal(new DateOnly(2026, 11, 23), period.StartDate.Value);
        Assert.Equal(new DateOnly(2026, 11, 23), period.EndDate);
        Assert.Equal(new TimeOnly(10, 30), period.TimeRange.StartTime);
        Assert.Equal(new TimeOnly(11, 30), period.TimeRange.EndTime);
    }


    [Fact]
    public void 時刻指定で終了が開始より前の場合BuildPeriodはStartAfterEndで失敗する()
    {
        var viewModel = CreateTimedViewModel();
        viewModel.EndHour = 10;
        viewModel.EndMinute = 0;

        Assert.True(viewModel.BuildPeriod() is SchedulePeriodStartAfterEnd);
    }

    [Fact]
    public void 終日で開始日が終了日より後の場合BuildPeriodはStartAfterEndで失敗する()
    {
        var viewModel = CreateTimedViewModel();
        viewModel.IsAllDay = true;
        viewModel.StartDate = new DateOnly(2026, 11, 24);

        Assert.True(viewModel.BuildPeriod() is SchedulePeriodStartAfterEnd);
    }


    private static SchedulePeriodInputViewModel CreateTimedViewModel()
    {
        return new SchedulePeriodInputViewModel(new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)),
            new DateOnly(2026, 11, 23),
            new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30))));
    }
}
