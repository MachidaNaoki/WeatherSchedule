using Domain;
using Xunit;

namespace Domain.Tests;

public class ScheduleIdentityTests
{
    [Fact]
    public void 渡した値を保持する()
    {
        var id = new ScheduleId("event-1");
        var identity = new ScheduleIdentity(id, "version-1");

        Assert.Equal(id, identity.Id);
        Assert.Equal("version-1", identity.Version);
    }
}
