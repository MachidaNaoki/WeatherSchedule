using Application;
using Xunit;

namespace Application.Tests;

public class ScheduleRetrievalPeriodTests
{
    [Theory]
    [InlineData("2026-11-23 00:00:00", "2026-11-25 15:00:00")]
    [InlineData("2026-11-23 00:00:00", "2026-11-23 00:00:00")] // 境界値: 開始と終了が同じ
    public void 正常な値を渡すと値を保持する(string start, string end)
    {
        var startDateTime = DateTime.Parse(start);
        var endDateTime = DateTime.Parse(end);

        var period = new ScheduleRetrievalPeriod(startDateTime, endDateTime);

        Assert.Equal(startDateTime, period.Start);
        Assert.Equal(endDateTime, period.End);
    }

    [Fact]
    public void StartがEndより後の場合は例外がスローされる()
    {
        Assert.Throws<ArgumentException>(
            () => new ScheduleRetrievalPeriod(new DateTime(2026, 11, 24, 0, 0, 0), new DateTime(2026, 11, 23, 0, 0, 0)));
    }

    [Fact]
    public void StartDateはStartの日付部分になる()
    {
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23, 10, 30, 0), new DateTime(2026, 11, 25, 15, 0, 0));

        Assert.Equal(new DateOnly(2026, 11, 23), period.StartDate);
    }

    [Fact]
    public void LastDateは終了時刻が00時00分の場合終了日の前日になる()
    {
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23, 0, 0, 0), new DateTime(2026, 11, 30, 0, 0, 0));

        Assert.Equal(new DateOnly(2026, 11, 29), period.LastDate);
    }

    [Fact]
    public void LastDateは終了時刻が00時00分でない場合終了日当日になる()
    {
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23, 0, 0, 0), new DateTime(2026, 11, 25, 15, 0, 0));

        Assert.Equal(new DateOnly(2026, 11, 25), period.LastDate);
    }

    [Fact]
    public void LastDateは開始日と終了日が同じで終了時刻が00時00分の場合その日になる()
    {
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23, 0, 0, 0), new DateTime(2026, 11, 23, 0, 0, 0));

        Assert.Equal(new DateOnly(2026, 11, 23), period.LastDate);
    }

    [Fact]
    public void Datesは終了時刻が00時00分の場合終了日の前日までになる()
    {
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23, 0, 0, 0), new DateTime(2026, 11, 30, 0, 0, 0));

        Assert.Equal(
            new[]
            {
                new DateOnly(2026, 11, 23),
                new DateOnly(2026, 11, 24),
                new DateOnly(2026, 11, 25),
                new DateOnly(2026, 11, 26),
                new DateOnly(2026, 11, 27),
                new DateOnly(2026, 11, 28),
                new DateOnly(2026, 11, 29),
            },
            period.Dates);
    }
}
