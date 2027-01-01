using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// ローカル版のテーブルの読み書き。予定も場所と同じDBにあるため、1回のQueryで結合できる
public interface ILocalDbContext : ISharedDbContext
{
    DbSet<ScheduleRecord> ScheduleRecords { get; }
}
