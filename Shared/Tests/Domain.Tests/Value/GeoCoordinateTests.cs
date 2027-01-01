using Domain;
using Xunit;

namespace Domain.Tests;

public class GeoCoordinateTests
{
    [Fact]
    public void 緯度と経度の値オブジェクトを渡すと値を保持する()
    {
        var latitude = new Latitude(35.681236m);
        var longitude = new Longitude(139.767125m);

        var coordinate = new GeoCoordinate(latitude, longitude);

        Assert.Equal(latitude, coordinate.Latitude);
        Assert.Equal(longitude, coordinate.Longitude);
    }

    [Fact]
    public void 緯度経度の数値を渡すと緯度と経度の値オブジェクトとして保持する()
    {
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);

        Assert.Equal(new Latitude(35.681236m), coordinate.Latitude);
        Assert.Equal(new Longitude(139.767125m), coordinate.Longitude);
    }
}
