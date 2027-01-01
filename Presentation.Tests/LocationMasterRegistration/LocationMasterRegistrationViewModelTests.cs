using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class LocationMasterRegistrationViewModelTests
{
    [Fact]
    public async Task 登録ボタンをクリックすると登録UseCaseが呼ばれ保存される()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.ContainsAsync(It.IsAny<LocationName>())).ReturnsAsync(false);
        var registerUseCase = new RegisterLocationMasterUseCase(
            new LocationMasterRegistrationService(repositoryMock.Object));
        var viewModel = new LocationMasterRegistrationViewModel(
            TestScopeFactory.Of(registerUseCase),
            new EditableLocationViewModel { LocationName = "東京" },
            CreateCoordinateViewModel("35.681236, 139.767125"));

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        repositoryMock.Verify(
            r => r.AddAsync(It.Is<Domain.LocationMaster>(m =>
                m.Identity.Name == new LocationName("東京") &&
                m.Coordinate == new GeoCoordinate(35.681236m, 139.767125m))),
            Times.Once());
    }

    [Fact]
    public async Task 登録に成功するとRegistrationSucceededイベントが登録した場所名で発火する()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.ContainsAsync(It.IsAny<LocationName>())).ReturnsAsync(false);
        var registerUseCase = new RegisterLocationMasterUseCase(
            new LocationMasterRegistrationService(repositoryMock.Object));
        var viewModel = new LocationMasterRegistrationViewModel(
            TestScopeFactory.Of(registerUseCase),
            new EditableLocationViewModel { LocationName = "東京" },
            CreateCoordinateViewModel("35.681236, 139.767125"));
        LocationName? succeededLocationName = null;
        viewModel.RegistrationSucceeded += (_, name) => succeededLocationName = name;

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal(new LocationName("東京"), succeededLocationName);
    }

    [Fact]
    public async Task 場所名が登録済みなら既に登録されている旨のメッセージでRegistrationFailedイベントが発火する()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.ContainsAsync(It.IsAny<LocationName>())).ReturnsAsync(true);
        var registerUseCase = new RegisterLocationMasterUseCase(
            new LocationMasterRegistrationService(repositoryMock.Object));
        var viewModel = new LocationMasterRegistrationViewModel(
            TestScopeFactory.Of(registerUseCase),
            new EditableLocationViewModel { LocationName = "東京" },
            CreateCoordinateViewModel("35.681236, 139.767125"));
        string? failedMessage = null;
        viewModel.RegistrationFailed += (_, message) => failedMessage = message;

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal("場所名「東京」は既に登録されています。", failedMessage);
    }

    [Fact]
    public async Task 登録ボタンをクリックすると登録UseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.ContainsAsync(It.IsAny<LocationName>())).ReturnsAsync(false);
        repositoryMock.Setup(r => r.AddAsync(It.IsAny<Domain.LocationMaster>()))
            .Callback(() => calls.Add("保存"))
            .Returns(Task.CompletedTask);
        var registerUseCase = new RegisterLocationMasterUseCase(
            new LocationMasterRegistrationService(repositoryMock.Object));
        var scopeMock = new Mock<IScope<RegisterLocationMasterUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(registerUseCase, scopeMock);
        var viewModel = new LocationMasterRegistrationViewModel(
            scopeFactoryMock.Object,
            new EditableLocationViewModel { LocationName = "東京" },
            CreateCoordinateViewModel("35.681236, 139.767125"));

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        scopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "保存", "破棄" }, calls);
    }

    [Fact]
    public async Task 場所名が空白のみで登録ボタンをクリックすると場所名の入力を促すメッセージでRegistrationFailedイベントが発火する()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        var registerUseCase = new RegisterLocationMasterUseCase(
            new LocationMasterRegistrationService(repositoryMock.Object));
        var viewModel = new LocationMasterRegistrationViewModel(
            TestScopeFactory.Of(registerUseCase),
            new EditableLocationViewModel { LocationName = "   " },
            CreateCoordinateViewModel("35.681236, 139.767125"));
        string? failedMessage = null;
        viewModel.RegistrationFailed += (_, message) => failedMessage = message;

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal("場所名を入力してください。", failedMessage);
    }

    [Fact]
    public async Task 場所名が空白のみで登録ボタンをクリックすると登録UseCaseのScopeを作らない()
    {
        var scopeFactoryMock = TestScopeFactory.CreateMock(
            new RegisterLocationMasterUseCase(new LocationMasterRegistrationService(new Mock<ILocationMasterRepository>().Object)),
            new Mock<IScope<RegisterLocationMasterUseCase>>());
        var viewModel = new LocationMasterRegistrationViewModel(
            scopeFactoryMock.Object,
            new EditableLocationViewModel { LocationName = "   " },
            CreateCoordinateViewModel("35.681236, 139.767125"));

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        scopeFactoryMock.Verify(f => f.Create(), Times.Never());
    }

    [Fact]
    public async Task 座標が未入力で登録ボタンをクリックすると緯度経度の入力を促すメッセージでRegistrationFailedイベントが発火する()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        var registerUseCase = new RegisterLocationMasterUseCase(
            new LocationMasterRegistrationService(repositoryMock.Object));
        var viewModel = new LocationMasterRegistrationViewModel(
            TestScopeFactory.Of(registerUseCase),
            new EditableLocationViewModel { LocationName = "東京" },
            CreateCoordinateViewModel("35.681236"));
        string? failedMessage = null;
        viewModel.RegistrationFailed += (_, message) => failedMessage = message;

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal("緯度経度を入力してください。", failedMessage);
    }

    [Fact]
    public async Task 座標が未入力で登録ボタンをクリックすると登録UseCaseのScopeを作らない()
    {
        var registerUseCase = new RegisterLocationMasterUseCase(
            new LocationMasterRegistrationService(new Mock<ILocationMasterRepository>().Object));
        var scopeFactoryMock = TestScopeFactory.CreateMock(registerUseCase, new Mock<IScope<RegisterLocationMasterUseCase>>());
        var viewModel = new LocationMasterRegistrationViewModel(
            scopeFactoryMock.Object,
            new EditableLocationViewModel { LocationName = "東京" },
            CreateCoordinateViewModel("35.681236"));

        await viewModel.RegisterButtonClickedCommand.ExecuteAsync(null);

        scopeFactoryMock.Verify(f => f.Create(), Times.Never());
    }

    private static GeoCoordinateInputViewModel CreateCoordinateViewModel(string? initialCoordinateText = null)
    {
        var viewModel = new GeoCoordinateInputViewModel();
        if (initialCoordinateText is not null)
        {
            viewModel.CoordinateText = initialCoordinateText;
        }

        return viewModel;
    }
}
