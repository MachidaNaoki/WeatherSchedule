using Domain;
using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class EfCoreScheduleLocationQueryRepositoryTests : IDisposable
{
    private readonly WeatherScheduleDbContext dbContext;
    private readonly WeatherScheduleDbContext repositoryDbContext;
    private readonly EfCoreScheduleLocationQueryRepository queryRepository;

    public EfCoreScheduleLocationQueryRepositoryTests(SqliteTestDatabaseFixture fixture)
    {
        var options = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
            .UseSqlite(fixture.Connection)
            .Options;

        dbContext = new WeatherScheduleDbContext(options, TimeProvider.System);
        fixture.ResetData();
        repositoryDbContext = new WeatherScheduleDbContext(options, TimeProvider.System);
        queryRepository = new EfCoreScheduleLocationQueryRepository(repositoryDbContext);
    }

    [Fact]
    public async Task 場所名の全件を場所名昇順で返す()
    {
        dbContext.LocationMasterRecords.AddRange(
            new LocationMasterRecord { Name = "東京" },
            new LocationMasterRecord { Name = "大阪" });
        dbContext.SaveChanges();

        var result = await queryRepository.GetAllAsync();

        Assert.Equal(new[] { new LocationName("大阪"), new LocationName("東京") }, result);
    }

    public void Dispose()
    {
        repositoryDbContext.Dispose();
        dbContext.Dispose();
    }
}
