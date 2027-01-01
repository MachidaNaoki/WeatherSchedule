using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class ScheduleUpdateViewModelTests
{
    private static async Task<ScheduleLocationInputViewModel> CreateLocationViewModel(LocationName? initialLocation = null)
    {
        var queryRepositoryMock = new Mock<IScheduleLocationQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<LocationName>());
        var getLocationsUseCase = new GetScheduleLocationsUseCase(queryRepositoryMock.Object);

        var viewModel = await ScheduleLocationInputViewModel.CreateAsync(TestScopeFactory.Of(getLocationsUseCase), initialLocation);
        return viewModel;
    }

    private static WarningConditionTableViewModel CreateWarningConditions(SchedulePeriodInputViewModel period)
    {
        var repositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        var weathers = new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));
        return new WarningConditionTableViewModel(period, weathers);
    }

    private static async Task<(ScheduleTitleDescriptionInputViewModel TitleDescription, SchedulePeriodInputViewModel Period, ScheduleLocationInputViewModel Location)> CreateInputs()
    {
        var titleDescription = new ScheduleTitleDescriptionInputViewModel
        {
            Title = "会議",
        };
        var period = new SchedulePeriodInputViewModel(new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)),
            new DateOnly(2026, 11, 23),
            new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30))));
        var location = await CreateLocationViewModel(new LocationName("東京"));
        return (titleDescription, period, location);
    }

    private static Schedule CreateExistingSchedule(string id, string version)
    {
        var identity = new ScheduleIdentity(new ScheduleId(id), version);
        var title = new ScheduleTitle("元の予定");
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 21)), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        return new Schedule(identity, title, period, new LocationName("大阪"), new ScheduleDescription(""), null);
    }

    private static (ScheduleUpdateViewModel ViewModel, Mock<IScheduleRepository> RepositoryMock) CreateViewModel(
        ScheduleTitleDescriptionInputViewModel titleDescription,
        SchedulePeriodInputViewModel period,
        ScheduleLocationInputViewModel location,
        WarningConditionTableViewModel warningConditions)
    {
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(It.IsAny<ScheduleIdentity>())).ReturnsAsync((ScheduleLoadResult)CreateExistingSchedule("event-1", "version-1"));
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<Schedule>())).ReturnsAsync((ScheduleSaveResult)new ScheduleSaveSucceeded());
        var updateUseCase = new UpdateScheduleUseCase(repositoryMock.Object);
        var deleteUseCase = new DeleteScheduleUseCase(repositoryMock.Object);
        var viewModel = new ScheduleUpdateViewModel(TestScopeFactory.Of(updateUseCase), TestScopeFactory.Of(deleteUseCase), new ScheduleIdentity(new ScheduleId("event-1"), "version-1"), titleDescription, period, location, warningConditions);
        return (viewModel, repositoryMock);
    }

    private static (ScheduleUpdateViewModel ViewModel, Mock<IScopeFactory<UpdateScheduleUseCase>> UpdateScopeFactoryMock) CreateViewModelWithUpdateScopeMock(
        ScheduleTitleDescriptionInputViewModel titleDescription,
        SchedulePeriodInputViewModel period,
        ScheduleLocationInputViewModel location,
        WarningConditionTableViewModel warningConditions)
    {
        var updateScopeFactoryMock = TestScopeFactory.CreateMock(new UpdateScheduleUseCase(new Mock<IScheduleRepository>().Object), new Mock<IScope<UpdateScheduleUseCase>>());
        var viewModel = new ScheduleUpdateViewModel(updateScopeFactoryMock.Object, TestScopeFactory.Of(new DeleteScheduleUseCase(new Mock<IScheduleRepository>().Object)), new ScheduleIdentity(new ScheduleId("event-1"), "version-1"), titleDescription, period, location, warningConditions);
        return (viewModel, updateScopeFactoryMock);
    }

    private static WarningConditionTableViewModel CreateWarningConditionsWithRain(SchedulePeriodInputViewModel period)
    {
        var table = CreateWarningConditions(period);
        table.AddWarningConditionRowButtonClickedCommand.Execute(null);
        table.WarningConditionRows[^1].Offset = new DayOffset(-1);
        table.WarningConditionRows[^1].WeatherCheck(WeatherCondition.Rain).IsChecked = true;
        return table;
    }

    [Fact]
    public async Task 更新ボタンをクリックすると入力されている値で更新UseCaseが呼ばれ保存される()
    {
        var (titleDescription, period, location) = await CreateInputs();
        titleDescription.Description = "説明";
        var (viewModel, repositoryMock) = CreateViewModel(titleDescription, period, location, CreateWarningConditionsWithRain(period));
        var expectedTitle = new ScheduleTitle("会議");
        var expectedPeriod = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)),
            new DateOnly(2026, 11, 23),
            new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30)));
        var expectedLocation = new LocationName("東京");
        var expectedDescription = new ScheduleDescription("説明");

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        repositoryMock.Verify(
            r => r.SaveAsync(It.Is<Schedule>(s => s.Title == expectedTitle && s.Period == expectedPeriod && s.Location == expectedLocation && s.Description == expectedDescription
                && s.WarningConditions != null && s.WarningConditions.Conditions.Count == 1 && s.WarningConditions.Conditions[new DayOffset(-1)].IsTriggered(WeatherCondition.Rain))),
            Times.Once());
    }

    [Fact]
    public async Task 警告条件の行が無い場合警告条件無しのnullで更新される()
    {
        var (titleDescription, period, location) = await CreateInputs();
        var (viewModel, repositoryMock) = CreateViewModel(titleDescription, period, location, CreateWarningConditions(period));

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        repositoryMock.Verify(r => r.SaveAsync(It.Is<Schedule>(s => s.WarningConditions == null)), Times.Once());
    }

    [Fact]
    public async Task 終日の場合開始終了時刻がnullで更新される()
    {
        var (titleDescription, period, location) = await CreateInputs();
        period.IsAllDay = true;
        var (viewModel, repositoryMock) = CreateViewModel(titleDescription, period, location, CreateWarningConditions(period));
        var expectedPeriod = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)),
            new DateOnly(2026, 11, 23),
            new ScheduleTimeRange(null, null));

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        repositoryMock.Verify(
            r => r.SaveAsync(It.Is<Schedule>(s => s.Period == expectedPeriod)),
            Times.Once());
    }

    [Fact]
    public async Task 更新に成功するとUpdateSucceededイベントが発火する()
    {
        var (titleDescription, period, location) = await CreateInputs();
        var (viewModel, _) = CreateViewModel(titleDescription, period, location, CreateWarningConditions(period));
        var raised = false;
        viewModel.UpdateSucceeded += (_, _) => raised = true;

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        Assert.True(raised);
    }

    [Fact]
    public async Task 終了日時が開始日時より前の場合期間の修正を促すメッセージでUpdateFailedイベントが発火する()
    {
        var (titleDescription, period, location) = await CreateInputs();
        period.EndHour = 10;
        period.EndMinute = 0;
        var (viewModel, _) = CreateViewModel(titleDescription, period, location, CreateWarningConditions(period));
        string? errorMessage = null;
        viewModel.UpdateFailed += (_, message) => errorMessage = message;

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal("終了日時は開始日時以降にしてください。", errorMessage);
    }

    [Fact]
    public async Task 終了日時が開始日時より前の場合更新UseCaseのScopeを作らない()
    {
        var (titleDescription, period, location) = await CreateInputs();
        period.EndHour = 10;
        period.EndMinute = 0;
        var updateScopeFactoryMock = TestScopeFactory.CreateMock(new UpdateScheduleUseCase(new Mock<IScheduleRepository>().Object), new Mock<IScope<UpdateScheduleUseCase>>());
        var viewModel = new ScheduleUpdateViewModel(updateScopeFactoryMock.Object, TestScopeFactory.Of(new DeleteScheduleUseCase(new Mock<IScheduleRepository>().Object)), new ScheduleIdentity(new ScheduleId("event-1"), "version-1"), titleDescription, period, location, CreateWarningConditions(period));

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        updateScopeFactoryMock.Verify(f => f.Create(), Times.Never());
    }

    [Fact]
    public async Task 警告条件の日付が重複している場合日付の修正を促すメッセージでUpdateFailedイベントが発火する()
    {
        var (titleDescription, period, location) = await CreateInputs();
        var warningConditions = CreateWarningConditions(period);
        warningConditions.AddWarningConditionRowButtonClickedCommand.Execute(null);
        warningConditions.WarningConditionRows[0].WeatherCheck(WeatherCondition.Rain).IsChecked = true;
        warningConditions.AddWarningConditionRowButtonClickedCommand.Execute(null);
        warningConditions.WarningConditionRows[1].WeatherCheck(WeatherCondition.Snow).IsChecked = true;
        var (viewModel, _) = CreateViewModel(titleDescription, period, location, warningConditions);
        string? errorMessage = null;
        viewModel.UpdateFailed += (_, message) => errorMessage = message;

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal("警告条件の日付が重複しています。", errorMessage);
    }

    [Fact]
    public async Task 警告条件の日付が重複している場合更新UseCaseのScopeを作らない()
    {
        var (titleDescription, period, location) = await CreateInputs();
        var warningConditions = CreateWarningConditions(period);
        warningConditions.AddWarningConditionRowButtonClickedCommand.Execute(null);
        warningConditions.WarningConditionRows[0].WeatherCheck(WeatherCondition.Rain).IsChecked = true;
        warningConditions.AddWarningConditionRowButtonClickedCommand.Execute(null);
        warningConditions.WarningConditionRows[1].WeatherCheck(WeatherCondition.Snow).IsChecked = true;
        var (viewModel, updateScopeFactoryMock) = CreateViewModelWithUpdateScopeMock(titleDescription, period, location, warningConditions);

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        updateScopeFactoryMock.Verify(f => f.Create(), Times.Never());
    }

    [Fact]
    public async Task 他で変更されているとメッセージでUpdateFailedイベントが発火する()
    {
        var (titleDescription, period, location) = await CreateInputs();
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(It.IsAny<ScheduleIdentity>()))
            .ReturnsAsync((ScheduleLoadResult)new ScheduleLoadChangedByOthers());
        var updateUseCase = new UpdateScheduleUseCase(repositoryMock.Object);
        var deleteUseCase = new DeleteScheduleUseCase(repositoryMock.Object);
        var viewModel = new ScheduleUpdateViewModel(TestScopeFactory.Of(updateUseCase), TestScopeFactory.Of(deleteUseCase), new ScheduleIdentity(new ScheduleId("event-1"), "version-1"), titleDescription, period, location, CreateWarningConditions(period));
        string? errorMessage = null;
        viewModel.UpdateFailed += (_, message) => errorMessage = message;
        var succeeded = false;
        viewModel.UpdateSucceeded += (_, _) => succeeded = true;

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal("予定が他で変更されているため保存できませんでした。最新の情報を取得し直してください。", errorMessage);
        Assert.False(succeeded);
    }

    [Fact]
    public async Task 削除ボタンをクリックするとDeleteConfirmationRequestedイベントが発火する()
    {
        var (titleDescription, period, location) = await CreateInputs();
        var (viewModel, repositoryMock) = CreateViewModel(titleDescription, period, location, CreateWarningConditions(period));
        var raised = false;
        viewModel.DeleteConfirmationRequested += (_, _) => raised = true;

        viewModel.DeleteButtonClickedCommand.Execute(null);

        Assert.True(raised);
        repositoryMock.Verify(r => r.LoadAsync(It.IsAny<ScheduleIdentity>()), Times.Never());
    }

    [Fact]
    public async Task DeleteAsyncを呼ぶと削除UseCaseが呼ばれ保存される()
    {
        var (titleDescription, period, location) = await CreateInputs();
        var (viewModel, repositoryMock) = CreateViewModel(titleDescription, period, location, CreateWarningConditions(period));

        await viewModel.DeleteAsync();

        repositoryMock.Verify(
            r => r.SaveAsync(It.Is<Schedule>(s => s.IsDeleted)),
            Times.Once());
    }

    [Fact]
    public async Task DeleteAsyncが成功するとDeleteSucceededイベントが発火する()
    {
        var (titleDescription, period, location) = await CreateInputs();
        var (viewModel, _) = CreateViewModel(titleDescription, period, location, CreateWarningConditions(period));
        var raised = false;
        viewModel.DeleteSucceeded += (_, _) => raised = true;

        await viewModel.DeleteAsync();

        Assert.True(raised);
    }

    [Fact]
    public async Task DeleteAsyncで他で変更されているとメッセージでDeleteFailedイベントが発火する()
    {
        var (titleDescription, period, location) = await CreateInputs();
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(It.IsAny<ScheduleIdentity>()))
            .ReturnsAsync((ScheduleLoadResult)new ScheduleLoadChangedByOthers());
        var updateUseCase = new UpdateScheduleUseCase(repositoryMock.Object);
        var deleteUseCase = new DeleteScheduleUseCase(repositoryMock.Object);
        var viewModel = new ScheduleUpdateViewModel(TestScopeFactory.Of(updateUseCase), TestScopeFactory.Of(deleteUseCase), new ScheduleIdentity(new ScheduleId("event-1"), "version-1"), titleDescription, period, location, CreateWarningConditions(period));
        string? errorMessage = null;
        viewModel.DeleteFailed += (_, message) => errorMessage = message;
        var succeeded = false;
        viewModel.DeleteSucceeded += (_, _) => succeeded = true;

        await viewModel.DeleteAsync();

        Assert.Equal("予定が他で変更されているため削除できませんでした。最新の情報を取得し直してください。", errorMessage);
        Assert.False(succeeded);
    }

    [Fact]
    public async Task 更新ボタンをクリックすると更新UseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var (titleDescription, period, location) = await CreateInputs();
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(It.IsAny<ScheduleIdentity>())).ReturnsAsync((ScheduleLoadResult)CreateExistingSchedule("event-1", "version-1"));
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<Schedule>()))
            .Callback(() => calls.Add("保存"))
            .ReturnsAsync((ScheduleSaveResult)new ScheduleSaveSucceeded());
        var updateScopeMock = new Mock<IScope<UpdateScheduleUseCase>>();
        updateScopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var updateScopeFactoryMock = TestScopeFactory.CreateMock(new UpdateScheduleUseCase(repositoryMock.Object), updateScopeMock);
        var viewModel = new ScheduleUpdateViewModel(
            updateScopeFactoryMock.Object,
            TestScopeFactory.Of(new DeleteScheduleUseCase(repositoryMock.Object)),
            new ScheduleIdentity(new ScheduleId("event-1"), "version-1"),
            titleDescription,
            period,
            location,
            CreateWarningConditions(period));

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        updateScopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "保存", "破棄" }, calls);
    }

    [Fact]
    public async Task 他で変更されていても更新UseCaseのScopeは破棄される()
    {
        var (titleDescription, period, location) = await CreateInputs();
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(It.IsAny<ScheduleIdentity>()))
            .ReturnsAsync((ScheduleLoadResult)new ScheduleLoadChangedByOthers());
        var updateScopeMock = new Mock<IScope<UpdateScheduleUseCase>>();
        var updateScopeFactoryMock = TestScopeFactory.CreateMock(new UpdateScheduleUseCase(repositoryMock.Object), updateScopeMock);
        var viewModel = new ScheduleUpdateViewModel(updateScopeFactoryMock.Object, TestScopeFactory.Of(new DeleteScheduleUseCase(repositoryMock.Object)), new ScheduleIdentity(new ScheduleId("event-1"), "version-1"), titleDescription, period, location, CreateWarningConditions(period));

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        updateScopeFactoryMock.Verify(f => f.Create(), Times.Once());
        updateScopeMock.Verify(s => s.DisposeAsync(), Times.Once());
    }

    [Fact]
    public async Task DeleteAsyncは削除UseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var (titleDescription, period, location) = await CreateInputs();
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(It.IsAny<ScheduleIdentity>())).ReturnsAsync((ScheduleLoadResult)CreateExistingSchedule("event-1", "version-1"));
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<Schedule>()))
            .Callback(() => calls.Add("保存"))
            .ReturnsAsync((ScheduleSaveResult)new ScheduleSaveSucceeded());
        var deleteScopeMock = new Mock<IScope<DeleteScheduleUseCase>>();
        deleteScopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var deleteScopeFactoryMock = TestScopeFactory.CreateMock(new DeleteScheduleUseCase(repositoryMock.Object), deleteScopeMock);
        var viewModel = new ScheduleUpdateViewModel(
            TestScopeFactory.Of(new UpdateScheduleUseCase(repositoryMock.Object)),
            deleteScopeFactoryMock.Object,
            new ScheduleIdentity(new ScheduleId("event-1"), "version-1"),
            titleDescription,
            period,
            location,
            CreateWarningConditions(period));

        await viewModel.DeleteAsync();

        deleteScopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "保存", "破棄" }, calls);
    }
}
