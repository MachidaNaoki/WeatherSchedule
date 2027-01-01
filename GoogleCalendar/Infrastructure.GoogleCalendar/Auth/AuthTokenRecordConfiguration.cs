using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure;

// 読み書き用のDbContextと、DB全体の定義の両方から使う
public sealed class AuthTokenRecordConfiguration : IEntityTypeConfiguration<AuthTokenRecord>
{
    public void Configure(EntityTypeBuilder<AuthTokenRecord> builder)
    {
        builder.ToTable("AuthTokens");
        builder.HasKey(x => x.Key);
    }
}
