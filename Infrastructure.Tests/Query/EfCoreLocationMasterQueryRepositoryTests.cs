using Application;
using Domain;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class EfCoreLocationMasterQueryRepositoryTests : IDisposable
{
    private readonly WeatherScheduleDbContext dbContext;
    private readonly WeatherScheduleDbContext repositoryDbContext;
    private readonly EfCoreLocationMasterQueryRepository queryRepository;

    public EfCoreLocationMasterQueryRepositoryTests(SqliteTestDatabaseFixture fixture)
    {
        var options = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
            .UseSqlite(fixture.Connection)
            .Options;

        dbContext = new WeatherScheduleDbContext(options, TimeProvider.System);
        fixture.ResetData();
        repositoryDbContext = new WeatherScheduleDbContext(options, TimeProvider.System);
        queryRepository = new EfCoreLocationMasterQueryRepository(repositoryDbContext);
    }

    [Fact]
    public async Task 部分一致する場所名の一覧を場所名昇順で緯度経度付きで返す()
    {
        dbContext.LocationMasterRecords.AddRange(
            new LocationMasterRecord { Name = "東大阪", Latitude = 34.6732m, Longitude = 135.5991m, Version = 1 },
            new LocationMasterRecord { Name = "大阪", Latitude = 34.6864m, Longitude = 135.5200m, Version = 1 },
            new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m, Version = 2 });
        dbContext.SaveChanges();

        var result = await queryRepository.SearchByNameAsync("東");

        Assert.Equal(
            new[]
            {
                new LocationMasterDto(new LocationMasterIdentity(new LocationName("東京"), 2), new GeoCoordinate(35.681236m, 139.767125m)),
                new LocationMasterDto(new LocationMasterIdentity(new LocationName("東大阪"), 1), new GeoCoordinate(34.6732m, 135.5991m)),
            },
            result);
    }

    [Fact]
    public async Task 空文字を渡すと全件を場所名昇順で緯度経度付きで返す()
    {
        dbContext.LocationMasterRecords.AddRange(
            new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m, Version = 1 },
            new LocationMasterRecord { Name = "大阪", Latitude = 34.6864m, Longitude = 135.5200m, Version = 1 });
        dbContext.SaveChanges();

        var result = await queryRepository.SearchByNameAsync("");

        Assert.Equal(
            new[]
            {
                new LocationMasterDto(new LocationMasterIdentity(new LocationName("大阪"), 1), new GeoCoordinate(34.6864m, 135.5200m)),
                new LocationMasterDto(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m)),
            },
            result);
    }

    public void Dispose()
    {
        repositoryDbContext.Dispose();
        dbContext.Dispose();
    }
}
