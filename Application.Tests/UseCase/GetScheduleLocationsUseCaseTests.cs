using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class GetScheduleLocationsUseCaseTests
{
    [Fact]
    public async Task リポジトリの取得結果がそのまま返る()
    {
        var queryRepositoryMock = new Mock<IScheduleLocationQueryRepository>();
        queryRepositoryMock
            .Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<LocationName> { new("東京"), new("大阪") });
        var useCase = new GetScheduleLocationsUseCase(queryRepositoryMock.Object);

        var result = await useCase.ExecuteAsync();

        Assert.Equal(new List<LocationName> { new("東京"), new("大阪") }, result);
        queryRepositoryMock.Verify(r => r.GetAllAsync(), Times.Once());
    }
}
