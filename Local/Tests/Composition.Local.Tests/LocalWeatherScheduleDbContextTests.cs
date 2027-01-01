using Composition;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Composition.Tests;

// Migrationで作ったDBを、読み書きできることを確かめる。
// 初回起動と同じくDBファイルが無い状態から始めるため、DBファイルは共有しない。
public sealed class LocalWeatherScheduleDbContextTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2027, 4, 1, 10, 0, 0, TimeSpan.FromHours(9));

    private readonly string filePath;

    public LocalWeatherScheduleDbContextTests()
    {
        filePath = Path.Combine(Path.GetTempPath(), "WeatherSchedule.Tests", $"{Guid.NewGuid():N}.db");
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
    }

    public void Dispose() => File.Delete(filePath);

    [Fact]
    public void DBが無い状態でMigrateするとDBが作られ場所と天気と予定のテーブルすべてに保存できる()
    {
        Assert.False(File.Exists(filePath));

        Migrate();

        using (var dbContext = CreateDbContext())
        {
            dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "江の島" });
            dbContext.OpenMeteoWeatherCacheRecords.Add(new OpenMeteoWeatherCacheRecord { Date = new DateOnly(2027, 4, 1) });
            dbContext.ScheduleRecords.Add(new ScheduleRecord { Id = "id-1" });
            dbContext.SaveChanges();
        }

        using var savedDbContext = CreateDbContext();
        Assert.Equal("江の島", Assert.Single(savedDbContext.LocationMasterRecords).Name);
        Assert.Equal(new DateOnly(2027, 4, 1), Assert.Single(savedDbContext.OpenMeteoWeatherCacheRecords).Date);
        Assert.Equal("id-1", Assert.Single(savedDbContext.ScheduleRecords).Id);
    }

    // 日時の規則はLocationMasterTimestampInterceptorのテストで確かめる。ここでは、それを使っていることだけを確かめる
    [Fact]
    public async Task 場所を保存すると登録日時と更新日時に現在時刻が設定される()
    {
        Migrate();
        await using (var dbContext = CreateDbContext())
        {
            dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "江の島" });
            await dbContext.SaveChangesAsync();
        }

        await using var savedDbContext = CreateDbContext();
        var location = Assert.Single(savedDbContext.LocationMasterRecords);
        Assert.Equal(Now.UtcDateTime, location.CreatedAt);
        Assert.Equal(Now.UtcDateTime, location.UpdatedAt);
    }

    private void Migrate()
    {
        using var dbContext = CreateDbContext();
        dbContext.Database.Migrate();
    }

    // 接続が残るとファイルを削除できないため、プールしない
    private LocalWeatherScheduleDbContext CreateDbContext()
        => new(
            new DbContextOptionsBuilder<LocalWeatherScheduleDbContext>().UseSqlite($"DataSource={filePath};Pooling=False").Options,
            new FixedTimeProvider(Now));

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
    }
}
