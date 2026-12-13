using Xunit;

namespace Domain.Tests;

public class LocationMasterTests
{
    [Fact]
    public void Deleteを呼ぶとIsDeletedがtrueになる()
    {
        var locationMaster = LocationMaster.Load(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m));

        locationMaster.Delete();

        Assert.True(locationMaster.IsDeleted);
    }

    [Fact]
    public void Loadで生成すると識別子と緯度経度を保持する()
    {
        var identity = new LocationMasterIdentity(new LocationName("東京"), 3);
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);

        var locationMaster = LocationMaster.Load(identity, coordinate);

        Assert.Equal(identity, locationMaster.Identity);
        Assert.Equal(coordinate, locationMaster.Coordinate);
    }

    [Fact]
    public void Updateを呼ぶと緯度経度が遷移する()
    {
        var locationMaster = LocationMaster.Load(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m));
        var newCoordinate = new GeoCoordinate(34.6864m, 135.5200m);

        locationMaster.Update(newCoordinate);

        Assert.Equal(newCoordinate, locationMaster.Coordinate);
    }
}
