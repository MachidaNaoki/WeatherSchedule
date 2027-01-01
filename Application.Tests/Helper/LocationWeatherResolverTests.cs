using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class LocationWeatherResolverTests
{
    [Fact]
    public void 座標に対応する天気がある場合は場所名キーで取得できる()
    {
        var tokyo = new LocationName("東京");
        var coordinate = new GeoCoordinate(35.6895m, 139.6917m);
        var weathers = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain };

        var result = LocationWeatherResolver.ResolveByLocation(
            new Dictionary<LocationName, GeoCoordinate> { [tokyo] = coordinate },
            new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>> { [coordinate] = weathers });

        Assert.Same(weathers, result[tokyo]);
    }

    [Fact]
    public void 座標に対応する天気がない場合は空の辞書になる()
    {
        var tokyo = new LocationName("東京");
        var coordinate = new GeoCoordinate(35.6895m, 139.6917m);

        var result = LocationWeatherResolver.ResolveByLocation(
            new Dictionary<LocationName, GeoCoordinate> { [tokyo] = coordinate },
            new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        Assert.Empty(result[tokyo]);
    }

    [Fact]
    public void 複数の場所が同じ座標を共有する場合もそれぞれの場所名キーで取得できる()
    {
        var tokyo = new LocationName("東京");
        var otherTokyo = new LocationName("東京支店");
        var coordinate = new GeoCoordinate(35.6895m, 139.6917m);
        var weathers = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Clear };

        var result = LocationWeatherResolver.ResolveByLocation(
            new Dictionary<LocationName, GeoCoordinate> { [tokyo] = coordinate, [otherTokyo] = coordinate },
            new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>> { [coordinate] = weathers });

        Assert.Same(weathers, result[tokyo]);
        Assert.Same(weathers, result[otherTokyo]);
    }
}
