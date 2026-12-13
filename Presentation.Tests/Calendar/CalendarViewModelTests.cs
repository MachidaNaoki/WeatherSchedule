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

    private static LogoutUseCase CreateLogoutUseCase()
    {
        return new LogoutUseCase(new Mock<IGoogleAccountAuthenticator>().Object);
    }

    private static ScheduleReadModel CreateSchedule(string title, string? location, DateOnly date, string scheduleId)
    {
        return new ScheduleReadModel(
            new ScheduleId(scheduleId),
            new ScheduleTitle(title),
            new SchedulePeriod(new ScheduleStartDate(date), date, new ScheduleTimeRange(null, null)),
            location is null ? null : new LocationName(location),
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>()));
    }

    private static IReadOnlyList<ScheduleReadModel> NoSchedules() => Array.Empty<ScheduleReadModel>();

    private static Mock<IScheduleListQueryRepository> CreateScheduleListMock(params ScheduleReadModel[] schedules)
    {
        var mock = new Mock<IScheduleListQueryRepository>();
        mock.Setup(r => r.ListAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>())).ReturnsAsync(schedules);
        return mock;
    }

    // 予定一覧のMockと、位置情報マスタに登録済みの場所名を渡してUseCaseを組み立てる。
    // 登録済みの場所は座標(0, 0)で返し、天気は常に空で返す(カレンダー画面のテストでは天気の中身を見ないため)。
    private static GetSchedulesGroupedByLocationUseCase CreateUseCase(Mock<IScheduleListQueryRepository> scheduleListMock, params string[] registeredLocationNames)
    {
        var coordinatesMock = new Mock<IRegisteredLocationCoordinatesQueryRepository>();
        coordinatesMock.Setup(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlySet<LocationName> names, CancellationToken _) => registeredLocationNames
                .Select(name => new LocationName(name))
                .Where(names.Contains)
                .ToDictionary(name => name, _ => new GeoCoordinate(0m, 0m)));
        var weatherMock = new Mock<IWeatherQueryRepository>();
        weatherMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>>());
        return new GetSchedulesGroupedByLocationUseCase(scheduleListMock.Object, coordinatesMock.Object, weatherMock.Object);
    }

    [Fact]
    public async Task 生成時に表示期間でUseCaseを呼び登録有無のグループを保持する()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var scheduleListMock = new Mock<IScheduleListQueryRepository>();
        scheduleListMock.Setup(r => r.ListAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                CreateSchedule("会議", "東京", new DateOnly(2026, 11, 23), "event-id"),
                CreateSchedule("予定", null, new DateOnly(2026, 11, 23), "event-id-2"),
            });
        var useCase = CreateUseCase(scheduleListMock, "東京");

        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);

        Assert.Equal("東京", Assert.Single(viewModel.RegisteredLocationGroups).LocationName);
        Assert.Equal(string.Empty, Assert.Single(viewModel.UnregisteredLocationGroups).LocationName);
    }

    [Fact]
    public async Task 列ヘッダーのFirstDayを変更すると再取得されグループが更新される()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var scheduleListMock = new Mock<IScheduleListQueryRepository>();
        scheduleListMock.Setup(r => r.ListAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(NoSchedules());
        scheduleListMock.Setup(r => r.ListAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 12, 1), new DateTime(2026, 12, 8)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { CreateSchedule("会議", "大阪", new DateOnly(2026, 12, 1), "event-id") });
        var useCase = CreateUseCase(scheduleListMock, "大阪");
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);

        columnHeader.FirstDay = new DateOnly(2026, 12, 1);

        Assert.Equal("大阪", Assert.Single(viewModel.RegisteredLocationGroups).LocationName);
    }

    [Fact]
    public async Task 再取得に失敗すると予定の表示が空になる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30));
        var scheduleListMock = new Mock<IScheduleListQueryRepository>();
        scheduleListMock.SetupSequence(r => r.ListAsync(period, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                CreateSchedule("会議", "東京", new DateOnly(2026, 11, 23), "event-id"),
                CreateSchedule("予定", null, new DateOnly(2026, 11, 23), "event-id-2"),
            })
            .ThrowsAsync(new InvalidOperationException("取得失敗", new Exception()));
        var useCase = CreateUseCase(scheduleListMock, "東京");
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);

        await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.ReloadMenuItemClickedCommand.ExecuteAsync(null));

        Assert.Empty(viewModel.RegisteredLocationGroups);
        Assert.Empty(viewModel.UnregisteredLocationGroups);
    }

    [Fact]
    public async Task 予定取得中に新たな変更が発生すると前回のリクエストのキャンセルトークンがキャンセルされる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var pending = new TaskCompletionSource<IReadOnlyList<ScheduleReadModel>>();
        var requestedTokens = new List<CancellationToken>();
        // 1回目(生成時)は即完了、2回目は保留中にし、3回目の変更で2回目がキャンセルされることを確認する。
        var scheduleListMock = new Mock<IScheduleListQueryRepository>();
        scheduleListMock.Setup(r => r.ListAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()))
            .Callback<ScheduleRetrievalPeriod, CancellationToken>((_, token) => requestedTokens.Add(token))
            .Returns(() => requestedTokens.Count == 2 ? pending.Task : Task.FromResult(NoSchedules()));
        var useCase = CreateUseCase(scheduleListMock);
        _ = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);
        columnHeader.FirstDay = new DateOnly(2026, 11, 24);

        columnHeader.FirstDay = new DateOnly(2026, 11, 25);

        Assert.True(requestedTokens[1].IsCancellationRequested);
    }

    [Fact]
    public async Task 予定取得がキャンセルされた場合ReloadMenuItemClickedCommandは例外を投げずに終わる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var pending = new TaskCompletionSource<IReadOnlyList<ScheduleReadModel>>();
        var scheduleListMock = new Mock<IScheduleListQueryRepository>();
        scheduleListMock.SetupSequence(r => r.ListAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(NoSchedules())
            .Returns(pending.Task)
            .ReturnsAsync(NoSchedules());
        var useCase = CreateUseCase(scheduleListMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);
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
        var scheduleListMock = CreateScheduleListMock(CreateSchedule("会議", "東京", new DateOnly(2026, 11, 23), "event-id"));
        var useCase = CreateUseCase(scheduleListMock, "東京");
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);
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
        var scheduleListMock = CreateScheduleListMock();
        var useCase = CreateUseCase(scheduleListMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);
        scheduleListMock.Invocations.Clear();

        await viewModel.ScheduleEditWindowClosedAsync();

        scheduleListMock.Verify(r => r.ListAsync(expectedPeriod, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task ScheduleRegistrationWindowClosedAsyncを呼ぶと再度UseCaseが呼ばれる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var expectedPeriod = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30));
        var scheduleListMock = CreateScheduleListMock();
        var useCase = CreateUseCase(scheduleListMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);
        scheduleListMock.Invocations.Clear();

        await viewModel.ScheduleRegistrationWindowClosedAsync();

        scheduleListMock.Verify(r => r.ListAsync(expectedPeriod, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task LocationMasterWindowClosedAsyncを呼ぶと再度UseCaseが呼ばれる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var expectedPeriod = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30));
        var scheduleListMock = CreateScheduleListMock();
        var useCase = CreateUseCase(scheduleListMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);
        scheduleListMock.Invocations.Clear();

        await viewModel.LocationMasterWindowClosedAsync();

        scheduleListMock.Verify(r => r.ListAsync(expectedPeriod, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task ReloadMenuItemClickedCommandを実行すると再度UseCaseが呼ばれる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var expectedPeriod = new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 30));
        var scheduleListMock = CreateScheduleListMock();
        var useCase = CreateUseCase(scheduleListMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);
        scheduleListMock.Invocations.Clear();

        await viewModel.ReloadMenuItemClickedCommand.ExecuteAsync(null);

        scheduleListMock.Verify(r => r.ListAsync(expectedPeriod, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task LocationMasterMenuItemClickedCommandを実行するとOpenLocationMasterRequestedイベントが発火する()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var useCase = CreateUseCase(CreateScheduleListMock());
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);
        var raised = false;
        viewModel.OpenLocationMasterRequested += (_, _) => raised = true;

        viewModel.LocationMasterMenuItemClickedCommand.Execute(null);

        Assert.True(raised);
    }

    [Fact]
    public async Task ScheduleRegistrationMenuItemClickedCommandを実行するとOpenScheduleRegistrationRequestedイベントが発火する()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var useCase = CreateUseCase(CreateScheduleListMock());
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);
        var raised = false;
        viewModel.OpenScheduleRegistrationRequested += (_, _) => raised = true;

        viewModel.ScheduleRegistrationMenuItemClickedCommand.Execute(null);

        Assert.True(raised);
    }

    [Fact]
    public async Task LogoutMenuItemClickedCommandを実行するとLogoutConfirmationRequestedイベントが発火する()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var useCase = CreateUseCase(CreateScheduleListMock());
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);
        var raised = false;
        viewModel.LogoutConfirmationRequested += (_, _) => raised = true;

        viewModel.LogoutMenuItemClickedCommand.Execute(null);

        Assert.True(raised);
    }

    [Fact]
    public async Task LogoutAsyncを呼ぶとLogoutUseCaseが呼ばれる()
    {
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var useCase = CreateUseCase(CreateScheduleListMock());
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), TestScopeFactory.Of(new LogoutUseCase(authenticatorMock.Object)), columnHeader);

        await viewModel.LogoutAsync();

        authenticatorMock.Verify(a => a.LogoutAsync(), Times.Once());
    }

    [Fact]
    public async Task 生成時の取得は取得UseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var scheduleListMock = new Mock<IScheduleListQueryRepository>();
        scheduleListMock.Setup(r => r.ListAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("取得"))
            .ReturnsAsync(NoSchedules());
        var useCase = CreateUseCase(scheduleListMock);
        var scopeMock = new Mock<IScope<GetSchedulesGroupedByLocationUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(useCase, scopeMock);

        await CalendarViewModel.CreateAsync(scopeFactoryMock.Object, TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);

        scopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "取得", "破棄" }, calls);
    }

    [Fact]
    public async Task ReloadMenuItemClickedCommandを実行するたびに取得UseCaseのScopeを作り実行後に破棄する()
    {
        var calls = new List<string>();
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var scheduleListMock = new Mock<IScheduleListQueryRepository>();
        scheduleListMock.Setup(r => r.ListAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("取得"))
            .ReturnsAsync(NoSchedules());
        var useCase = CreateUseCase(scheduleListMock);
        var scopeMock = new Mock<IScope<GetSchedulesGroupedByLocationUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(useCase, scopeMock);
        var viewModel = await CalendarViewModel.CreateAsync(scopeFactoryMock.Object, TestScopeFactory.Of(CreateLogoutUseCase()), columnHeader);
        calls.Clear();

        await viewModel.ReloadMenuItemClickedCommand.ExecuteAsync(null);

        scopeFactoryMock.Verify(f => f.Create(), Times.Exactly(2));
        Assert.Equal(new List<string> { "取得", "破棄" }, calls);
    }

    [Fact]
    public async Task LogoutAsyncはログアウトUseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var columnHeader = CreateColumnHeader(new DateOnly(2026, 11, 23));
        var useCase = CreateUseCase(CreateScheduleListMock());
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        authenticatorMock.Setup(a => a.LogoutAsync()).Callback(() => calls.Add("ログアウト")).Returns(Task.CompletedTask);
        var logoutScopeMock = new Mock<IScope<LogoutUseCase>>();
        logoutScopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var logoutScopeFactoryMock = TestScopeFactory.CreateMock(new LogoutUseCase(authenticatorMock.Object), logoutScopeMock);
        var viewModel = await CalendarViewModel.CreateAsync(TestScopeFactory.Of(useCase), logoutScopeFactoryMock.Object, columnHeader);

        await viewModel.LogoutAsync();

        logoutScopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "ログアウト", "破棄" }, calls);
    }
}
