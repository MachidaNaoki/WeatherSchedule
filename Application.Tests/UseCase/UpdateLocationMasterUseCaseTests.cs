using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class UpdateLocationMasterUseCaseTests
{
    private static readonly LocationMasterIdentity Identity = new(new LocationName("東京"), 1);

    [Fact]
    public async Task LocationMasterIdentityと緯度経度を渡して実行すると成功し緯度経度が更新されて保存される()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(Identity))
            .ReturnsAsync((LocationMasterLoadResult)LocationMaster.Load(Identity, new GeoCoordinate(35.681236m, 139.767125m)));
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<LocationMaster>()))
            .ReturnsAsync((LocationMasterSaveResult)new LocationMasterSaveSucceeded());
        var useCase = new UpdateLocationMasterUseCase(repositoryMock.Object);

        var result = await useCase.ExecuteAsync(Identity, new GeoCoordinate(34.6864m, 135.5200m));

        Assert.True(result is UpdateLocationMasterSucceeded);
        repositoryMock.Verify(
            r => r.SaveAsync(It.Is<LocationMaster>(m => m.Identity == Identity && m.Coordinate == new GeoCoordinate(34.6864m, 135.5200m))),
            Times.Once());
    }

    [Fact]
    public async Task 読み込みが他で変更済みのため失敗するとChangedByOthersで失敗しSaveAsyncは呼ばれない()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(It.IsAny<LocationMasterIdentity>()))
            .ReturnsAsync((LocationMasterLoadResult)new LocationMasterLoadChangedByOthers());
        var useCase = new UpdateLocationMasterUseCase(repositoryMock.Object);

        var result = await useCase.ExecuteAsync(Identity, new GeoCoordinate(34.6864m, 135.5200m));

        Assert.True(result is UpdateLocationMasterChangedByOthers);
        repositoryMock.Verify(r => r.SaveAsync(It.IsAny<LocationMaster>()), Times.Never());
    }

    [Fact]
    public async Task 保存が他で変更済みのため失敗するとChangedByOthersで失敗する()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(Identity))
            .ReturnsAsync((LocationMasterLoadResult)LocationMaster.Load(Identity, new GeoCoordinate(35.681236m, 139.767125m)));
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<LocationMaster>()))
            .ReturnsAsync((LocationMasterSaveResult)new LocationMasterSaveChangedByOthers());
        var useCase = new UpdateLocationMasterUseCase(repositoryMock.Object);

        var result = await useCase.ExecuteAsync(Identity, new GeoCoordinate(34.6864m, 135.5200m));

        Assert.True(result is UpdateLocationMasterChangedByOthers);
    }
}
