using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests;

public sealed class SqliteTestDatabaseFixture : IDisposable
{
    private readonly string filePath;
    private readonly DbContextOptions<TestLocalDbContext> options;

    public SqliteConnection Connection { get; }

    public SqliteTestDatabaseFixture()
    {
        filePath = Path.Combine(Path.GetTempPath(), "WeatherSchedule.Tests", $"{Guid.NewGuid():N}.db");
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        Connection = new SqliteConnection($"DataSource={filePath}");
        Connection.Open();

        options = new DbContextOptionsBuilder<TestLocalDbContext>()
            .UseSqlite(Connection)
            .Options;

        using var dbContext = CreateDbContext();
        dbContext.Database.EnsureCreated();
    }

    public TestLocalDbContext CreateDbContext() => new(options);

    // 各テストクラスのコンストラクタ(= テストごとに実行される)から呼び、予定と場所を空にする。
    public void ResetData()
    {
        using var dbContext = CreateDbContext();
        dbContext.ScheduleRecords.ExecuteDelete();
        dbContext.LocationMasterRecords.ExecuteDelete();
    }

    // テストの準備用。Repositoryとは別のDbContextで保存する。
    public void AddRecord(ScheduleRecord record)
    {
        using var dbContext = CreateDbContext();
        dbContext.ScheduleRecords.Add(record);
        dbContext.SaveChanges();
    }

    public void AddRecord(LocationMasterRecord record)
    {
        using var dbContext = CreateDbContext();
        dbContext.LocationMasterRecords.Add(record);
        dbContext.SaveChanges();
    }

    public void Dispose()
    {
        Connection.Dispose();
        SqliteConnection.ClearPool(Connection);
        File.Delete(filePath);
    }
}

[CollectionDefinition("Database")]
public class DatabaseCollection : ICollectionFixture<SqliteTestDatabaseFixture>;
