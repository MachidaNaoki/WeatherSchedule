using Domain;
using Xunit;

namespace Domain.Tests;

public class ScheduleIdTests
{
    [Fact]
    public void 渡した値を保持する()
    {
        var scheduleId = new ScheduleId("event-1");

        Assert.Equal("event-1", scheduleId.Value);
    }
}
