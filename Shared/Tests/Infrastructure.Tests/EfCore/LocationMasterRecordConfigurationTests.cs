using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class LocationMasterRecordConfigurationTests(SqliteTestDatabaseFixture fixture)
{
    private TestSharedDbContext CreateDbContext()
        => new(new DbContextOptionsBuilder<TestSharedDbContext>().UseSqlite(fixture.Connection).Options);

    [Fact]
    public void 同じ場所名を2件保存すると一意制約違反になる()
    {
        fixture.ResetData();
        using var dbContext = CreateDbContext();
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京" });
        dbContext.SaveChanges();

        using var anotherDbContext = CreateDbContext();
        anotherDbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京" });

        Assert.Throws<DbUpdateException>(() => anotherDbContext.SaveChanges());
    }
}
