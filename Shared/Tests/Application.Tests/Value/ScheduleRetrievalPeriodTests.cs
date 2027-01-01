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

    [Theory]
    [InlineData("2026-12-28", "2027-01-03", "2027-01-04")]
    [InlineData("2026-12-28", "2026-12-28", "2026-12-29")] // 境界値: 開始日と最終日が同じ
    public void CreateFromDatesに開始日と最終日を渡すと最終日の終わりまでの期間になる(string startDate, string lastDate, string expectedEndDate)
    {
        var result = ScheduleRetrievalPeriod.CreateFromDates(DateOnly.Parse(startDate), DateOnly.Parse(lastDate));

        Assert.True(result is ScheduleRetrievalPeriod);
        var period = result switch { ScheduleRetrievalPeriod value => value, _ => throw new InvalidOperationException() };
        Assert.Equal(DateOnly.Parse(startDate).ToDateTime(TimeOnly.MinValue), period.Start);
        Assert.Equal(DateOnly.Parse(expectedEndDate).ToDateTime(TimeOnly.MinValue), period.End);
    }

    [Fact]
    public void CreateFromDatesに最終日の翌日を開始日として渡すとStartAfterEndで失敗する()
    {
        // 日時に直すと開始と終了が同じになるため、日時で比べる実装では検出できない
        var result = ScheduleRetrievalPeriod.CreateFromDates(new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 8));

        Assert.True(result is ScheduleRetrievalPeriodStartAfterEnd);
    }
}
