namespace Infrastructure;

public sealed class GoogleCalendarRawEventCacheRecord
{
    public string Id { get; set; } = string.Empty;
    public string ETag { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string? StartDate { get; set; }
    public DateTimeOffset? StartDateTimeOffset { get; set; }
    public string? EndDate { get; set; }
    public DateTimeOffset? EndDateTimeOffset { get; set; }
    public string? Location { get; set; }
    public string? Description { get; set; }
    public string? ExtendedPropertiesJson { get; set; }
    public DateTime FetchedAt { get; set; }
}
