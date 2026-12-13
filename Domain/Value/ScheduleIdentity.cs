namespace Domain;

public sealed record ScheduleIdentity
{
    public ScheduleId Id { get; }
    public string ETag { get; }

    public ScheduleIdentity(ScheduleId id, string eTag)
    {
        Id = id;
        ETag = eTag;
    }
}
