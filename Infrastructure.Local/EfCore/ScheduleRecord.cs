namespace Infrastructure;

public sealed class ScheduleRecord
{
    public string Id { get; set; } = string.Empty;
    public int Version { get; set; }
    public string? Title { get; set; }
    public DateOnly StartDate { get; set; }
    // 終日の予定では、開始時刻と終了時刻の両方がnull
    public TimeOnly? StartTime { get; set; }
    public DateOnly EndDate { get; set; }
    public TimeOnly? EndTime { get; set; }
    public string? Location { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? WarningConditionsJson { get; set; }
}
