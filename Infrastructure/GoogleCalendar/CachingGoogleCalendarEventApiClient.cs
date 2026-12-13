using System.Net;
using System.Text.Json;
using Google;
using Google.Apis.Calendar.v3.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class CachingGoogleCalendarEventApiClient(
    GoogleCalendarEventApiClient innerApi,
    WeatherScheduleDbContext dbContext,
    TimeProvider timeProvider)
    : IGoogleCalendarRawEventListApi, IGoogleCalendarRawEventGetApi, IGoogleCalendarRawEventWriteApi
{
    // Google Calendar APIのレート制限(1分あたりのユーザー単位の上限)に合わせた有効期間
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(1);

    public async Task<IReadOnlyList<Event>> ListAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default)
    {
        // 期間指定の取得はキャッシュを読まず常に実APIを呼ぶ。期間内の予定の増減(追加・削除・期間外への移動)は
        // 個々のIdに対するキャッシュの新旧だけでは検知できないため。取得結果は後続のGetAsync用にキャッシュへ反映する。
        var items = await innerApi.ListAsync(start, end, cancellationToken);


        // OPTIMIZE: 件数が増えてこのIN句1クエリ+ChangeTracker方式がボトルネックになったら、
        // EFCore.BulkExtensions等のバルクUPSERTライブラリの導入を検討する。
        var ids = items.Select(item => item.Id).ToList();
        var existingRecords = await dbContext.GoogleCalendarRawEventCacheRecords
            .Where(record => ids.Contains(record.Id))
            .ToDictionaryAsync(record => record.Id, cancellationToken);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var item in items)
        {
            if (existingRecords.TryGetValue(item.Id, out var existing))
            {
                CopyTo(item, now, existing);
            }
            else
            {
                dbContext.GoogleCalendarRawEventCacheRecords.Add(ToRecord(item, now));
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return items;
    }

    public async Task<Event> GetAsync(string id)
    {
        // Idで指定した1件の取得なので、ListAsyncと違い対象の存否・内容の変化はキャッシュの新旧だけで判断できる。
        // 書き込み系は常にETagによる楽観ロックを実APIに対して行うため、ここでの多少の鮮度低下は整合性に影響しない。
        var cached = await dbContext.GoogleCalendarRawEventCacheRecords.FindAsync(id);
        if (cached is not null && timeProvider.GetUtcNow().UtcDateTime - cached.FetchedAt < CacheDuration)
        {
            return ToEvent(cached);
        }

        var data = await innerApi.GetAsync(id);
        await UpsertAsync(dbContext, data, timeProvider.GetUtcNow().UtcDateTime);
        await dbContext.SaveChangesAsync();
        return data;
    }

    public async Task<Event> InsertAsync(Event body)
    {
        var result = await innerApi.InsertAsync(body);

        await UpsertAsync(dbContext, result, timeProvider.GetUtcNow().UtcDateTime);
        await dbContext.SaveChangesAsync();
        return result;
    }

    public async Task<Event> UpdateAsync(Event body, string id)
    {
        try
        {
            var result = await innerApi.UpdateAsync(body, id);

            await UpsertAsync(dbContext, result, timeProvider.GetUtcNow().UtcDateTime);
            await dbContext.SaveChangesAsync();
            return result;
        }
        catch (GoogleApiException exception) when (IsConflict(exception))
        {
            await RemoveAsync(id);
            throw;
        }
    }

    public async Task DeleteAsync(string id, string eTag)
    {
        try
        {
            await innerApi.DeleteAsync(id, eTag);
            await RemoveAsync(id);
        }
        catch (GoogleApiException exception) when (IsConflict(exception))
        {
            await RemoveAsync(id);
            throw;
        }
    }

    // この層はAdapterの手前(PortのStatusへの変換より下)にあるため、
    // 生のGoogleApiExceptionのHttpStatusCodeで対象が無効化されたかどうかを判断する。
    private static bool IsConflict(GoogleApiException exception)
        => exception.HttpStatusCode is HttpStatusCode.NotFound or HttpStatusCode.PreconditionFailed;

    private async Task RemoveAsync(string id)
    {
        var existing = await dbContext.GoogleCalendarRawEventCacheRecords.FindAsync(id);
        if (existing is not null)
        {
            dbContext.GoogleCalendarRawEventCacheRecords.Remove(existing);
            await dbContext.SaveChangesAsync();
        }
    }

    private static async Task UpsertAsync(WeatherScheduleDbContext dbContext, Event data, DateTime fetchedAt)
    {
        var existing = await dbContext.GoogleCalendarRawEventCacheRecords.FindAsync(data.Id);
        if (existing is null)
        {
            dbContext.GoogleCalendarRawEventCacheRecords.Add(ToRecord(data, fetchedAt));
        }
        else
        {
            CopyTo(data, fetchedAt, existing);
        }
    }

    private static Event ToEvent(GoogleCalendarRawEventCacheRecord record) => new()
    {
        Id = record.Id,
        ETag = record.ETag,
        Summary = record.Summary,
        Start = new EventDateTime { Date = record.StartDate, DateTimeDateTimeOffset = record.StartDateTimeOffset },
        End = new EventDateTime { Date = record.EndDate, DateTimeDateTimeOffset = record.EndDateTimeOffset },
        Location = record.Location,
        Description = record.Description,
        ExtendedProperties = ToExtendedProperties(record.ExtendedPropertiesJson),
    };

    private static GoogleCalendarRawEventCacheRecord ToRecord(Event data, DateTime fetchedAt) => new()
    {
        Id = data.Id,
        ETag = data.ETag,
        Summary = data.Summary,
        StartDate = data.Start.Date,
        StartDateTimeOffset = data.Start.DateTimeDateTimeOffset,
        EndDate = data.End.Date,
        EndDateTimeOffset = data.End.DateTimeDateTimeOffset,
        Location = data.Location,
        Description = data.Description,
        ExtendedPropertiesJson = ToExtendedPropertiesJson(data.ExtendedProperties),
        FetchedAt = fetchedAt,
    };

    private static void CopyTo(Event data, DateTime fetchedAt, GoogleCalendarRawEventCacheRecord record)
    {
        record.ETag = data.ETag;
        record.Summary = data.Summary;
        record.StartDate = data.Start.Date;
        record.StartDateTimeOffset = data.Start.DateTimeDateTimeOffset;
        record.EndDate = data.End.Date;
        record.EndDateTimeOffset = data.End.DateTimeDateTimeOffset;
        record.Location = data.Location;
        record.Description = data.Description;
        record.ExtendedPropertiesJson = ToExtendedPropertiesJson(data.ExtendedProperties);
        record.FetchedAt = fetchedAt;
    }

    // この層は生のEventをキャッシュするだけで、ExtendedPropertiesに何が入っているか(警告条件等)は知らない。
    private static Event.ExtendedPropertiesData? ToExtendedProperties(string? json)
        => json is null ? null : new Event.ExtendedPropertiesData { Private__ = JsonSerializer.Deserialize<Dictionary<string, string>>(json) };

    private static string? ToExtendedPropertiesJson(Event.ExtendedPropertiesData? extendedProperties)
        => extendedProperties?.Private__ is { Count: > 0 } properties ? JsonSerializer.Serialize(properties) : null;
}
