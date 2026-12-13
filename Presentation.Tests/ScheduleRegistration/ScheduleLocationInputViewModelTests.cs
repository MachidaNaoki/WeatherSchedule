using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class ScheduleLocationInputViewModelTests
{
    private static async Task<ScheduleLocationInputViewModel> CreateViewModel(IReadOnlyList<LocationName> locationNames)
    {
        var viewModel = await ScheduleLocationInputViewModel.CreateAsync(TestScopeFactory.Of(CreateGetLocationsUseCase(locationNames)));
        return viewModel;
    }

    private static GetScheduleLocationsUseCase CreateGetLocationsUseCase(IReadOnlyList<LocationName> locationNames)
    {
        var queryRepositoryMock = new Mock<IScheduleLocationQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(locationNames);
        return new GetScheduleLocationsUseCase(queryRepositoryMock.Object);
    }

    [Fact]
    public async Task 場所一覧はUseCaseが返した値がそのままLocationNamesに入る()
    {
        var viewModel = await CreateViewModel(new List<LocationName> { new("東京"), new("大阪") });

        Assert.Equal(new List<string> { "東京", "大阪" }, viewModel.LocationNames);
    }

    [Fact]
    public async Task 場所が空の場合場所追加コマンドは実行不可()
    {
        var viewModel = await CreateViewModel(new List<LocationName>());
        viewModel.Location = string.Empty;

        Assert.False(viewModel.AddLocationButtonClickedCommand.CanExecute(null));
    }

    [Fact]
    public async Task 場所が一覧に含まれている場合場所追加コマンドは実行不可()
    {
        var viewModel = await CreateViewModel(new List<LocationName> { new("東京") });
        viewModel.Location = "東京";

        Assert.False(viewModel.AddLocationButtonClickedCommand.CanExecute(null));
    }

    [Fact]
    public async Task 場所が未登録の値の場合場所追加コマンドは実行可能()
    {
        var viewModel = await CreateViewModel(new List<LocationName>());
        viewModel.Location = "東京";

        Assert.True(viewModel.AddLocationButtonClickedCommand.CanExecute(null));
    }

    [Fact]
    public async Task 場所追加コマンドを実行すると現在の場所名でOpenLocationMasterRegistrationRequestedイベントが発火する()
    {
        var viewModel = await CreateViewModel(new List<LocationName>());
        viewModel.Location = "東京";
        string? requestedLocationName = null;
        viewModel.OpenLocationMasterRegistrationRequested += (_, locationName) => requestedLocationName = locationName;

        viewModel.AddLocationButtonClickedCommand.Execute(null);

        Assert.Equal("東京", requestedLocationName);
    }

    [Fact]
    public async Task 場所一覧の再取得に成功するとLocationNamesが更新される()
    {
        var queryRepositoryMock = new Mock<IScheduleLocationQueryRepository>();
        queryRepositoryMock.SetupSequence(r => r.GetAllAsync())
            .ReturnsAsync(new List<LocationName>())
            .ReturnsAsync(new List<LocationName> { new("東京") });
        var viewModel = await ScheduleLocationInputViewModel.CreateAsync(TestScopeFactory.Of(new GetScheduleLocationsUseCase(queryRepositoryMock.Object)));

        await viewModel.RefreshLocationNamesAsync();

        Assert.Equal(new List<string> { "東京" }, viewModel.LocationNames);
    }

    [Fact]
    public async Task 初期場所を指定して生成するとLocationに設定される()
    {
        var viewModel = await ScheduleLocationInputViewModel.CreateAsync(
            TestScopeFactory.Of(CreateGetLocationsUseCase(new List<LocationName> { new("東京") })),
            new LocationName("東京"));

        Assert.Equal("東京", viewModel.Location);
    }

    [Fact]
    public async Task 場所を変更するとChangedイベントが発火する()
    {
        var viewModel = await CreateViewModel(new List<LocationName>());
        var raised = false;
        viewModel.Changed += (_, _) => raised = true;

        viewModel.Location = "東京";

        Assert.True(raised);
    }

    [Fact]
    public async Task 場所一覧を再取得するとChangedイベントが発火する()
    {
        var queryRepositoryMock = new Mock<IScheduleLocationQueryRepository>();
        queryRepositoryMock.SetupSequence(r => r.GetAllAsync())
            .ReturnsAsync(new List<LocationName>())
            .ReturnsAsync(new List<LocationName> { new("東京") });
        var viewModel = await ScheduleLocationInputViewModel.CreateAsync(TestScopeFactory.Of(new GetScheduleLocationsUseCase(queryRepositoryMock.Object)));
        var raised = false;
        viewModel.Changed += (_, _) => raised = true;

        await viewModel.RefreshLocationNamesAsync();

        Assert.True(raised);
    }

    [Fact]
    public async Task 場所が空の場合BuildLocationはnullを返す()
    {
        var viewModel = await CreateViewModel(new List<LocationName>());
        viewModel.Location = string.Empty;

        Assert.Null(viewModel.BuildLocation());
    }

    [Fact]
    public async Task 場所を入力するとBuildLocationはその場所名を返す()
    {
        var viewModel = await CreateViewModel(new List<LocationName>());
        viewModel.Location = "東京";

        Assert.Equal(new LocationName("東京"), viewModel.BuildLocation());
    }

    [Fact]
    public async Task 生成時の場所一覧取得は取得UseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var queryRepositoryMock = new Mock<IScheduleLocationQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetAllAsync())
            .Callback(() => calls.Add("取得"))
            .ReturnsAsync(new List<LocationName> { new("東京") });
        var scopeMock = new Mock<IScope<GetScheduleLocationsUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(new GetScheduleLocationsUseCase(queryRepositoryMock.Object), scopeMock);

        await ScheduleLocationInputViewModel.CreateAsync(scopeFactoryMock.Object);

        scopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "取得", "破棄" }, calls);
    }

    [Fact]
    public async Task RefreshLocationNamesAsyncを呼ぶたびに場所一覧取得UseCaseのScopeを作り実行後に破棄する()
    {
        var queryRepositoryMock = new Mock<IScheduleLocationQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<LocationName>());
        var scopeMock = new Mock<IScope<GetScheduleLocationsUseCase>>();
        var scopeFactoryMock = TestScopeFactory.CreateMock(new GetScheduleLocationsUseCase(queryRepositoryMock.Object), scopeMock);
        var viewModel = await ScheduleLocationInputViewModel.CreateAsync(scopeFactoryMock.Object);

        await viewModel.RefreshLocationNamesAsync();

        scopeFactoryMock.Verify(f => f.Create(), Times.Exactly(2));
        scopeMock.Verify(s => s.DisposeAsync(), Times.Exactly(2));
    }
}
