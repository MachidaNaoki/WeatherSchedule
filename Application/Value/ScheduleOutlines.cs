namespace Application;

public sealed record ScheduleOutlines
{
    public IReadOnlyCollection<ScheduleOutline> Outlines { get; }

    public ScheduleOutlines(IEnumerable<ScheduleOutline> outlines)
    {
        Outlines = outlines.ToList();
    }
}
