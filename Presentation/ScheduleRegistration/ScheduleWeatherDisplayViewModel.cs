using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using Domain;

namespace Presentation;

public partial class ScheduleWeatherDisplayViewModel : ObservableObject
{
    private readonly LocationWeathers weathers;
    private readonly SchedulePeriodInputViewModel period;

    public ScheduleWeatherDisplayViewModel(LocationWeathers weathers, SchedulePeriodInputViewModel period)
    {
        this.weathers = weathers;
        this.period = period;

        weathers.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Weathers));
        period.Changed += (_, _) => OnPropertyChanged(nameof(Weathers));
    }

    public IReadOnlyList<KeyValuePair<DateOnly, WeatherCondition>> Weathers => FilterWeathersInRange();

    private List<KeyValuePair<DateOnly, WeatherCondition>> FilterWeathersInRange()
    {
        SchedulePeriod? target = null;
        switch (period.BuildPeriod())
        {
            case SchedulePeriod created:
                target = created;
                break;
            case SchedulePeriodStartAfterEnd:
                return new List<KeyValuePair<DateOnly, WeatherCondition>>();
        }
        target = target ?? throw new UnreachableException();

        return weathers
            .Where(pair => pair.Key >= target.StartDate.Value && pair.Key <= target.LastDate)
            .OrderBy(pair => pair.Key)
            .ToList();
    }
}
