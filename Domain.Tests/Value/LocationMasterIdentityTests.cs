using Domain;
using Xunit;

namespace Domain.Tests;

public class LocationMasterIdentityTests
{
    [Fact]
    public void 渡した値を保持する()
    {
        var name = new LocationName("東京");
        var identity = new LocationMasterIdentity(name, 1);

        Assert.Equal(name, identity.Name);
        Assert.Equal(1, identity.Version);
    }
}
