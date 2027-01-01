using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests;

// ILocalDbContextの実装は版を組み立てる側(Composition)にあるため、テスト用の実装を使う
public sealed class TestLocalDbContext(DbContextOptions<TestLocalDbContext> options) : DbContext(options), ILocalDbContext
{
    public DbSet<LocationMasterRecord> LocationMasterRecords => Set<LocationMasterRecord>();
    public DbSet<OpenMeteoWeatherCacheRecord> OpenMeteoWeatherCacheRecords => Set<OpenMeteoWeatherCacheRecord>();
    public DbSet<ScheduleRecord> ScheduleRecords => Set<ScheduleRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new LocationMasterRecordConfiguration());
        modelBuilder.ApplyConfiguration(new OpenMeteoWeatherCacheRecordConfiguration());
        modelBuilder.ApplyConfiguration(new ScheduleRecordConfiguration());
    }
}
