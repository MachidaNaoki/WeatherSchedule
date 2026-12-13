using System.Text.Json;
using Google.Apis.Util.Store;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfCoreDataStore(IDbContextFactory<WeatherScheduleDbContext> dbContextFactory) : IDataStore
{
    public async Task StoreAsync<T>(string key, T value)
    {
        using var dbContext = dbContextFactory.CreateDbContext();
        var record = await dbContext.AuthTokenRecords.SingleOrDefaultAsync(r => r.Key == key);
        var json = JsonSerializer.Serialize(value);

        if (record is null)
        {
            dbContext.AuthTokenRecords.Add(new AuthTokenRecord { Key = key, Value = json });
        }
        else
        {
            record.Value = json;
        }

        await dbContext.SaveChangesAsync();
    }

    public async Task<T> GetAsync<T>(string key)
    {
        using var dbContext = dbContextFactory.CreateDbContext();
        var record = await dbContext.AuthTokenRecords.SingleOrDefaultAsync(r => r.Key == key);
        return record is null ? default! : JsonSerializer.Deserialize<T>(record.Value)!;
    }

    public async Task DeleteAsync<T>(string key)
    {
        using var dbContext = dbContextFactory.CreateDbContext();
        var record = await dbContext.AuthTokenRecords.SingleOrDefaultAsync(r => r.Key == key);
        if (record is not null)
        {
            dbContext.AuthTokenRecords.Remove(record);
            await dbContext.SaveChangesAsync();
        }
    }

    public async Task ClearAsync()
    {
        using var dbContext = dbContextFactory.CreateDbContext();
        dbContext.AuthTokenRecords.RemoveRange(dbContext.AuthTokenRecords);
        await dbContext.SaveChangesAsync();
    }
}
