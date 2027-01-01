using Domain;
using Xunit;

namespace Domain.Tests;

public class ScheduleStartDateTests
{
    [Fact]
    public void 渡した値を保持する()
    {
        var startDate = new ScheduleStartDate(new DateOnly(2026, 12, 10));

        Assert.Equal(new DateOnly(2026, 12, 10), startDate.Value);
    }
}
