using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class LocationWeathersTests
{
    [Fact]
    public async Task RefreshAsyncを実行するとUseCaseの戻り値が反映される()
    {
        var queryRepositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>
            {
                [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain,
            });
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(queryRepositoryMock)));

        await weathers.RefreshAsync(new LocationName("東京"), new HashSet<DateOnly> { new(2026, 11, 23) });

        Assert.Equal(WeatherCondition.Rain, weathers[new DateOnly(2026, 11, 23)]);
    }

    [Fact]
    public async Task Clearを実行すると内容が空になる()
    {
        var queryRepositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>
            {
                [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain,
            });
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(queryRepositoryMock)));
        await weathers.RefreshAsync(new LocationName("東京"), new HashSet<DateOnly> { new(2026, 11, 23) });

        weathers.Clear();

        Assert.Empty(weathers);
        Assert.False(weathers.ContainsKey(new DateOnly(2026, 11, 23)));
    }

    [Fact]
    public async Task RefreshAsyncを実行するとPropertyChangedイベントが発火する()
    {
        var queryRepositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>());
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(queryRepositoryMock)));
        var raised = false;
        weathers.PropertyChanged += (_, _) => raised = true;

        await weathers.RefreshAsync(new LocationName("東京"), new HashSet<DateOnly> { new(2026, 11, 23) });

        Assert.True(raised);
    }

    [Fact]
    public async Task Clearを実行するとPropertyChangedイベントが発火する()
    {
        var queryRepositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>());
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(queryRepositoryMock)));
        await weathers.RefreshAsync(new LocationName("東京"), new HashSet<DateOnly> { new(2026, 11, 23) });
        var raised = false;
        weathers.PropertyChanged += (_, _) => raised = true;

        weathers.Clear();

        Assert.True(raised);
    }

    [Fact]
    public async Task RefreshAsyncは天気取得UseCaseのScopeを1つ作りUseCase実行後かつPropertyChanged発火前に破棄する()
    {
        var calls = new List<string>();
        var queryRepositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("取得"))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>());
        var scopeMock = new Mock<IScope<GetLocationWeatherUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(TestLocationWeatherUseCase.Create(queryRepositoryMock), scopeMock);
        var weathers = new LocationWeathers(scopeFactoryMock.Object);
        weathers.PropertyChanged += (_, _) => calls.Add("通知");

        await weathers.RefreshAsync(new LocationName("東京"), new HashSet<DateOnly> { new(2026, 11, 23) });

        scopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "通知", "取得", "破棄", "通知" }, calls);
    }

    [Fact]
    public async Task RefreshAsyncを繰り返し呼ぶたびに天気取得UseCaseのScopeを作り実行後に破棄する()
    {
        var calls = new List<string>();
        var queryRepositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("取得"))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>());
        var scopeMock = new Mock<IScope<GetLocationWeatherUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(TestLocationWeatherUseCase.Create(queryRepositoryMock), scopeMock);
        var weathers = new LocationWeathers(scopeFactoryMock.Object);
        var dates = new HashSet<DateOnly> { new(2026, 11, 23) };

        await weathers.RefreshAsync(new LocationName("東京"), dates);
        await weathers.RefreshAsync(new LocationName("東京"), dates);

        scopeFactoryMock.Verify(f => f.Create(), Times.Exactly(2));
        Assert.Equal(new List<string> { "取得", "破棄", "取得", "破棄" }, calls);
    }

    [Fact]
    public async Task RefreshAsyncに渡されたCancellationTokenが天気取得のリポジトリに渡される()
    {
        var queryRepositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>());
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(queryRepositoryMock)));
        using var cancellationTokenSource = new CancellationTokenSource();

        await weathers.RefreshAsync(new LocationName("東京"), new HashSet<DateOnly> { new(2026, 11, 23) }, cancellationTokenSource.Token);

        queryRepositoryMock.Verify(
            r => r.GetDailyForecastAsync(TestLocationWeatherUseCase.TokyoCoordinate, It.IsAny<IReadOnlySet<DateOnly>>(), cancellationTokenSource.Token), Times.Once());
    }

    [Fact]
    public async Task RefreshAsyncで天気を取得し始める時点で表示中の天気は空になっている()
    {
        var queryRepositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Clear });
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(queryRepositoryMock)));
        await weathers.RefreshAsync(new LocationName("東京"), new HashSet<DateOnly> { new(2026, 11, 23) });
        Assert.Single(weathers.Keys);
        var countAtFetch = -1;
        queryRepositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .Callback(() => countAtFetch = weathers.Keys.Count())
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain });

        await weathers.RefreshAsync(new LocationName("東京"), new HashSet<DateOnly> { new(2026, 11, 23) });

        Assert.Equal(0, countAtFetch);
    }
}
