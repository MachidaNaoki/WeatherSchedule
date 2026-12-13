using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class WeatherRefreshInstructionViewModelTests
{
    private static readonly LocationName Tokyo = new("東京");

    private static Mock<ISingleCoordinateWeatherQueryRepository> CreateRepositoryMock()
    {
        var mock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        mock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>());
        return mock;
    }

    private static SchedulePeriodInputViewModel CreatePeriod(DateOnly startDate, DateOnly endDate)
    {
        return new SchedulePeriodInputViewModel(new SchedulePeriod(
            new ScheduleStartDate(startDate),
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

    private static HashSet<DateOnly> Dates(params DateOnly[] dates) => new(dates);

    [Fact]
    public async Task 生成時に期間の日付で天気取得が要求される()
    {
        var repositoryMock = CreateRepositoryMock();
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var warningConditions = new WarningConditionTableViewModel(period, new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock))));
        var location = await CreateLocation("東京", "東京");
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));

        _ = await WeatherRefreshInstructionViewModel.CreateAsync(period, location, warningConditions, weathers);

        repositoryMock.Verify(
            r => r.GetDailyForecastAsync(TestLocationWeatherUseCase.TokyoCoordinate, It.Is<IReadOnlySet<DateOnly>>(d => d.SetEquals(Dates(new DateOnly(2026, 11, 23)))), It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact]
    public async Task 期間の開始日を変更すると新しい期間で天気取得が要求される()
    {
        var repositoryMock = CreateRepositoryMock();
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var warningConditions = new WarningConditionTableViewModel(period, new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock))));
        var location = await CreateLocation("東京", "東京");
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));
        _ = await WeatherRefreshInstructionViewModel.CreateAsync(period, location, warningConditions, weathers);

        period.EndDate = new DateOnly(2026, 11, 24);
        period.StartDate = new DateOnly(2026, 11, 24);

        repositoryMock.Verify(
            r => r.GetDailyForecastAsync(TestLocationWeatherUseCase.TokyoCoordinate, It.Is<IReadOnlySet<DateOnly>>(d => d.SetEquals(Dates(new DateOnly(2026, 11, 24)))), It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact]
    public async Task 警告条件のオフセットが変わると判定日を含めて天気取得が要求される()
    {
        var repositoryMock = CreateRepositoryMock();
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var warningConditions = new WarningConditionTableViewModel(period, new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock))));
        var location = await CreateLocation("東京", "東京");
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));
        _ = await WeatherRefreshInstructionViewModel.CreateAsync(period, location, warningConditions, weathers);
        warningConditions.AddWarningConditionRowButtonClickedCommand.Execute(null);

        warningConditions.WarningConditionRows[0].Offset = new DayOffset(2);

        repositoryMock.Verify(
            r => r.GetDailyForecastAsync(TestLocationWeatherUseCase.TokyoCoordinate, It.Is<IReadOnlySet<DateOnly>>(d => d.SetEquals(Dates(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 25)))), It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact]
    public async Task 警告条件の行がある状態で開始日を変更すると新しい期間と判定日で天気取得が1回だけ要求される()
    {
        var repositoryMock = CreateRepositoryMock();
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var warningConditions = new WarningConditionTableViewModel(period, new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock))));
        var location = await CreateLocation("東京", "東京");
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));
        _ = await WeatherRefreshInstructionViewModel.CreateAsync(period, location, warningConditions, weathers);
        warningConditions.AddWarningConditionRowButtonClickedCommand.Execute(null);
        warningConditions.WarningConditionRows[0].Offset = new DayOffset(2);
        period.EndDate = new DateOnly(2026, 12, 1);
        var invocationCount = repositoryMock.Invocations.Count;

        period.StartDate = new DateOnly(2026, 12, 1);

        Assert.Equal(invocationCount + 1, repositoryMock.Invocations.Count);
        repositoryMock.Verify(
            r => r.GetDailyForecastAsync(TestLocationWeatherUseCase.TokyoCoordinate, It.Is<IReadOnlySet<DateOnly>>(d => d.SetEquals(Dates(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 3)))), It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact]
    public async Task 場所を変更すると新しい場所で天気取得が要求される()
    {
        var repositoryMock = CreateRepositoryMock();
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var warningConditions = new WarningConditionTableViewModel(period, new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock))));
        var location = await CreateLocation("東京", "東京", "大阪");
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));
        _ = await WeatherRefreshInstructionViewModel.CreateAsync(period, location, warningConditions, weathers);

        location.Location = "大阪";

        repositoryMock.Verify(
            r => r.GetDailyForecastAsync(TestLocationWeatherUseCase.OsakaCoordinate, It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact]
    public async Task 場所が一覧に登録されていない場合は天気を空にし天気取得をしない()
    {
        var repositoryMock = CreateRepositoryMock();
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var warningConditions = new WarningConditionTableViewModel(period, new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock))));
        var location = await CreateLocation("東京", "東京");
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));
        var viewModel = await WeatherRefreshInstructionViewModel.CreateAsync(period, location, warningConditions, weathers);
        var invocationCount = repositoryMock.Invocations.Count;

        location.Location = "大阪";

        Assert.Empty(weathers);
        Assert.Equal(invocationCount, repositoryMock.Invocations.Count);
    }

    [Fact]
    public async Task 天気取得がキャンセルされた場合RefreshAsyncは例外をスローせずに終わる()
    {
        var repositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        var pending = new TaskCompletionSource<IReadOnlyDictionary<DateOnly, WeatherCondition>>();
        repositoryMock.SetupSequence(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>())
            .Returns(pending.Task)
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>());
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var warningConditions = new WarningConditionTableViewModel(period, new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock))));
        var location = await CreateLocation("東京", "東京");
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));
        var viewModel = await WeatherRefreshInstructionViewModel.CreateAsync(period, location, warningConditions, weathers);
        var first = viewModel.RefreshAsync();

        period.StartHour = 14;
        pending.TrySetCanceled();
        var exception = await Record.ExceptionAsync(() => first);

        Assert.Null(exception);
    }

    [Fact]
    public async Task 期間の変更で新しい取得が始まると前回の天気取得のCancellationTokenが取り消される()
    {
        var repositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        repositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>());
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var warningConditions = new WarningConditionTableViewModel(period, new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock))));
        var location = await CreateLocation("東京", "東京");
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));
        var viewModel = await WeatherRefreshInstructionViewModel.CreateAsync(period, location, warningConditions, weathers);
        var pending = new TaskCompletionSource<IReadOnlyDictionary<DateOnly, WeatherCondition>>();
        var tokens = new List<CancellationToken>();
        repositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .Callback<GeoCoordinate, IReadOnlySet<DateOnly>, CancellationToken>((_, _, token) => tokens.Add(token))
            .Returns(pending.Task);
        var first = viewModel.RefreshAsync();

        period.StartHour = 14;

        Assert.True(tokens[0].IsCancellationRequested);
        pending.TrySetResult(new Dictionary<DateOnly, WeatherCondition>());
        await first;
    }

    [Fact]
    public async Task 終了時刻が00時00分の場合は終了日の前日までの日付で天気取得が要求される()
    {
        var repositoryMock = CreateRepositoryMock();
        var period = new SchedulePeriodInputViewModel(new SchedulePeriod(
            new ScheduleStartDate(new DateOnly(2026, 11, 23)),
            new DateOnly(2026, 11, 24),
            new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(0, 0))));
        var warningConditions = new WarningConditionTableViewModel(period, new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock))));
        var location = await CreateLocation("東京", "東京");
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));

        _ = await WeatherRefreshInstructionViewModel.CreateAsync(period, location, warningConditions, weathers);

        repositoryMock.Verify(
            r => r.GetDailyForecastAsync(TestLocationWeatherUseCase.TokyoCoordinate, It.Is<IReadOnlySet<DateOnly>>(d => d.SetEquals(Dates(new DateOnly(2026, 11, 23)))), It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact]
    public async Task 期間が不正な場合は天気取得をせず保持している天気を空にする()
    {
        var repositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        repositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain });
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23));
        var warningConditions = new WarningConditionTableViewModel(period, new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock))));
        var location = await CreateLocation("東京", "東京");
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));
        _ = await WeatherRefreshInstructionViewModel.CreateAsync(period, location, warningConditions, weathers);
        Assert.NotEmpty(weathers);
        var invocationCount = repositoryMock.Invocations.Count;

        period.EndDate = new DateOnly(2026, 11, 22);

        Assert.Empty(weathers);
        Assert.Equal(invocationCount, repositoryMock.Invocations.Count);
    }

}
