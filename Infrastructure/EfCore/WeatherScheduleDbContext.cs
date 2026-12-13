using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class WeatherScheduleDbContext(DbContextOptions<WeatherScheduleDbContext> options, TimeProvider timeProvider) : DbContext(options)
{
    public DbSet<LocationMasterRecord> LocationMasterRecords => Set<LocationMasterRecord>();
    public DbSet<AuthTokenRecord> AuthTokenRecords => Set<AuthTokenRecord>();
    public DbSet<GoogleCalendarRawEventCacheRecord> GoogleCalendarRawEventCacheRecords => Set<GoogleCalendarRawEventCacheRecord>();
    public DbSet<OpenMeteoWeatherCacheRecord> OpenMeteoWeatherCacheRecords => Set<OpenMeteoWeatherCacheRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LocationMasterRecord>(builder =>
        {
            builder.ToTable("LocationMasters");
            builder.HasKey(x => x.Name);
            builder.Property(x => x.Latitude).HasPrecision(8, 6);
            builder.Property(x => x.Longitude).HasPrecision(9, 6);
        });

        modelBuilder.Entity<AuthTokenRecord>(builder =>
        {
            builder.ToTable("AuthTokens");
            builder.HasKey(x => x.Key);
        });

        modelBuilder.Entity<GoogleCalendarRawEventCacheRecord>(builder =>
        {
            builder.ToTable("GoogleCalendarRawEventCache");
            builder.HasKey(x => x.Id);
        });

        modelBuilder.Entity<OpenMeteoWeatherCacheRecord>(builder =>
        {
            builder.ToTable("OpenMeteoWeatherCache");
            builder.HasKey(x => new { x.Latitude, x.Longitude, x.Date });
            builder.Property(x => x.Latitude).HasPrecision(8, 6);
            builder.Property(x => x.Longitude).HasPrecision(9, 6);
        });
    }

    public override int SaveChanges()
    {
        ApplyTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyTimestamps()
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var entry in ChangeTracker.Entries<LocationMasterRecord>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
    }
}
