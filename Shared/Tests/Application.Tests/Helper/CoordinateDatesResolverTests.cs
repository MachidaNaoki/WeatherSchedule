using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class CoordinateDatesResolverTests
{
    [Fact]
    public void 複数の場所が同じ座標を共有する場合はそれぞれの日付が合体される()
    {
        var tokyo = new LocationName("東京");
        var otherTokyo = new LocationName("東京支店");
        var coordinate = new GeoCoordinate(35.6895m, 139.6917m);

        var result = CoordinateDatesResolver.ResolveByCoordinate(
            new Dictionary<LocationName, GeoCoordinate> { [tokyo] = coordinate, [otherTokyo] = coordinate },
            new Dictionary<LocationName, IReadOnlySet<DateOnly>>
            {
                [tokyo] = new HashSet<DateOnly> { new(2026, 12, 1) },
                [otherTokyo] = new HashSet<DateOnly> { new(2026, 12, 8) },
            });

        Assert.Equal(new HashSet<DateOnly> { new(2026, 12, 1), new(2026, 12, 8) }, result[coordinate]);
    }

    [Fact]
    public void 場所の日付一覧が辞書に無い場合は空集合になる()
    {
        var tokyo = new LocationName("東京");
        var coordinate = new GeoCoordinate(35.6895m, 139.6917m);

        var result = CoordinateDatesResolver.ResolveByCoordinate(
            new Dictionary<LocationName, GeoCoordinate> { [tokyo] = coordinate },
            new Dictionary<LocationName, IReadOnlySet<DateOnly>>());

        Assert.Empty(result[coordinate]);
    }
}
