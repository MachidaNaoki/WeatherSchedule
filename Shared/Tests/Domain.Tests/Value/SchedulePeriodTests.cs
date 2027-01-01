using Domain;
using Xunit;

namespace Domain.Tests;

public class SchedulePeriodTests
{
    [Theory]
    [InlineData("10:00", "11:00")]
    [InlineData("10:00", "10:00")] // 境界値: 開始時刻と終了時刻が同じ
    public void 時刻指定の正常な値を渡すと値を保持する(string startTime, string endTime)
    {
        var startDate = new DateOnly(2026, 11, 21);
        var endDate = new DateOnly(2026, 11, 21);
        var time = new ScheduleTimeRange(TimeOnly.Parse(startTime), TimeOnly.Parse(endTime));

        var period = new SchedulePeriod(new ScheduleStartDate(startDate), endDate, time);

        Assert.Equal(new ScheduleStartDate(startDate), period.StartDate);
        Assert.Equal(endDate, period.EndDate);
        Assert.Equal(time, period.TimeRange);
    }

    [Theory]
    [InlineData("2026-11-21", "2026-11-22")]
    [InlineData("2026-11-21", "2026-11-21")] // 境界値: 開始日と終了日が同じ
    public void 終日の正常な値を渡すと値を保持する(string start, string end)
    {
        var startDate = DateOnly.Parse(start);
        var endDate = DateOnly.Parse(end);
        var time = new ScheduleTimeRange(null, null);

        var period = new SchedulePeriod(new ScheduleStartDate(startDate), endDate, time);

        Assert.Equal(new ScheduleStartDate(startDate), period.StartDate);
        Assert.Equal(endDate, period.EndDate);
        Assert.Equal(time, period.TimeRange);
    }

    [Fact]
    public void 同一日内で開始時刻が終了時刻より後の場合は例外がスローされる()
    {
        var date = new DateOnly(2026, 11, 21);
        var time = new ScheduleTimeRange(new TimeOnly(11, 0), new TimeOnly(10, 0));

        Assert.Throws<ArgumentException>(() => new SchedulePeriod(new ScheduleStartDate(date), date, time));
    }

    [Fact]
    public void 時刻指定で開始日が終了日より後の場合は例外がスローされる()
    {
        var startDate = new DateOnly(2026, 11, 22);
        var endDate = new DateOnly(2026, 11, 21);
        var time = new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0));

        Assert.Throws<ArgumentException>(() => new SchedulePeriod(new ScheduleStartDate(startDate), endDate, time));
    }

    [Fact]
    public void 終日で開始日が終了日より後の場合は例外がスローされる()
    {
        var startDate = new DateOnly(2026, 11, 22);
        var endDate = new DateOnly(2026, 11, 21);
        var time = new ScheduleTimeRange(null, null);

        Assert.Throws<ArgumentException>(() => new SchedulePeriod(new ScheduleStartDate(startDate), endDate, time));
    }

    [Fact]
    public void 開始時刻が終了時刻より後でも日付が異なり日時として前後していなければ例外はスローされない()
    {
        var startDate = new DateOnly(2026, 11, 21);
        var endDate = new DateOnly(2026, 11, 22);
        var time = new ScheduleTimeRange(new TimeOnly(23, 0), new TimeOnly(2, 0));

        var period = new SchedulePeriod(new ScheduleStartDate(startDate), endDate, time);

        Assert.Equal(new ScheduleStartDate(startDate), period.StartDate);
        Assert.Equal(endDate, period.EndDate);
    }

    [Fact]
    public void 開始日と終了日が異なり終了時刻が00時00分の場合は前日が最終日になる()
    {
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)),
            new DateOnly(2026, 11, 25),
            new ScheduleTimeRange(new TimeOnly(10, 0), TimeOnly.MinValue));

        Assert.Equal(new DateOnly(2026, 11, 24), period.LastDate);
    }

    [Fact]
    public void 終了時刻が00時00分でない場合は終了日がそのまま最終日になる()
    {
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)),
            new DateOnly(2026, 11, 25),
            new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(15, 0)));

        Assert.Equal(new DateOnly(2026, 11, 25), period.LastDate);
    }

    [Fact]
    public void 開始日と終了日が同じ場合は終了時刻が00時00分でも終了日がそのまま最終日になる()
    {
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)),
            new DateOnly(2026, 11, 23),
            new ScheduleTimeRange(TimeOnly.MinValue, TimeOnly.MinValue));

        Assert.Equal(new DateOnly(2026, 11, 23), period.LastDate);
    }

    [Fact]
    public void 終日の場合は開始日と終了日が異なっていても終了日がそのまま最終日になる()
    {
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)),
            new DateOnly(2026, 11, 25),
            new ScheduleTimeRange(null, null));

        Assert.Equal(new DateOnly(2026, 11, 25), period.LastDate);
    }

    [Fact]
    public void Createに開始が終了以前の値を渡すと成功し値を保持する()
    {
        var date = new DateOnly(2026, 11, 23);
        var time = new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(10, 30));

        var result = SchedulePeriod.Create(new ScheduleStartDate(date), date, time);

        Assert.True(result is SchedulePeriod);
        var period = result switch { SchedulePeriod value => value, _ => throw new InvalidOperationException() };
        Assert.Equal(new SchedulePeriod(new ScheduleStartDate(date), date, time), period);
    }

    [Fact]
    public void Createに同一日内で開始時刻が終了時刻より後の値を渡すとStartAfterEndで失敗する()
    {
        var date = new DateOnly(2026, 11, 23);

        var result = SchedulePeriod.Create(new ScheduleStartDate(date), date, new ScheduleTimeRange(new TimeOnly(11, 30), new TimeOnly(10, 30)));

        Assert.True(result is SchedulePeriodStartAfterEnd);
    }

    [Fact]
    public void Createに時刻指定で開始日が終了日より後の値を渡すとStartAfterEndで失敗する()
    {
        var result = SchedulePeriod.Create(new ScheduleStartDate(new DateOnly(2026, 11, 24)), new DateOnly(2026, 11, 23), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));

        Assert.True(result is SchedulePeriodStartAfterEnd);
    }

    [Fact]
    public void Createに終日で開始日が終了日より後の値を渡すとStartAfterEndで失敗する()
    {
        var result = SchedulePeriod.Create(new ScheduleStartDate(new DateOnly(2026, 11, 24)), new DateOnly(2026, 11, 23), new ScheduleTimeRange(null, null));

        Assert.True(result is SchedulePeriodStartAfterEnd);
    }
}
