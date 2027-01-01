using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class LocationMasterTimestampInterceptorTests : IDisposable
{
    private readonly SqliteTestDatabaseFixture fixture;
    private readonly TestSharedDbContext dbContext;

    private static readonly DateTimeOffset Now = new(2026, 11, 23, 10, 0, 0, TimeSpan.FromHours(9));

    public LocationMasterTimestampInterceptorTests(SqliteTestDatabaseFixture fixture)
    {
        this.fixture = fixture;
        dbContext = CreateDbContext(TestTimeProvider.At(Now));
        fixture.ResetData();
    }

    private TestSharedDbContext CreateDbContext(TimeProvider timeProvider)
        => new(new DbContextOptionsBuilder<TestSharedDbContext>()
            .UseSqlite(fixture.Connection)
            .AddInterceptors(new LocationMasterTimestampInterceptor(timeProvider))
            .Options);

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
    public async Task 更新すると登録日時は変わらず更新日時に現在時刻が設定される()
    {
        var createdAt = Now.AddDays(-1);
        using (var pastDbContext = CreateDbContext(TestTimeProvider.At(createdAt)))
        {
            pastDbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京" });
            await pastDbContext.SaveChangesAsync();
        }
        var record = await dbContext.LocationMasterRecords.SingleAsync();

        record.Latitude = 35.681236m;
        await dbContext.SaveChangesAsync();

        Assert.Equal(createdAt.UtcDateTime, record.CreatedAt);
        Assert.Equal(Now.UtcDateTime, record.UpdatedAt);
    }

    public void Dispose()
    {
        dbContext.Dispose();
    }
}
