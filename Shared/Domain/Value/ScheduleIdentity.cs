namespace Domain;

public sealed record ScheduleIdentity
{
    public ScheduleId Id { get; }
    public string Version { get; }

    public ScheduleIdentity(ScheduleId id, string version)
    {
        Id = id;
        Version = version;
    }
}
