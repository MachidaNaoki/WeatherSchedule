using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class CalendarViewModelTests
{
    private static ColumnHeaderViewModel CreateColumnHeader(DateOnly firstDay)
    {
        return new ColumnHeaderViewModel(TimeProvider.System) { FirstDay = firstDay };
    }

    private static ScheduleOutline CreateSchedule(string title, DateOnly date, string scheduleId)
    {
        return new ScheduleOutline(
            new ScheduleId(scheduleId),
            new ScheduleTitle(title),
            new SchedulePeriod(new ScheduleStartDate(date), date, new ScheduleTimeRange(null, null)),
            null);
    }

    private static LocationGroupedSchedules NoSchedules() => new(
        null,
        new LocationGroupedScheduleOutlines(new Dictionary<LocationName, ScheduleOutlines>()),
        new RegisteredLocationScheduleOutlines(
            new LocationGroupedScheduleOutlines(new Dictionary<LocationName, ScheduleOutlines>()),
            new Dictionary<LocationName, GeoCoordinate>()));

    // 登録済みの場所の予定1件と、場所の無い予定(省略可)。カレンダー画面のテストでは座標を見ないため、座標は(0, 0)とする
    private static LocationGroupedSchedules CreateSchedules(string registeredLocation, ScheduleOutline schedule, ScheduleOutline? noLocationSchedule = null)
    {
        var location = new LocationName(registeredLocation);
        return NoSchedules() with
        {
            NoLocation = noLocationSchedule is null ? null : new ScheduleOutlines([noLocationSchedule]),
            Registered = new RegisteredLocationScheduleOutlines(
                new LocationGroupedScheduleOutlines(new Dictionary<LocationName, ScheduleOutlines> { [location] = new([schedule]) }),
                new Dictionary<LocationName, GeoCoordinate> { [location] = new(0m, 0m) }),
        };
    }

    private static Mock<ILocationGroupedScheduleQueryService> CreateQueryServiceMock(LocationGroupedSchedules schedules)
    {
        var mock = new Mock<ILocationGroupedScheduleQueryService>();
        mock.Setup(q => q.GetAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>())).ReturnsAsync(schedules);
        return mock;
    }

    // 天気は常に空で返す(カレンダー画面のテストでは天気の中身を見ないため)。
    private static GetSchedulesGroupedByLocationUseCase CreateUseCase(Mock<ILocationGroupedScheduleQueryService> queryServiceMock)
    {
        var weatherMock = new Mock<IWeatherQueryRepository>();
        weatherMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>>());
        return new GetSchedulesGroupedByLocationUseCase(queryServiceMock.Object, weatherMock.Object);
    }

    [Fact]
    public async Task 生成時に表示期間でUseCaseを呼び登録有無のグループを保持する()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var queryServiceMock = new Mock<ILocationGroupedScheduleQueryService>();
        queryServiceMock.Setup(q => q.GetAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateSchedules(
                "東京",
                CreateSchedule("会議", new DateOnly(2026, 11, 23), "event-id"),
                noLocationSchedule: CreateSchedule("予定", new DateOnly(2026, 11, 23), "event-id-2")));
        var useCase = CreateUseCase(queryServiceMock);

        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);

        Assert.Equal("東京", Assert.Single(viewModel.RegisteredLocationGroups).LocationName);
        Assert.Equal(string.Empty, Assert.Single(viewModel.UnregisteredLocationGroups).LocationName);
    }

    [Fact]
    public async Task 列ヘッダーのFirstDayを変更すると再取得されグループが更新される()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var queryServiceMock = new Mock<ILocationGroupedScheduleQueryService>();
        queryServiceMock.Setup(q => q.GetAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(NoSchedules());
        queryServiceMock.Setup(q => q.GetAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 12, 1), new DateTime(2026, 12, 8)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateSchedules("大阪", CreateSchedule("会議", new DateOnly(2026, 12, 1), "event-id")));
        var useCase = CreateUseCase(queryServiceMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);

        columnHeader.FirstDay = new DateOnly(2026, 12, 1);

        Assert.Equal("大阪", Assert.Single(viewModel.RegisteredLocationGroups).LocationName);
    }

    [Fact]
    public async Task 再取得に失敗すると予定の表示が空になる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30));
        var queryServiceMock = new Mock<ILocationGroupedScheduleQueryService>();
        queryServiceMock.SetupSequence(q => q.GetAsync(period, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateSchedules(
                "東京",
                CreateSchedule("会議", new DateOnly(2026, 11, 23), "event-id"),
                noLocationSchedule: CreateSchedule("予定", new DateOnly(2026, 11, 23), "event-id-2")))
            .ThrowsAsync(new InvalidOperationException("取得失敗", new Exception()));
        var useCase = CreateUseCase(queryServiceMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);

        await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.ReloadMenuItemClickedCommand.ExecuteAsync(null));

        Assert.Empty(viewModel.RegisteredLocationGroups);
        Assert.Empty(viewModel.UnregisteredLocationGroups);
    }

    [Fact]
    public async Task 予定取得中に新たな変更が発生すると前回のリクエストのキャンセルトークンがキャンセルされる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var pending = new TaskCompletionSource<LocationGroupedSchedules>();
        var requestedTokens = new List<CancellationToken>();
        // 1回目(生成時)は即完了、2回目は保留中にし、3回目の変更で2回目がキャンセルされることを確認する。
        var queryServiceMock = new Mock<ILocationGroupedScheduleQueryService>();
        queryServiceMock.Setup(q => q.GetAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()))
            .Callback<ScheduleRetrievalPeriod, CancellationToken>((_, token) => requestedTokens.Add(token))
            .Returns(() => requestedTokens.Count == 2 ? pending.Task : Task.FromResult(NoSchedules()));
        var useCase = CreateUseCase(queryServiceMock);
        _ = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);
        columnHeader.FirstDay = new DateOnly(2026, 11, 24);

        columnHeader.FirstDay = new DateOnly(2026, 11, 25);

        Assert.True(requestedTokens[1].IsCancellationRequested);
    }

    [Fact]
    public async Task 予定取得がキャンセルされた場合ReloadMenuItemClickedCommandは例外を投げずに終わる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var pending = new TaskCompletionSource<LocationGroupedSchedules>();
        var queryServiceMock = new Mock<ILocationGroupedScheduleQueryService>();
        queryServiceMock.SetupSequence(q => q.GetAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(NoSchedules())
            .Returns(pending.Task)
            .ReturnsAsync(NoSchedules());
        var useCase = CreateUseCase(queryServiceMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);
        var first = viewModel.ReloadMenuItemClickedCommand.ExecuteAsync(null);

        columnHeader.FirstDay = new DateOnly(2026, 11, 24);
        pending.TrySetCanceled();
        var exception = await Record.ExceptionAsync(() => first);

        Assert.Null(exception);
    }

    [Fact]
    public async Task スケジュールのEditRequestedCommand実行でScheduleIdを持つScheduleEditRequestedイベントが発火する()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var queryServiceMock = CreateQueryServiceMock(CreateSchedules("東京", CreateSchedule("会議", new DateOnly(2026, 11, 23), "event-id")));
        var useCase = CreateUseCase(queryServiceMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);
        ScheduleEditRequest? raisedRequest = null;
        viewModel.ScheduleEditRequested += (_, request) => raisedRequest = request;

        await viewModel.RegisteredLocationGroups[0].Schedules[0].EditRequestedCommand.ExecuteAsync(null);

        Assert.NotNull(raisedRequest);
        Assert.Equal(new ScheduleId("event-id"), raisedRequest!.ScheduleId);
    }

    [Fact]
    public async Task ScheduleEditWindowClosedAsyncを呼ぶと再度UseCaseが呼ばれる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var expectedPeriod = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30));
        var queryServiceMock = CreateQueryServiceMock(NoSchedules());
        var useCase = CreateUseCase(queryServiceMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);
        queryServiceMock.Invocations.Clear();

        await viewModel.ScheduleEditWindowClosedAsync();

        queryServiceMock.Verify(q => q.GetAsync(expectedPeriod, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task ScheduleRegistrationWindowClosedAsyncを呼ぶと再度UseCaseが呼ばれる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var expectedPeriod = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30));
        var queryServiceMock = CreateQueryServiceMock(NoSchedules());
        var useCase = CreateUseCase(queryServiceMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);
        queryServiceMock.Invocations.Clear();

        await viewModel.ScheduleRegistrationWindowClosedAsync();

        queryServiceMock.Verify(q => q.GetAsync(expectedPeriod, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task LocationMasterWindowClosedAsyncを呼ぶと再度UseCaseが呼ばれる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var expectedPeriod = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30));
        var queryServiceMock = CreateQueryServiceMock(NoSchedules());
        var useCase = CreateUseCase(queryServiceMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);
        queryServiceMock.Invocations.Clear();

        await viewModel.LocationMasterWindowClosedAsync();

        queryServiceMock.Verify(q => q.GetAsync(expectedPeriod, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task ReloadMenuItemClickedCommandを実行すると再度UseCaseが呼ばれる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var expectedPeriod = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30));
        var queryServiceMock = CreateQueryServiceMock(NoSchedules());
        var useCase = CreateUseCase(queryServiceMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);
        queryServiceMock.Invocations.Clear();

        await viewModel.ReloadMenuItemClickedCommand.ExecuteAsync(null);

        queryServiceMock.Verify(q => q.GetAsync(expectedPeriod, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task LocationMasterMenuItemClickedCommandを実行するとOpenLocationMasterRequestedイベントが発火する()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var useCase = CreateUseCase(CreateQueryServiceMock(NoSchedules()));
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);
        var raised = false;
        viewModel.OpenLocationMasterRequested += (_, _) => raised = true;

        viewModel.LocationMasterMenuItemClickedCommand.Execute(null);

        Assert.True(raised);
    }

    [Fact]
    public async Task ScheduleRegistrationMenuItemClickedCommandを実行するとOpenScheduleRegistrationRequestedイベントが発火する()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var useCase = CreateUseCase(CreateQueryServiceMock(NoSchedules()));
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), columnHeader);
        var raised = false;
        viewModel.OpenScheduleRegistrationRequested += (_, _) => raised = true;

        viewModel.ScheduleRegistrationMenuItemClickedCommand.Execute(null);

        Assert.True(raised);
    }

    [Fact]
    public async Task 生成時の取得は取得UseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var queryServiceMock = new Mock<ILocationGroupedScheduleQueryService>();
        queryServiceMock.Setup(q => q.GetAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("取得"))
            .ReturnsAsync(NoSchedules());
        var useCase = CreateUseCase(queryServiceMock);
        var scopeMock = new Mock<IScope<GetSchedulesGroupedByLocationUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(useCase, scopeMock);

        await CalendarViewModel.CreateAsync(scopeFactoryMock.Object, columnHeader);

        scopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "取得", "破棄" }, calls);
    }

    [Fact]
    public async Task ReloadMenuItemClickedCommandを実行するたびに取得UseCaseのScopeを作り実行後に破棄する()
    {
        var calls = new List<string>();
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var queryServiceMock = new Mock<ILocationGroupedScheduleQueryService>();
        queryServiceMock.Setup(q => q.GetAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("取得"))
            .ReturnsAsync(NoSchedules());
        var useCase = CreateUseCase(queryServiceMock);
        var scopeMock = new Mock<IScope<GetSchedulesGroupedByLocationUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(useCase, scopeMock);
        var viewModel = await CalendarViewModel.CreateAsync(scopeFactoryMock.Object, columnHeader);
        calls.Clear();

        await viewModel.ReloadMenuItemClickedCommand.ExecuteAsync(null);

        scopeFactoryMock.Verify(f => f.Create(), Times.Exactly(2));
        Assert.Equal(new List<string> { "取得", "破棄" }, calls);
    }
}
