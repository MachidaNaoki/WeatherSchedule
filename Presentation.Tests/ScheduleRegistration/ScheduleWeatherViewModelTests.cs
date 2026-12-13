using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class ScheduleWeatherViewModelTests
{
    private static readonly GeoCoordinate TokyoCoordinate = new(35.681236m, 139.767125m);

    private static IReadOnlyDictionary<DateOnly, WeatherCondition> NoWeathers()
        => new Dictionary<DateOnly, WeatherCondition>();

    private static Mock<ISingleCoordinateWeatherQueryRepository> CreateWeatherMock()
    {
        var mock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        mock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(NoWeathers());
        return mock;
    }

    // 位置情報マスタに東京だけが登録済みの状態で、天気の取得を差し替えたUseCaseを組み立てる。
    private static GetLocationWeatherUseCase CreateUseCase(Mock<ISingleCoordinateWeatherQueryRepository> weatherMock)
    {
        var coordinateMock = new Mock<IRegisteredLocationCoordinateQueryRepository>();
        coordinateMock.Setup(r => r.GetRegisteredCoordinateAsync(It.IsAny<LocationName>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((LocationName name, CancellationToken _) => name == new LocationName("東京")
                ? (RegisteredLocationCoordinateQueryResult)TokyoCoordinate
                : new RegisteredLocationCoordinateQueryNotFound());
        return new GetLocationWeatherUseCase(coordinateMock.Object, weatherMock.Object);
    }

    private static SchedulePeriodInputViewModel CreatePeriod(DateOnly startDate, DateOnly endDate)
    {
        return new SchedulePeriodInputViewModel(new SchedulePeriod(
            startDate,
            endDate,
            new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0))));
    }

    private static async Task<ScheduleLocationInputViewModel> CreateLocation(string location, params string[] registeredLocations)
    {
        var queryRepositoryMock = new Mock<IScheduleLocationQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetAllAsync())
            .ReturnsAsync(registeredLocations.Select(name => new LocationName(name)).ToList());
        var viewModel = await ScheduleLocationInputViewModel.CreateAsync(TestScopeFactory.Of(new GetScheduleLocationsUseCase(queryRepositoryMock.Object)));
        viewModel.Location = location;
        return viewModel;
    }

    [Fact]
    public async Task 生成時に条件を満たす場合UseCaseが呼ばれ天気が日付順にセットされる()
    {
        var weatherMock = CreateWeatherMock();
        weatherMock.Setup(r => r.GetDailyForecastAsync(TokyoCoordinate, new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>
            {
                [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain,
                [new DateOnly(2026, 11, 22)] = WeatherCondition.Clear,
            });
        var location = await CreateLocation("東京", "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));

        var viewModel = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);

        Assert.Equal(
            new List<KeyValuePair<DateOnly, WeatherCondition>>
            {
                new(new DateOnly(2026, 11, 22), WeatherCondition.Clear),
                new(new DateOnly(2026, 11, 23), WeatherCondition.Rain),
            },
            viewModel.Weathers);
    }

    [Fact]
    public async Task 場所を変更するとUseCaseが呼ばれ天気が更新される()
    {
        var weatherMock = CreateWeatherMock();
        var location = await CreateLocation(string.Empty, "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        _ = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);

        location.Location = "東京";

        weatherMock.Verify(r => r.GetDailyForecastAsync(TokyoCoordinate, new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 期間の開始日を変更するとUseCaseが呼ばれる()
    {
        var weatherMock = CreateWeatherMock();
        var location = await CreateLocation("東京", "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        _ = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);

        period.StartDate = new DateOnly(2026, 11, 24);
        period.EndDate = new DateOnly(2026, 11, 24);

        weatherMock.Verify(r => r.GetDailyForecastAsync(TokyoCoordinate, new DateOnly(2026, 11, 24), new DateOnly(2026, 11, 24), It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 終日の切り替えでもUseCaseが呼ばれる()
    {
        var weatherMock = CreateWeatherMock();
        var location = await CreateLocation("東京", "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        _ = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);
        weatherMock.Invocations.Clear();

        period.IsAllDay = true;

        weatherMock.Verify(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 開始が終了より後になる場合は変更してもUseCaseのScopeを作らない()
    {
        var weatherMock = CreateWeatherMock();
        var location = await CreateLocation("東京", "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var scopeFactoryMock = TestScopeFactory.CreateMock(CreateUseCase(weatherMock), new Mock<IScope<GetLocationWeatherUseCase>>());
        _ = await ScheduleWeatherViewModel.CreateAsync(scopeFactoryMock.Object, period, location);
        scopeFactoryMock.Invocations.Clear();

        period.EndDate = new DateOnly(2026, 11, 22);

        scopeFactoryMock.Verify(f => f.Create(), Times.Never());
    }

    [Fact]
    public async Task 場所が一覧に登録されていない場合は生成時も変更時もUseCaseのScopeを作らない()
    {
        var weatherMock = CreateWeatherMock();
        var location = await CreateLocation(string.Empty);
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var scopeFactoryMock = TestScopeFactory.CreateMock(CreateUseCase(weatherMock), new Mock<IScope<GetLocationWeatherUseCase>>());
        _ = await ScheduleWeatherViewModel.CreateAsync(scopeFactoryMock.Object, period, location);

        period.StartHour = 14;

        scopeFactoryMock.Verify(f => f.Create(), Times.Never());
    }

    [Fact]
    public async Task 開始が終了より後になる場合は天気表示がクリアされる()
    {
        var weatherMock = CreateWeatherMock();
        weatherMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Clear });
        var location = await CreateLocation("東京", "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var viewModel = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);

        period.EndDate = new DateOnly(2026, 11, 22);

        Assert.Empty(viewModel.Weathers);
    }

    [Fact]
    public async Task 場所が一覧に登録されていない場合は天気表示がクリアされる()
    {
        var weatherMock = CreateWeatherMock();
        weatherMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Clear });
        var location = await CreateLocation("東京", "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var viewModel = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);

        location.Location = "大阪";

        Assert.Empty(viewModel.Weathers);
    }

    [Fact]
    public async Task 場所一覧の再取得後に条件を満たせばUseCaseが呼ばれる()
    {
        var weatherMock = CreateWeatherMock();
        var queryRepositoryMock = new Mock<IScheduleLocationQueryRepository>();
        queryRepositoryMock.SetupSequence(r => r.GetAllAsync())
            .ReturnsAsync(new List<LocationName>())
            .ReturnsAsync(new List<LocationName> { new("東京") });
        var location = await ScheduleLocationInputViewModel.CreateAsync(TestScopeFactory.Of(new GetScheduleLocationsUseCase(queryRepositoryMock.Object)));
        location.Location = "東京";
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        _ = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);

        await location.RefreshLocationNamesAsync();

        weatherMock.Verify(r => r.GetDailyForecastAsync(TokyoCoordinate, new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 終日でなく開始日と終了日が異なり終了時刻が00時00分の場合UseCaseには終了日の前日が渡る()
    {
        var weatherMock = CreateWeatherMock();
        var location = await CreateLocation("東京", "東京");
        var period = new SchedulePeriodInputViewModel(new SchedulePeriod(
            new DateOnly(2026, 11, 23),
            new DateOnly(2026, 11, 25),
            new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(0, 0))));

        _ = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);

        weatherMock.Verify(r => r.GetDailyForecastAsync(TokyoCoordinate, new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 24), It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 終日の場合は開始日と終了日が異なっていても終了日はそのまま渡る()
    {
        var weatherMock = CreateWeatherMock();
        var location = await CreateLocation("東京", "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 25));
        period.IsAllDay = true;

        _ = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);

        weatherMock.Verify(r => r.GetDailyForecastAsync(TokyoCoordinate, new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 25), It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task 天気取得中に新たな変更が発生すると前回のリクエストのキャンセルトークンがキャンセルされる()
    {
        var weatherMock = CreateWeatherMock();
        var pending = new TaskCompletionSource<IReadOnlyDictionary<DateOnly, WeatherCondition>>();
        var requestedTokens = new List<CancellationToken>();
        // 1回目(生成時)は即完了、2回目は保留中にし、3回目の変更で2回目がキャンセルされることを確認する。
        weatherMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .Callback<GeoCoordinate, DateOnly, DateOnly, CancellationToken>((_, _, _, token) => requestedTokens.Add(token))
            .Returns(() => requestedTokens.Count == 2
                ? pending.Task
                : Task.FromResult(NoWeathers()));
        var location = await CreateLocation("東京", "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        _ = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);
        period.StartHour = 9;

        period.StartHour = 14;

        Assert.True(requestedTokens[1].IsCancellationRequested);
    }

    [Fact]
    public async Task 天気取得がキャンセルされた場合RefreshAsyncは例外を投げずに終わる()
    {
        var weatherMock = CreateWeatherMock();
        var pending = new TaskCompletionSource<IReadOnlyDictionary<DateOnly, WeatherCondition>>();
        weatherMock.SetupSequence(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(NoWeathers())
            .Returns(pending.Task)
            .ReturnsAsync(NoWeathers());
        var location = await CreateLocation("東京", "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var viewModel = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);
        var first = viewModel.RefreshAsync();

        period.StartHour = 14;
        pending.TrySetCanceled();
        var exception = await Record.ExceptionAsync(() => first);

        Assert.Null(exception);
    }

    [Fact]
    public async Task 生成時の天気取得は天気取得UseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var weatherMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        weatherMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("取得"))
            .ReturnsAsync(NoWeathers());
        var scopeMock = new Mock<IScope<GetLocationWeatherUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(CreateUseCase(weatherMock), scopeMock);
        var location = await CreateLocation("東京", "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));

        await ScheduleWeatherViewModel.CreateAsync(scopeFactoryMock.Object, period, location);

        scopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "取得", "破棄" }, calls);
    }

    [Fact]
    public async Task 場所変更による再取得のたびに天気取得UseCaseのScopeを作り実行後に破棄する()
    {
        var calls = new List<string>();
        var weatherMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        weatherMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("取得"))
            .ReturnsAsync(NoWeathers());
        var scopeMock = new Mock<IScope<GetLocationWeatherUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(CreateUseCase(weatherMock), scopeMock);
        var location = await CreateLocation(string.Empty, "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        _ = await ScheduleWeatherViewModel.CreateAsync(scopeFactoryMock.Object, period, location);
        calls.Clear();

        location.Location = "東京";

        scopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "取得", "破棄" }, calls);
    }

    [Fact]
    public async Task 再取得で天気を取得し始める時点で表示中の天気は空になっている()
    {
        var weatherMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        weatherMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Clear });
        var location = await CreateLocation("東京", "東京");
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var viewModel = await ScheduleWeatherViewModel.CreateAsync(TestScopeFactory.Of(CreateUseCase(weatherMock)), period, location);
        Assert.Single(viewModel.Weathers);
        var countAtFetch = -1;
        weatherMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .Callback(() => countAtFetch = viewModel.Weathers.Count())
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain });

        period.EndDate = new DateOnly(2026, 11, 24);

        Assert.Equal(0, countAtFetch);
    }
}
