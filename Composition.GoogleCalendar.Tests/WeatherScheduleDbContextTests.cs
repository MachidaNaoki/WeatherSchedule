using Composition;
using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Composition.Tests;

// Migrationで作ったDBを、場所・天気はWeatherScheduleDbContextで、認証トークンはGoogleCalendarDbContextで読み書きできることを確かめる。
// DBファイルが無い状態や、Migrationを適用する前の状態から始めるため、DBファイルは共有しない。
public sealed class WeatherScheduleDbContextTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.FromHours(9));

    private readonly string filePath;
    private readonly string connectionString;

    public WeatherScheduleDbContextTests()
    {
        filePath = Path.Combine(Path.GetTempPath(), "WeatherSchedule.Tests", $"{Guid.NewGuid():N}.db");
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        // 接続が残るとファイルを削除できないため、プールしない
        connectionString = $"DataSource={filePath};Pooling=False";
    }

    public void Dispose() => File.Delete(filePath);

    private DbContextOptions<T> CreateOptions<T>()
        where T : DbContext
        => new DbContextOptionsBuilder<T>().UseSqlite(connectionString).Options;

    private WeatherScheduleDbContext CreateWeatherScheduleDbContext() => new(CreateOptions<WeatherScheduleDbContext>(), new FixedTimeProvider(Now));

    private GoogleCalendarDbContext CreateGoogleCalendarDbContext() => new(CreateOptions<GoogleCalendarDbContext>());

    private void CreateExistingDatabase()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ExistingDatabase.sql"));
        command.ExecuteNonQuery();
    }

    private void Migrate()
    {
        using var dbContext = CreateWeatherScheduleDbContext();
        dbContext.Database.Migrate();
    }

    [Fact]
    public void 既存のDBにMigrateしても場所と天気のデータが残る()
    {
        CreateExistingDatabase();

        Migrate();

        using var dbContext = CreateWeatherScheduleDbContext();
        var location = Assert.Single(dbContext.LocationMasterRecords);
        Assert.Equal("高尾山", location.Name);
        Assert.Equal(35.625m, location.Latitude);
        Assert.Equal(139.243m, location.Longitude);
        Assert.Equal(2, location.Version);
        Assert.Equal(new DateTime(2026, 12, 13, 1, 0, 0), location.CreatedAt);
        Assert.Equal(new DateTime(2026, 12, 13, 1, 0, 0), location.UpdatedAt);
        var weather = Assert.Single(dbContext.OpenMeteoWeatherCacheRecords);
        Assert.Equal(35.625m, weather.Latitude);
        Assert.Equal(139.243m, weather.Longitude);
        Assert.Equal(new DateOnly(2026, 12, 19), weather.Date);
        Assert.Equal(61, weather.WeatherCode);
        Assert.Equal(new DateTime(2026, 12, 18, 1, 0, 0), weather.FetchedAt);
        Assert.True(weather.IsPermanent);
    }

    // 認証トークンが消えると、再ログインが必要になる
    [Fact]
    public void 既存のDBにMigrateしても認証トークンのデータが残る()
    {
        CreateExistingDatabase();

        Migrate();

        using var dbContext = CreateGoogleCalendarDbContext();
        var token = Assert.Single(dbContext.AuthTokenRecords);
        Assert.Equal("user", token.Key);
        Assert.Equal("dummy-encrypted-token", token.Value);
    }

    [Fact]
    public void 既存のDBにMigrateした後も3つのテーブルすべてに保存できる()
    {
        CreateExistingDatabase();
        Migrate();

        AddOneRecordToEachTable();

        AssertRecordCountOfEachTable(2);
    }

    [Fact]
    public void DBが無い状態でMigrateするとDBが作られ3つのテーブルすべてに保存できる()
    {
        Assert.False(File.Exists(filePath));

        Migrate();

        AddOneRecordToEachTable();

        AssertRecordCountOfEachTable(1);
    }

    // 日時の規則はLocationMasterTimestampInterceptorのテストで確かめる。ここでは、それを使っていることだけを確かめる
    [Fact]
    public async Task 場所を保存すると登録日時と更新日時に現在時刻が設定される()
    {
        Migrate();
        await using (var dbContext = CreateWeatherScheduleDbContext())
        {
            dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "江の島" });
            await dbContext.SaveChangesAsync();
        }

        await using var savedDbContext = CreateWeatherScheduleDbContext();
        var location = Assert.Single(savedDbContext.LocationMasterRecords);
        Assert.Equal(Now.UtcDateTime, location.CreatedAt);
        Assert.Equal(Now.UtcDateTime, location.UpdatedAt);
    }

    private void AddOneRecordToEachTable()
    {
        using var weatherScheduleDbContext = CreateWeatherScheduleDbContext();
        weatherScheduleDbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "江の島" });
        weatherScheduleDbContext.OpenMeteoWeatherCacheRecords.Add(new OpenMeteoWeatherCacheRecord { Date = new DateOnly(2026, 12, 20) });
        weatherScheduleDbContext.SaveChanges();

        using var googleCalendarDbContext = CreateGoogleCalendarDbContext();
        googleCalendarDbContext.AuthTokenRecords.Add(new AuthTokenRecord { Key = "another-user" });
        googleCalendarDbContext.SaveChanges();
    }

    private void AssertRecordCountOfEachTable(int expected)
    {
        using var weatherScheduleDbContext = CreateWeatherScheduleDbContext();
        Assert.Equal(expected, weatherScheduleDbContext.LocationMasterRecords.Count());
        Assert.Equal(expected, weatherScheduleDbContext.OpenMeteoWeatherCacheRecords.Count());

        using var googleCalendarDbContext = CreateGoogleCalendarDbContext();
        Assert.Equal(expected, googleCalendarDbContext.AuthTokenRecords.Count());
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
    }
}
