using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class WeatherScheduleDbContextTests : IDisposable
{
    private readonly SqliteTestDatabaseFixture fixture;
    private readonly WeatherScheduleDbContext dbContext;

    private static readonly DateTimeOffset Now = new(2026, 11, 23, 10, 0, 0, TimeSpan.FromHours(9));

    public WeatherScheduleDbContextTests(SqliteTestDatabaseFixture fixture)
    {
        this.fixture = fixture;
        var options = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
            .UseSqlite(fixture.Connection)
            .Options;

        dbContext = new WeatherScheduleDbContext(options, TestTimeProvider.At(Now));
        fixture.ResetData();
    }

    [Fact]
    public void 新規追加すると登録日時と更新日時に現在時刻が設定される()
    {
        var record = new LocationMasterRecord { Name = "東京" };

        dbContext.LocationMasterRecords.Add(record);
        dbContext.SaveChanges();

        Assert.Equal(Now.UtcDateTime, record.CreatedAt);
        Assert.Equal(Now.UtcDateTime, record.UpdatedAt);
    }

    [Fact]
    public void 同じ場所名を2件保存すると一意制約違反になる()
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京" });
        dbContext.SaveChanges();

        var options = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
            .UseSqlite(fixture.Connection)
            .Options;
        using var anotherDbContext = new WeatherScheduleDbContext(options, TimeProvider.System);
        anotherDbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京" });

        Assert.Throws<DbUpdateException>(() => anotherDbContext.SaveChanges());
    }

    public void Dispose()
    {
        dbContext.Dispose();
    }
}
