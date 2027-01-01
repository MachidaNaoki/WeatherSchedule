using Application;
using Domain;
using Infrastructure;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class EfCoreRegisteredLocationCoordinatesQueryRepositoryTests : IDisposable
{
    private readonly TestSharedDbContext dbContext;
    private readonly TestSharedDbContext repositoryDbContext;
    private readonly EfCoreRegisteredLocationCoordinatesQueryRepository repository;

    public EfCoreRegisteredLocationCoordinatesQueryRepositoryTests(SqliteTestDatabaseFixture fixture)
    {
        dbContext = fixture.CreateSharedDbContext();
        fixture.ResetData();
        repositoryDbContext = fixture.CreateSharedDbContext();
        repository = new EfCoreRegisteredLocationCoordinatesQueryRepository(repositoryDbContext);
    }

    [Fact]
    public async Task 渡した場所名のうち登録済みのものだけが座標と共に返される()
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m });
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "大阪", Latitude = 34.702485m, Longitude = 135.495951m });
        dbContext.SaveChanges();

        var result = await repository.GetRegisteredCoordinatesAsync(new HashSet<LocationName> { new("東京"), new("大阪"), new("札幌") });

        Assert.Equal(2, result.Count);
        Assert.Equal(new GeoCoordinate(35.681236m, 139.767125m), result[new LocationName("東京")]);
        Assert.Equal(new GeoCoordinate(34.702485m, 135.495951m), result[new LocationName("大阪")]);
    }

    [Fact]
    public async Task 渡した場所名が1つも登録されていない場合空の辞書が返される()
    {
        var result = await repository.GetRegisteredCoordinatesAsync(new HashSet<LocationName> { new("札幌") });

        Assert.Empty(result);
    }

    public void Dispose()
    {
        repositoryDbContext.Dispose();
        dbContext.Dispose();
    }
}
