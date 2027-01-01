using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// どの版も使うテーブル(場所・天気のキャッシュ)の読み書き。DB全体の構成は版によって違うため、実装は版を組み立てる側が持つ
public interface ISharedDbContext
{
    DbSet<LocationMasterRecord> LocationMasterRecords { get; }
    DbSet<OpenMeteoWeatherCacheRecord> OpenMeteoWeatherCacheRecords { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
