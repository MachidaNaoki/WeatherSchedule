using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure;

// 版ごとのDbContextが、それぞれ自分の定義に組み込んで使う
public sealed class OpenMeteoWeatherCacheRecordConfiguration : IEntityTypeConfiguration<OpenMeteoWeatherCacheRecord>
{
    public void Configure(EntityTypeBuilder<OpenMeteoWeatherCacheRecord> builder)
    {
        builder.ToTable("OpenMeteoWeatherCache");
        builder.HasKey(x => new { x.Latitude, x.Longitude, x.Date });
        builder.Property(x => x.Latitude).HasPrecision(8, 6);
        builder.Property(x => x.Longitude).HasPrecision(9, 6);
    }
}
