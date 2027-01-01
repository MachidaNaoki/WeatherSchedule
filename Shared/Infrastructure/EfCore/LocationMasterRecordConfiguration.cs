using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure;

// 版ごとのDbContextが、それぞれ自分の定義に組み込んで使う
public sealed class LocationMasterRecordConfiguration : IEntityTypeConfiguration<LocationMasterRecord>
{
    public void Configure(EntityTypeBuilder<LocationMasterRecord> builder)
    {
        builder.ToTable("LocationMasters");
        builder.HasKey(x => x.Name);
        builder.Property(x => x.Latitude).HasPrecision(8, 6);
        builder.Property(x => x.Longitude).HasPrecision(9, 6);
    }
}
