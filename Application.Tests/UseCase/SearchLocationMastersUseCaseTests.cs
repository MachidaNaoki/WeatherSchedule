using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class SearchLocationMastersUseCaseTests
{
    [Fact]
    public async Task キーワードを渡すとリポジトリの検索結果がそのまま返る()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        var expected = new List<LocationMasterDto>
        {
            new(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m)),
            new(new LocationMasterIdentity(new LocationName("東大阪"), 1), new GeoCoordinate(34.6732m, 135.5991m)),
        };
        queryRepositoryMock
            .Setup(r => r.SearchByNameAsync("東"))
            .ReturnsAsync(expected);
        var useCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);

        var result = await useCase.ExecuteAsync("東");

        Assert.Equal(expected, result);
        queryRepositoryMock.Verify(r => r.SearchByNameAsync("東"), Times.Once());
    }
}
