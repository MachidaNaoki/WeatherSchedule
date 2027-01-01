namespace Domain;

public sealed class Schedule
{
    public ScheduleIdentity? Identity { get; }
    public ScheduleTitle? Title { get; private set; }
    public SchedulePeriod Period { get; private set; }
    public LocationName? Location { get; private set; }
    public ScheduleDescription Description { get; private set; }
    public WeatherWarningConditions? WarningConditions { get; private set; }
    public bool IsDeleted { get; private set; }

    public Schedule(ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description, WeatherWarningConditions? warningConditions)
    {
        Title = title;
        Period = period;
        Location = location;
        Description = description;
        WarningConditions = warningConditions;
    }

    public Schedule(ScheduleIdentity identity, ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description, WeatherWarningConditions? warningConditions)
    {
        Identity = identity;
        Title = title;
        Period = period;
        Location = location;
        Description = description;
        WarningConditions = warningConditions;
    }

    public void Update(ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description, WeatherWarningConditions? warningConditions)
    {
        Title = title;
        Period = period;
        Location = location;
        Description = description;
        WarningConditions = warningConditions;
    }

    public void Delete()
    {
        IsDeleted = true;
    }
}
