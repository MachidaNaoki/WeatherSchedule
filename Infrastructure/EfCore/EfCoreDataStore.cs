using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using Google.Apis.Util.Store;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// 認証トークンを保存するため、DBのファイルを見られても使われないよう、Windowsの機能(DPAPI)で暗号化する。
// 復号できるのは、保存したときと同じPCの同じWindowsユーザーだけ。
[SupportedOSPlatform("windows")]
public sealed class EfCoreDataStore(IDbContextFactory<WeatherScheduleDbContext> dbContextFactory) : IDataStore
{
    public async Task StoreAsync<T>(string key, T value)
    {
        using var dbContext = dbContextFactory.CreateDbContext();
        var record = await dbContext.AuthTokenRecords.SingleOrDefaultAsync(r => r.Key == key);
        var encryptedValue = Encrypt(value);

        if (record is null)
        {
            dbContext.AuthTokenRecords.Add(new AuthTokenRecord { Key = key, Value = encryptedValue });
        }
        else
        {
            record.Value = encryptedValue;
        }

        await dbContext.SaveChangesAsync();
    }

    public async Task<T> GetAsync<T>(string key)
    {
        using var dbContext = dbContextFactory.CreateDbContext();
        var record = await dbContext.AuthTokenRecords.SingleOrDefaultAsync(r => r.Key == key);
        return record is null ? default! : Decrypt<T>(record.Value);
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

    private static string Encrypt<T>(T value)
        => Convert.ToBase64String(ProtectedData.Protect(
            JsonSerializer.SerializeToUtf8Bytes(value), optionalEntropy: null, DataProtectionScope.CurrentUser));

    private static T Decrypt<T>(string encryptedValue)
        => JsonSerializer.Deserialize<T>(ProtectedData.Unprotect(
            Convert.FromBase64String(encryptedValue), optionalEntropy: null, DataProtectionScope.CurrentUser))!;
}
