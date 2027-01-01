using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests;

public sealed class SqliteTestDatabaseFixture : IDisposable
{
    private readonly string filePath;
    private readonly DbContextOptions<WeatherScheduleDbContext> options;

    public SqliteConnection Connection { get; }

    public SqliteTestDatabaseFixture()
    {
        filePath = Path.Combine(Path.GetTempPath(), "WeatherSchedule.Tests", $"{Guid.NewGuid():N}.db");
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        Connection = new SqliteConnection($"DataSource={filePath}");
        Connection.Open();

        options = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
            .UseSqlite(Connection)
            .Options;

        using var dbContext = new WeatherScheduleDbContext(options, TimeProvider.System);
        dbContext.Database.Migrate();
    }

    // 各テストクラスのコンストラクタ(= テストごとに実行される)から呼び、全テーブルを空にする。
    public void ResetData()
    {
        using var dbContext = new WeatherScheduleDbContext(options, TimeProvider.System);
        var tableNames = dbContext.Model.GetEntityTypes()
            .Select(entityType => entityType.GetTableName())
            .Where(tableName => tableName is not null)
            .Distinct()
            .ToList();

        dbContext.Database.ExecuteSqlRaw("PRAGMA foreign_keys = OFF;");
        foreach (var tableName in tableNames)
        {
            // テーブル名はモデルから取得した値のため、外部入力は混ざらない。
#pragma warning disable EF1002
            dbContext.Database.ExecuteSqlRaw($"DELETE FROM \"{tableName}\";");
#pragma warning restore EF1002
        }
        dbContext.Database.ExecuteSqlRaw("PRAGMA foreign_keys = ON;");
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
