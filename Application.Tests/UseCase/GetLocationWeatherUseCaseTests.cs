using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class GetLocationWeatherUseCaseTests
{
    private static readonly GeoCoordinate TokyoCoordinate = new(35.681236m, 139.767125m);

    // 位置情報マスタに東京だけが登録済みの状態にする(東京なら座標を、それ以外は未登録を返す)。
    private static Mock<IRegisteredLocationCoordinateQueryRepository> CreateCoordinateMock()
    {
        var mock = new Mock<IRegisteredLocationCoordinateQueryRepository>();
        mock.Setup(r => r.GetRegisteredCoordinateAsync(It.IsAny<LocationName>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((LocationName name, CancellationToken _) => name == new LocationName("東京")
                ? (RegisteredLocationCoordinateQueryResult)TokyoCoordinate
                : new RegisteredLocationCoordinateQueryNotFound());
        return mock;
    }

    private static Mock<ISingleCoordinateWeatherQueryRepository> CreateEmptyWeatherMock()
    {
        var mock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        mock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>());
        return mock;
    }

    [Fact]
    public async Task 登録済みの場所の場合座標を解決し期間の天気が返る()
    {
        var startDate = new DateOnly(2026, 11, 23);
        var endDate = new DateOnly(2026, 11, 25);
        var expected = new Dictionary<DateOnly, WeatherCondition>
        {
            [startDate] = WeatherCondition.Clear,
            [endDate] = WeatherCondition.Rain,
        };
        var weatherMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        weatherMock.Setup(r => r.GetDailyForecastAsync(TokyoCoordinate, startDate, endDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var useCase = new GetLocationWeatherUseCase(CreateCoordinateMock().Object, weatherMock.Object);

        var result = await useCase.ExecuteAsync(new LocationName("東京"), startDate, endDate);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task 未登録の場所の場合天気の取得を呼ばずに空の辞書が返る()
    {
        var weatherMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        var useCase = new GetLocationWeatherUseCase(CreateCoordinateMock().Object, weatherMock.Object);

        var result = await useCase.ExecuteAsync(new LocationName("未登録の場所"), new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 25));

        Assert.Empty(result);
        weatherMock.Verify(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが登録地点の座標の取得に渡される()
    {
        var coordinateMock = CreateCoordinateMock();
        var useCase = new GetLocationWeatherUseCase(coordinateMock.Object, CreateEmptyWeatherMock().Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(new LocationName("東京"), new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 25), cancellationTokenSource.Token);

        coordinateMock.Verify(r => r.GetRegisteredCoordinateAsync(It.IsAny<LocationName>(), cancellationTokenSource.Token), Times.Once());
    }

    [Fact]
    public async Task 渡されたCancellationTokenが天気の取得に渡される()
    {
        var weatherMock = CreateEmptyWeatherMock();
        var useCase = new GetLocationWeatherUseCase(CreateCoordinateMock().Object, weatherMock.Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(new LocationName("東京"), new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 25), cancellationTokenSource.Token);

        weatherMock.Verify(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), cancellationTokenSource.Token), Times.Once());
    }
}
