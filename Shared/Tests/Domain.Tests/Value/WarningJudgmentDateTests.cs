using Domain;
using Xunit;

namespace Domain.Tests;

public class WarningJudgmentDateTests
{
    [Fact]
    public void 渡した値を保持する()
    {
        var judgmentDate = new WarningJudgmentDate(new DateOnly(2026, 12, 10));

        Assert.Equal(new DateOnly(2026, 12, 10), judgmentDate.Value);
    }

    [Theory]
    [InlineData(-1, "2026-12-09")]
    [InlineData(0, "2026-12-10")]
    [InlineData(1, "2026-12-11")]
    public void CreateはOffsetを開始日に加算した日付を返す(int offsetValue, string expectedDate)
    {
        var offset = new DayOffset(offsetValue);
        var startDate = new ScheduleStartDate(new DateOnly(2026, 12, 10));

        var judgmentDate = WarningJudgmentDate.Create(offset, startDate);

        Assert.Equal(DateOnly.Parse(expectedDate), judgmentDate.Value);
    }
}
