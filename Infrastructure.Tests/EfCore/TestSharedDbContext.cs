using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests;

// ISharedDbContextの実装は版を組み立てる側(Composition)にあるため、共通のテーブルだけを持つテスト用の実装を使う
public sealed class TestSharedDbContext(DbContextOptions<TestSharedDbContext> options) : DbContext(options), ISharedDbContext
{
    public DbSet<LocationMasterRecord> LocationMasterRecords => Set<LocationMasterRecord>();
    public DbSet<OpenMeteoWeatherCacheRecord> OpenMeteoWeatherCacheRecords => Set<OpenMeteoWeatherCacheRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new LocationMasterRecordConfiguration());
        modelBuilder.ApplyConfiguration(new OpenMeteoWeatherCacheRecordConfiguration());
    }
}
