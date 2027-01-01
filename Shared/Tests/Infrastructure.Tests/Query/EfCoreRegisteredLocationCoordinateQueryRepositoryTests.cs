using Application;
using Domain;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class EfCoreRegisteredLocationCoordinateQueryRepositoryTests : IDisposable
{
    private readonly TestSharedDbContext dbContext;
    private readonly TestSharedDbContext repositoryDbContext;
    private readonly EfCoreRegisteredLocationCoordinateQueryRepository repository;

    public EfCoreRegisteredLocationCoordinateQueryRepositoryTests(SqliteTestDatabaseFixture fixture)
    {
        var options = new DbContextOptionsBuilder<TestSharedDbContext>()
            .UseSqlite(fixture.Connection)
            .Options;

        dbContext = new TestSharedDbContext(options);
        fixture.ResetData();
        repositoryDbContext = new TestSharedDbContext(options);
        repository = new EfCoreRegisteredLocationCoordinateQueryRepository(repositoryDbContext);
    }

    [Fact]
    public async Task 登録済みの場所名を1件渡した場合その座標が返される()
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m });
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "大阪", Latitude = 34.702485m, Longitude = 135.495951m });
        dbContext.SaveChanges();

        var result = await repository.GetRegisteredCoordinateAsync(new LocationName("大阪"));

        Assert.True(result is GeoCoordinate);
        Assert.Equal(new GeoCoordinate(34.702485m, 135.495951m), result switch { GeoCoordinate coordinate => coordinate, _ => null });
    }

    [Fact]
    public async Task 未登録の場所名を1件渡した場合NotFoundが返される()
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m });
        dbContext.SaveChanges();

        var result = await repository.GetRegisteredCoordinateAsync(new LocationName("札幌"));

        Assert.True(result is RegisteredLocationCoordinateQueryNotFound);
    }

    public void Dispose()
    {
        repositoryDbContext.Dispose();
        dbContext.Dispose();
    }
}
