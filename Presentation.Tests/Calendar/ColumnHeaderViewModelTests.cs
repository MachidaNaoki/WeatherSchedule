using System.Globalization;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class ColumnHeaderViewModelTests
{
    [Fact]
    public void FirstDayからDisplayDayCount分の日付がDatesに公開される()
    {
        var viewModel = new ColumnHeaderViewModel(TimeProvider.System) { FirstDay = new DateOnly(2026, 11, 23) };

        var expected = Enumerable.Range(0, viewModel.DisplayDayCount)
            .Select(offset => viewModel.FirstDay.AddDays(offset))
            .ToList();
        Assert.Equal(expected, viewModel.Dates);
    }

    [Fact]
    public void FirstDayからDisplayDayCount分の日付文字列がDateLabelsに公開される()
    {
        var viewModel = new ColumnHeaderViewModel(TimeProvider.System) { FirstDay = new DateOnly(2026, 11, 23) };

        var expected = Enumerable.Range(0, viewModel.DisplayDayCount)
            .Select(offset => viewModel.FirstDay.AddDays(offset).ToString("M/d(ddd)", new CultureInfo("ja-JP")))
            .ToList();
        Assert.Equal(expected, viewModel.DateLabels);
    }

    [Fact]
    public void FirstDayを変更するとDatesとDateLabelsも変更後の日付になる()
    {
        var viewModel = new ColumnHeaderViewModel(TimeProvider.System) { FirstDay = new DateOnly(2026, 11, 23) };

        viewModel.FirstDay = new DateOnly(2026, 12, 1);

        Assert.Equal(new DateOnly(2026, 12, 1), viewModel.Dates[0]);
        Assert.Equal("12/1(火)", viewModel.DateLabels[0]);
    }

    [Fact]
    public void FirstDayを変更するとPropertyChangedイベントが発火する()
    {
        var viewModel = new ColumnHeaderViewModel(TimeProvider.System) { FirstDay = new DateOnly(2026, 11, 23) };
        var raisedPropertyNames = new List<string?>();
        viewModel.PropertyChanged += (_, e) => raisedPropertyNames.Add(e.PropertyName);

        viewModel.FirstDay = new DateOnly(2026, 12, 1);

        Assert.Contains(nameof(ColumnHeaderViewModel.FirstDay), raisedPropertyNames);
    }

    [Fact]
    public void MoveToPreviousWeekCommandで先頭日が7日前になる()
    {
        var viewModel = new ColumnHeaderViewModel(TimeProvider.System) { FirstDay = new DateOnly(2026, 11, 23) };

        viewModel.MoveToPreviousWeekCommand.Execute(null);

        Assert.Equal(new DateOnly(2026, 11, 16), viewModel.FirstDay);
    }

    [Fact]
    public void MoveToPreviousDayCommandで先頭日が1日前になる()
    {
        var viewModel = new ColumnHeaderViewModel(TimeProvider.System) { FirstDay = new DateOnly(2026, 11, 23) };

        viewModel.MoveToPreviousDayCommand.Execute(null);

        Assert.Equal(new DateOnly(2026, 11, 22), viewModel.FirstDay);
    }

    [Fact]
    public void MoveToTodayCommandで先頭日が実行時点の当日になる()
    {
        var viewModel = new ColumnHeaderViewModel(TestTimeProvider.At(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.FromHours(9)))) { FirstDay = new DateOnly(2026, 11, 23) };

        viewModel.MoveToTodayCommand.Execute(null);

        Assert.Equal(new DateOnly(2026, 12, 1), viewModel.FirstDay);
    }

    [Fact]
    public void MoveToNextDayCommandで先頭日が1日後になる()
    {
        var viewModel = new ColumnHeaderViewModel(TimeProvider.System) { FirstDay = new DateOnly(2026, 11, 23) };

        viewModel.MoveToNextDayCommand.Execute(null);

        Assert.Equal(new DateOnly(2026, 11, 24), viewModel.FirstDay);
    }

    [Fact]
    public void MoveToNextWeekCommandで先頭日が7日後になる()
    {
        var viewModel = new ColumnHeaderViewModel(TimeProvider.System) { FirstDay = new DateOnly(2026, 11, 23) };

        viewModel.MoveToNextWeekCommand.Execute(null);

        Assert.Equal(new DateOnly(2026, 11, 30), viewModel.FirstDay);
    }
}
