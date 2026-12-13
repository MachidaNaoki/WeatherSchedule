using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class ScheduleRegistrationViewModelTests
{
    private static async Task<ScheduleLocationInputViewModel> CreateLocationViewModel(LocationName? initialLocation = null)
    {
        var queryRepositoryMock = new Mock<IScheduleLocationQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<LocationName>());
        var getLocationsUseCase = new GetScheduleLocationsUseCase(queryRepositoryMock.Object);

        var viewModel = await ScheduleLocationInputViewModel.CreateAsync(TestScopeFactory.Of(getLocationsUseCase), initialLocation);
        return viewModel;
    }

    private static async Task<(ScheduleTitleDescriptionInputViewModel TitleDescription, SchedulePeriodInputViewModel Period, ScheduleLocationInputViewModel Location)> CreateInputs()
    {
        var titleDescription = new ScheduleTitleDescriptionInputViewModel
        {
            Title = "会議",
        };
        var period = new SchedulePeriodInputViewModel(new SchedulePeriod(
            new DateOnly(2026, 11, 23),
            new DateOnly(2026, 11, 23),
            new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30))));
        var location = await CreateLocationViewModel(new LocationName("東京"));
        return (titleDescription, period, location);
    }

    [Fact]
    public async Task 登録ボタンをクリックすると入力されている値で登録UseCaseが呼ばれ保存される()
    {
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.AddAsync(It.IsAny<Schedule>())).Returns(Task.CompletedTask);
        var registerUseCase = new RegisterScheduleUseCase(repositoryMock.Object);
        var (titleDescription, period, location) = await CreateInputs();
        titleDescription.Description = "説明";
        var viewModel = new ScheduleRegistrationViewModel(TestScopeFactory.Of(registerUseCase), titleDescription, period, location);
        var expectedTitle = new ScheduleTitle("会議");
        var expectedPeriod = new SchedulePeriod(
            new DateOnly(2026, 11, 23),
            new DateOnly(2026, 11, 23),
            new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30)));
        var expectedLocation = new LocationName("東京");
        var expectedDescription = new ScheduleDescription("説明");

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        repositoryMock.Verify(
            r => r.AddAsync(It.Is<Schedule>(s => s.Title == expectedTitle && s.Period == expectedPeriod && s.Location == expectedLocation && s.Description == expectedDescription)),
            Times.Once());
    }

    [Fact]
    public async Task 終日の場合開始終了時刻がnullで登録される()
    {
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.AddAsync(It.IsAny<Schedule>())).Returns(Task.CompletedTask);
        var registerUseCase = new RegisterScheduleUseCase(repositoryMock.Object);
        var (titleDescription, period, location) = await CreateInputs();
        period.IsAllDay = true;
        var viewModel = new ScheduleRegistrationViewModel(TestScopeFactory.Of(registerUseCase), titleDescription, period, location);
        var expectedPeriod = new SchedulePeriod(
            new DateOnly(2026, 11, 23),
            new DateOnly(2026, 11, 23),
            new ScheduleTimeRange(null, null));

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        repositoryMock.Verify(
            r => r.AddAsync(It.Is<Schedule>(s => s.Period == expectedPeriod)),
            Times.Once());
    }

    [Fact]
    public async Task 登録に成功するとRegistrationSucceededイベントが発火する()
    {
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.AddAsync(It.IsAny<Schedule>())).Returns(Task.CompletedTask);
        var registerUseCase = new RegisterScheduleUseCase(repositoryMock.Object);
        var (titleDescription, period, location) = await CreateInputs();
        var viewModel = new ScheduleRegistrationViewModel(TestScopeFactory.Of(registerUseCase), titleDescription, period, location);
        var raised = false;
        viewModel.RegistrationSucceeded += (_, _) => raised = true;

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        Assert.True(raised);
    }

    [Fact]
    public async Task 終了日時が開始日時より前の場合期間の修正を促すメッセージでRegistrationFailedイベントが発火する()
    {
        var (titleDescription, period, location) = await CreateInputs();
        period.EndHour = 10;
        period.EndMinute = 0;
        var viewModel = new ScheduleRegistrationViewModel(TestScopeFactory.Of(new RegisterScheduleUseCase(new Mock<IScheduleRepository>().Object)), titleDescription, period, location);
        string? errorMessage = null;
        viewModel.RegistrationFailed += (_, message) => errorMessage = message;

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal("終了日時は開始日時以降にしてください。", errorMessage);
    }

    [Fact]
    public async Task 終了日時が開始日時より前の場合登録UseCaseのScopeを作らない()
    {
        var scopeFactoryMock = TestScopeFactory.CreateMock(new RegisterScheduleUseCase(new Mock<IScheduleRepository>().Object), new Mock<IScope<RegisterScheduleUseCase>>());
        var (titleDescription, period, location) = await CreateInputs();
        period.EndHour = 10;
        period.EndMinute = 0;
        var viewModel = new ScheduleRegistrationViewModel(scopeFactoryMock.Object, titleDescription, period, location);

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        scopeFactoryMock.Verify(f => f.Create(), Times.Never());
    }

    [Fact]
    public async Task 登録ボタンをクリックすると登録UseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.AddAsync(It.IsAny<Schedule>()))
            .Callback(() => calls.Add("保存"))
            .Returns(Task.CompletedTask);
        var scopeMock = new Mock<IScope<RegisterScheduleUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(new RegisterScheduleUseCase(repositoryMock.Object), scopeMock);
        var (titleDescription, period, location) = await CreateInputs();
        var viewModel = new ScheduleRegistrationViewModel(scopeFactoryMock.Object, titleDescription, period, location);

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        scopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "保存", "破棄" }, calls);
    }
}
