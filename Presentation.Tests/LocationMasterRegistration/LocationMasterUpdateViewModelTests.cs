using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class LocationMasterUpdateViewModelTests
{
    [Fact]
    public async Task 更新ボタンをクリックすると更新UseCaseが呼ばれ保存される()
    {
        var identity = new LocationMasterIdentity(new LocationName("東京"), 1);
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(identity))
            .ReturnsAsync((LocationMasterLoadResult)LocationMaster.Load(identity, new GeoCoordinate(35.681236m, 139.767125m)));
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<LocationMaster>()))
            .ReturnsAsync((LocationMasterSaveResult)new LocationMasterSaveSucceeded());
        var updateUseCase = new UpdateLocationMasterUseCase(repositoryMock.Object);
        var viewModel = new LocationMasterUpdateViewModel(
            TestScopeFactory.Of(updateUseCase),
            identity,
            new GeoCoordinateInputViewModel(34.6864m, 135.5200m));

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        repositoryMock.Verify(
            r => r.SaveAsync(It.Is<LocationMaster>(m => m.Identity == identity && m.Coordinate == new GeoCoordinate(34.6864m, 135.5200m))),
            Times.Once());
    }

    [Fact]
    public async Task 更新に成功すると場所名を渡してUpdateSucceededイベントが発火する()
    {
        var identity = new LocationMasterIdentity(new LocationName("東京"), 1);
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(identity))
            .ReturnsAsync((LocationMasterLoadResult)LocationMaster.Load(identity, new GeoCoordinate(35.681236m, 139.767125m)));
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<LocationMaster>()))
            .ReturnsAsync((LocationMasterSaveResult)new LocationMasterSaveSucceeded());
        var updateUseCase = new UpdateLocationMasterUseCase(repositoryMock.Object);
        var viewModel = new LocationMasterUpdateViewModel(
            TestScopeFactory.Of(updateUseCase),
            identity,
            new GeoCoordinateInputViewModel(34.6864m, 135.5200m));
        LocationName? updatedName = null;
        viewModel.UpdateSucceeded += (_, name) => updatedName = name;

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal(new LocationName("東京"), updatedName);
    }

    [Fact]
    public async Task 他で変更されているとメッセージでUpdateFailedイベントが発火する()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(It.IsAny<LocationMasterIdentity>()))
            .ReturnsAsync((LocationMasterLoadResult)new LocationMasterLoadChangedByOthers());
        var updateUseCase = new UpdateLocationMasterUseCase(repositoryMock.Object);
        var viewModel = new LocationMasterUpdateViewModel(
            TestScopeFactory.Of(updateUseCase),
            new LocationMasterIdentity(new LocationName("東京"), 1),
            new GeoCoordinateInputViewModel(34.6864m, 135.5200m));
        string? failedMessage = null;
        viewModel.UpdateFailed += (_, message) => failedMessage = message;
        var succeeded = false;
        viewModel.UpdateSucceeded += (_, _) => succeeded = true;

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal("場所情報が他で変更されているため保存できませんでした。最新の情報を取得し直してください。", failedMessage);
        Assert.False(succeeded);
    }

    [Fact]
    public async Task 更新ボタンをクリックすると更新UseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var identity = new LocationMasterIdentity(new LocationName("東京"), 1);
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(identity))
            .ReturnsAsync((LocationMasterLoadResult)LocationMaster.Load(identity, new GeoCoordinate(35.681236m, 139.767125m)));
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<LocationMaster>()))
            .Callback(() => calls.Add("保存"))
            .ReturnsAsync((LocationMasterSaveResult)new LocationMasterSaveSucceeded());
        var updateUseCase = new UpdateLocationMasterUseCase(repositoryMock.Object);
        var scopeMock = new Mock<IScope<UpdateLocationMasterUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(updateUseCase, scopeMock);
        var viewModel = new LocationMasterUpdateViewModel(
            scopeFactoryMock.Object,
            identity,
            new GeoCoordinateInputViewModel(34.6864m, 135.5200m));

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        scopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "保存", "破棄" }, calls);
    }

    [Fact]
    public async Task 座標が未入力で更新ボタンをクリックすると緯度経度の入力を促すメッセージでUpdateFailedイベントが発火する()
    {
        var updateUseCase = new UpdateLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = new LocationMasterUpdateViewModel(
            TestScopeFactory.Of(updateUseCase),
            new LocationMasterIdentity(new LocationName("東京"), 1),
            new GeoCoordinateInputViewModel { CoordinateText = "35.681236" });
        string? failedMessage = null;
        viewModel.UpdateFailed += (_, message) => failedMessage = message;

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal("緯度経度を入力してください。", failedMessage);
    }

    [Fact]
    public async Task 座標が未入力で更新ボタンをクリックすると更新UseCaseのScopeを作らない()
    {
        var updateUseCase = new UpdateLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var scopeFactoryMock = TestScopeFactory.CreateMock(updateUseCase, new Mock<IScope<UpdateLocationMasterUseCase>>());
        var viewModel = new LocationMasterUpdateViewModel(
            scopeFactoryMock.Object,
            new LocationMasterIdentity(new LocationName("東京"), 1),
            new GeoCoordinateInputViewModel { CoordinateText = "35.681236" });

        await viewModel.UpdateButtonClickedCommand.ExecuteAsync(null);

        scopeFactoryMock.Verify(f => f.Create(), Times.Never());
    }
}
