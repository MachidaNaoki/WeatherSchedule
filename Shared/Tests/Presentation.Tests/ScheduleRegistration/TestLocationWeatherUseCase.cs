using Application;
using Domain;
using Moq;

namespace Presentation.Tests;

// 天気取得IFのMockを受け取り、本物の場所の天気取得UseCaseを組み立てる。
// 場所名から座標を引くIFは、東京と大阪を位置情報マスタに登録済みとして、それぞれ別の座標を返す。
internal static class TestLocationWeatherUseCase
{
    public static readonly GeoCoordinate TokyoCoordinate = new(35.681236m, 139.767125m);
    public static readonly GeoCoordinate OsakaCoordinate = new(34.693738m, 135.502165m);

    private static readonly IReadOnlyDictionary<LocationName, GeoCoordinate> RegisteredCoordinates = new Dictionary<LocationName, GeoCoordinate>
    {
        [new LocationName("東京")] = TokyoCoordinate,
        [new LocationName("大阪")] = OsakaCoordinate,
    };

    public static GetLocationWeatherUseCase Create(Mock<ISingleCoordinateWeatherQueryRepository> weatherMock)
    {
        var coordinateMock = new Mock<IRegisteredLocationCoordinateQueryRepository>();
        coordinateMock.Setup(r => r.GetRegisteredCoordinateAsync(It.IsAny<LocationName>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((LocationName name, CancellationToken _) => RegisteredCoordinates.TryGetValue(name, out var coordinate)
                ? (RegisteredLocationCoordinateQueryResult)coordinate
                : new RegisteredLocationCoordinateQueryNotFound());
        return new GetLocationWeatherUseCase(coordinateMock.Object, weatherMock.Object);
    }
}
