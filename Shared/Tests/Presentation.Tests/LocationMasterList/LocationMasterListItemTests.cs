using Application;
using Domain;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class LocationMasterListItemTests
{
    [Fact]
    public void NameはIdentityの場所名VOの内部文字列を返す()
    {
        var item = new LocationMasterListItem(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m));

        Assert.Equal("東京", item.Name);
    }

    [Theory]
    [InlineData("35.681236", "139.767125", "35.681236", "139.767125")]
    [InlineData("34.6864", "135.52", "34.686400", "135.520000")] // 境界値: 小数点以下6桁未満の値は0埋めされる
    public void Dtoから生成すると緯度経度が小数点以下6桁の文字列になる(
        string latitude, string longitude, string expectedLatitude, string expectedLongitude)
    {
        var dto = new LocationMasterDto(
            new LocationMasterIdentity(new LocationName("東京"), 1),
            new GeoCoordinate(decimal.Parse(latitude, System.Globalization.CultureInfo.InvariantCulture), decimal.Parse(longitude, System.Globalization.CultureInfo.InvariantCulture)));

        var item = LocationMasterListItem.From(dto);

        Assert.Equal("東京", item.Name);
        Assert.Equal(expectedLatitude, item.Latitude);
        Assert.Equal(expectedLongitude, item.Longitude);
    }

    [Fact]
    public void Dtoから生成するとIdentityを保持する()
    {
        var identity = new LocationMasterIdentity(new LocationName("東京"), 3);
        var dto = new LocationMasterDto(identity, new GeoCoordinate(35.681236m, 139.767125m));

        var item = LocationMasterListItem.From(dto);

        Assert.Equal(identity, item.Identity);
    }
}
