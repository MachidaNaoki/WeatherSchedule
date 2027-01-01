using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// GoogleCalendar版だけが使うテーブル(認証トークン)の読み書き用。DB全体の定義とMigrationは、版を組み立てる側が持つ
public sealed class GoogleCalendarDbContext(DbContextOptions<GoogleCalendarDbContext> options) : DbContext(options)
{
    public DbSet<AuthTokenRecord> AuthTokenRecords => Set<AuthTokenRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new AuthTokenRecordConfiguration());
    }
}
