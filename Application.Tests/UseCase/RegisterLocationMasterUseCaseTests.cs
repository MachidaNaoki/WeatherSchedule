using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class RegisterLocationMasterUseCaseTests
{
    [Fact]
    public async Task 場所名と緯度経度を渡して実行すると成功しLocationMasterがリポジトリに保存される()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        var registrationService = new LocationMasterRegistrationService(repositoryMock.Object);
        var useCase = new RegisterLocationMasterUseCase(registrationService);
        var name = new LocationName("東京");
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);

        var result = await useCase.ExecuteAsync(name, coordinate);

        Assert.True(result is LocationMasterRegistrationSucceeded);
        repositoryMock.Verify(
            r => r.AddAsync(It.Is<LocationMaster>(m => m.Identity.Name == name && m.Coordinate == coordinate)),
            Times.Once());
    }

    [Fact]
    public async Task 既に登録済みの場所名で実行するとDuplicateNameで失敗する()
    {
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.ContainsAsync(It.IsAny<LocationName>())).ReturnsAsync(true);
        var useCase = new RegisterLocationMasterUseCase(new LocationMasterRegistrationService(repositoryMock.Object));

        var result = await useCase.ExecuteAsync(new LocationName("東京"), new GeoCoordinate(35.681236m, 139.767125m));

        Assert.True(result is LocationMasterRegistrationDuplicateName);
    }
}
