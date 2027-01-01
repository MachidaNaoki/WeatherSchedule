using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.Tests;

public sealed class SqliteTestDatabaseFixture : IDisposable
{
    private readonly string filePath;
    private readonly DbContextOptions<GoogleCalendarDbContext> options;

    public SqliteConnection Connection { get; }

    public SqliteTestDatabaseFixture()
    {
        filePath = Path.Combine(Path.GetTempPath(), "WeatherSchedule.Tests", $"{Guid.NewGuid():N}.db");
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        Connection = new SqliteConnection($"DataSource={filePath}");
        Connection.Open();

        options = new DbContextOptionsBuilder<GoogleCalendarDbContext>()
            .UseSqlite(Connection)
            .Options;

        using var dbContext = new GoogleCalendarDbContext(options);
        dbContext.Database.EnsureCreated();

        // 座標の取得は共通のテーブルを読む。EnsureCreatedは既にテーブルがあるDBには何も作らないため、テーブルだけを足す
        using var sharedDbContext = CreateSharedDbContext();
        sharedDbContext.GetService<IRelationalDatabaseCreator>().CreateTables();
    }

    public TestSharedDbContext CreateSharedDbContext()
        => new(new DbContextOptionsBuilder<TestSharedDbContext>().UseSqlite(Connection).Options);

    // 各テストクラスのコンストラクタ(= テストごとに実行される)から呼び、全テーブルを空にする。
    public void ResetData()
    {
        using var dbContext = new GoogleCalendarDbContext(options);
        DeleteAllRows(dbContext);

        using var sharedDbContext = CreateSharedDbContext();
        DeleteAllRows(sharedDbContext);
    }

    private static void DeleteAllRows(DbContext dbContext)
    {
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
