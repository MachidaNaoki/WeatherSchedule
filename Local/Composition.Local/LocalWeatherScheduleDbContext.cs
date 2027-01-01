using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Composition;

// ローカル版のDB全体の定義。Migrationと、すべてのテーブルの読み書きに使う
// 適用済みのDBとは、MigrationのIDだけで結び付いている。プッシュ済みのMigrationは、IDとUp・Downを変えない
public sealed class LocalWeatherScheduleDbContext(DbContextOptions<LocalWeatherScheduleDbContext> options, TimeProvider timeProvider)
    : DbContext(options), ILocalDbContext
{
    public DbSet<LocationMasterRecord> LocationMasterRecords => Set<LocationMasterRecord>();
    public DbSet<OpenMeteoWeatherCacheRecord> OpenMeteoWeatherCacheRecords => Set<OpenMeteoWeatherCacheRecord>();
    public DbSet<ScheduleRecord> ScheduleRecords => Set<ScheduleRecord>();

    // DIの登録に書くと、忘れても日時が入らないだけで気付きにくいため、ここで組み込む
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.AddInterceptors(new LocationMasterTimestampInterceptor(timeProvider));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new LocationMasterRecordConfiguration());
        modelBuilder.ApplyConfiguration(new OpenMeteoWeatherCacheRecordConfiguration());
        modelBuilder.ApplyConfiguration(new ScheduleRecordConfiguration());
    }
}
