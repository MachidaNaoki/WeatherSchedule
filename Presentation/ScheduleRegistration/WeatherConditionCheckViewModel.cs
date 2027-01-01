using CommunityToolkit.Mvvm.ComponentModel;
using Domain;

namespace Presentation;

public class WeatherConditionCheckViewModel : ObservableObject
{
    private readonly ISet<WeatherCondition> conditions;

    public WeatherConditionCheckViewModel(WeatherCondition weather, ISet<WeatherCondition> conditions)
    {
        Weather = weather;
        this.conditions = conditions;
    }

    public WeatherCondition Weather { get; }

    public bool IsChecked
    {
        get => conditions.Contains(Weather);
        set
        {
            if (value)
            {
                conditions.Add(Weather);
            }
            else
            {
                conditions.Remove(Weather);
            }

            OnPropertyChanged();
        }
    }
}
