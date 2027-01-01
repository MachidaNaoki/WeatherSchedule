using System.Security.Cryptography;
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
    public async Task StoreAsyncで保存すると指定したKeyで暗号化したレコードが保存される()
    {
        await dataStore.StoreAsync("user", new SampleValue { Text = "token" });

        var record = Assert.Single(dbContext.AuthTokenRecords);
        Assert.Equal("user", record.Key);
        var json = ProtectedData.Unprotect(Convert.FromBase64String(record.Value), null, DataProtectionScope.CurrentUser);
        Assert.Equal("token", JsonSerializer.Deserialize<SampleValue>(json)!.Text);
    }

    [Fact]
    public async Task 同じKeyに2回StoreAsyncすると上書きされ1件のまま更新される()
    {
        await dataStore.StoreAsync("user", new SampleValue { Text = "first" });
        await dataStore.StoreAsync("user", new SampleValue { Text = "second" });

        Assert.Single(dbContext.AuthTokenRecords);
        var result = await dataStore.GetAsync<SampleValue>("user");
        Assert.Equal("second", result!.Text);
    }

    [Fact]
    public async Task GetAsyncはStoreAsyncで保存した値を復号して返す()
    {
        await dataStore.StoreAsync("user", new SampleValue { Text = "token" });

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
        await dataStore.StoreAsync("user", new SampleValue { Text = "token" });

        await dataStore.DeleteAsync<SampleValue>("user");

        Assert.Empty(dbContext.AuthTokenRecords);
    }

    [Fact]
    public async Task ClearAsyncで全件削除される()
    {
        await dataStore.StoreAsync("user", new SampleValue { Text = "token" });

        await dataStore.ClearAsync();

        Assert.Empty(dbContext.AuthTokenRecords);
    }

    private sealed class SampleValue
    {
        public string Text { get; set; } = string.Empty;
    }
}
