using System.Text.Json;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class EfCoreDataStoreTests : IDisposable
{
    private readonly WeatherScheduleDbContext dbContext;
    private readonly EfCoreDataStore dataStore;

    public EfCoreDataStoreTests(SqliteTestDatabaseFixture fixture)
    {
        var options = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
            .UseSqlite(fixture.Connection)
            .Options;

        dbContext = new WeatherScheduleDbContext(options, TimeProvider.System);
        fixture.ResetData();
        dataStore = new EfCoreDataStore(new TestDbContextFactory(options));
    }

    public void Dispose()
    {
        dbContext.Dispose();
    }

    [Fact]
    public async Task StoreAsyncで保存すると指定したKeyでレコードが保存される()
    {
        await dataStore.StoreAsync("user", new SampleValue { Text = "token" });

        var record = Assert.Single(dbContext.AuthTokenRecords);
        Assert.Equal("user", record.Key);
        var value = JsonSerializer.Deserialize<SampleValue>(record.Value);
        Assert.Equal("token", value!.Text);
    }

    [Fact]
    public async Task 同じKeyに2回StoreAsyncすると上書きされ1件のまま更新される()
    {
        await dataStore.StoreAsync("user", new SampleValue { Text = "first" });
        await dataStore.StoreAsync("user", new SampleValue { Text = "second" });

        var record = Assert.Single(dbContext.AuthTokenRecords);
        var value = JsonSerializer.Deserialize<SampleValue>(record.Value);
        Assert.Equal("second", value!.Text);
    }

    [Fact]
    public async Task GetAsyncは保存されているレコードをデシリアライズして返す()
    {
        dbContext.AuthTokenRecords.Add(new AuthTokenRecord { Key = "user", Value = JsonSerializer.Serialize(new SampleValue { Text = "token" }) });
        dbContext.SaveChanges();

        var result = await dataStore.GetAsync<SampleValue>("user");

        Assert.Equal("token", result!.Text);
    }

    [Fact]
    public async Task 保存されていないKeyをGetAsyncするとnullが返る()
    {
        var result = await dataStore.GetAsync<SampleValue>("user");

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsyncは指定したレコードを削除する()
    {
        dbContext.AuthTokenRecords.Add(new AuthTokenRecord { Key = "user", Value = JsonSerializer.Serialize(new SampleValue { Text = "token" }) });
        dbContext.SaveChanges();

        await dataStore.DeleteAsync<SampleValue>("user");

        Assert.Empty(dbContext.AuthTokenRecords);
    }

    [Fact]
    public async Task ClearAsyncで全件削除される()
    {
        dbContext.AuthTokenRecords.Add(new AuthTokenRecord { Key = "user", Value = JsonSerializer.Serialize(new SampleValue { Text = "token" }) });
        dbContext.SaveChanges();

        await dataStore.ClearAsync();

        Assert.Empty(dbContext.AuthTokenRecords);
    }

    private sealed class SampleValue
    {
        public string Text { get; set; } = string.Empty;
    }
}
