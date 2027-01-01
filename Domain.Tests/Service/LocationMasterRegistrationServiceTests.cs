using Moq;
using Xunit;

namespace Domain.Tests;

public class LocationMasterRegistrationServiceTests
{
    [Fact]
    public async Task 未登録の場所名を渡すと成功しバージョン未採番で保存される()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.ContainsAsync(It.IsAny<LocationName>())).ReturnsAsync(false);
        var service = new LocationMasterRegistrationService(repositoryMock.Object);
        var expectedName = new LocationName("東京");
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);

        var result = await service.RegisterAsync(expectedName, coordinate);

        Assert.True(result is LocationMasterRegistrationSucceeded);
        repositoryMock.Verify(r => r.ContainsAsync(expectedName), Times.Once());
        repositoryMock.Verify(
            r => r.AddAsync(It.Is<LocationMaster>(m => m.Identity.Name == expectedName && m.Identity.Version == null && m.Coordinate == coordinate)),
            Times.Once());
    }

    [Fact]
    public async Task 既に登録済みの場所名を渡すとDuplicateNameで失敗し保存されない()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.ContainsAsync(It.IsAny<LocationName>())).ReturnsAsync(true);
        var service = new LocationMasterRegistrationService(repositoryMock.Object);
        var expectedName = new LocationName("東京");
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);

        var result = await service.RegisterAsync(expectedName, coordinate);

        Assert.True(result is LocationMasterRegistrationDuplicateName);
        repositoryMock.Verify(r => r.ContainsAsync(expectedName), Times.Once());
        repositoryMock.Verify(r => r.AddAsync(It.IsAny<LocationMaster>()), Times.Never());
    }
}
