using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public partial class WarningConditionRowViewModel : ObservableObject
{
    private readonly SchedulePeriodInputViewModel period;
    private readonly IReadOnlyDictionary<DateOnly, WeatherCondition> weathersByDate;
    private readonly HashSet<WeatherCondition> conditions;
    private readonly Action<WarningConditionRowViewModel> onDeleteRequested;
    private readonly Action onOffsetChanged;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(JudgmentDate))]
    [NotifyPropertyChangedFor(nameof(JudgmentDateWeather))]
    private DayOffset offset;

    public WarningConditionRowViewModel(
        SchedulePeriodInputViewModel period,
        IReadOnlyDictionary<DateOnly, WeatherCondition> weathersByDate,
        Action<WarningConditionRowViewModel> onDeleteRequested,
        Action onOffsetChanged,
        DayOffset? offset = null,
        IEnumerable<WeatherCondition>? conditions = null)
    {
        this.period = period;
        this.weathersByDate = weathersByDate;
        this.offset = offset ?? new DayOffset(0);
        this.conditions = conditions is null ? new HashSet<WeatherCondition>() : new HashSet<WeatherCondition>(conditions);
        this.onDeleteRequested = onDeleteRequested;
        this.onOffsetChanged = onOffsetChanged;
        WeatherChecks = Enum.GetValues<WeatherCondition>()
            .Select(weather => new WeatherConditionCheckViewModel(weather, this.conditions))
            .ToList();

        if (weathersByDate is INotifyPropertyChanged notifier)
        {
            notifier.PropertyChanged += (_, _) => OnPropertyChanged(nameof(JudgmentDateWeather));
        }
    }

    public IReadOnlySet<WeatherCondition> Conditions => conditions;

    // 天気の列はenumから作るため、天気を足すと画面の列も増える
    public IReadOnlyList<WeatherConditionCheckViewModel> WeatherChecks { get; }

    public WarningJudgmentDate JudgmentDate => WarningJudgmentDate.Create(Offset, new ScheduleStartDate(period.StartDate));

    public WeatherCondition? JudgmentDateWeather => weathersByDate.TryGetValue(JudgmentDate.Value, out var weather) ? weather : null;

    [RelayCommand]
    private void DeleteButtonClicked()
    {
        onDeleteRequested(this);
    }

    partial void OnOffsetChanged(DayOffset value)
    {
        onOffsetChanged();
    }
}
