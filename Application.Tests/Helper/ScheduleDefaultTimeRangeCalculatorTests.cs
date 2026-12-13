using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class ScheduleDefaultTimeRangeCalculatorTests
{
    [Fact]
    public void 時刻が30分単位でない場合開始日時は次の30分単位に繰り上げられ終了日時はその1時間後になる()
    {
        var (start, end) = ScheduleDefaultTimeRangeCalculator.CalculateDefaultRange(new DateTime(2026, 11, 23, 10, 5, 0));

        Assert.Equal(new DateTime(2026, 11, 23, 10, 30, 0), start);
        Assert.Equal(new DateTime(2026, 11, 23, 11, 30, 0), end);
    }

    [Fact]
    public void 時刻がすでに30分単位の場合はその時刻がそのまま開始日時になる()
    {
        var (start, end) = ScheduleDefaultTimeRangeCalculator.CalculateDefaultRange(new DateTime(2026, 11, 23, 10, 30, 0));

        Assert.Equal(new DateTime(2026, 11, 23, 10, 30, 0), start);
        Assert.Equal(new DateTime(2026, 11, 23, 11, 30, 0), end);
    }

    [Fact]
    public void 秒以下の端数がある場合は30分単位と判定されず繰り上げられる()
    {
        var (start, end) = ScheduleDefaultTimeRangeCalculator.CalculateDefaultRange(new DateTime(2026, 11, 23, 10, 30, 0).AddMilliseconds(1));

        Assert.Equal(new DateTime(2026, 11, 23, 11, 0, 0), start);
        Assert.Equal(new DateTime(2026, 11, 23, 12, 0, 0), end);
    }

    [Fact]
    public void 開始日時は日付が変わらず終了日時のみ日付が変わる場合がある()
    {
        var (start, end) = ScheduleDefaultTimeRangeCalculator.CalculateDefaultRange(new DateTime(2026, 11, 23, 23, 5, 0));

        Assert.Equal(new DateTime(2026, 11, 23, 23, 30, 0), start);
        Assert.Equal(new DateTime(2026, 11, 24, 0, 30, 0), end);
    }

    [Fact]
    public void 繰り上げで日付が変わる場合は開始日時と終了日時の日付も繰り上がる()
    {
        var (start, end) = ScheduleDefaultTimeRangeCalculator.CalculateDefaultRange(new DateTime(2026, 11, 23, 23, 45, 0));

        Assert.Equal(new DateTime(2026, 11, 24, 0, 0, 0), start);
        Assert.Equal(new DateTime(2026, 11, 24, 1, 0, 0), end);
    }
}
