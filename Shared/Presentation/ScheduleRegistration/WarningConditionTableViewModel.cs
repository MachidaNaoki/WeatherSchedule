using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public partial class WarningConditionTableViewModel : ObservableObject
{
    private readonly SchedulePeriodInputViewModel period;
    private readonly LocationWeathers weathers;

    public WarningConditionTableViewModel(SchedulePeriodInputViewModel period, LocationWeathers weathers)
    {
        this.period = period;
        this.weathers = weathers;
    }

    /// <summary>
    /// 行の追加・削除・Offsetの変更で発火する。判定日は期間入力の開始日からも求まるが、
    /// 開始日の変更はこの表が持つ値の変化ではないため、ここでは通知しない。
    /// </summary>
    public event EventHandler? OffsetsChanged;

    public ObservableCollection<WarningConditionRowViewModel> WarningConditionRows { get; } = new();

    // 見出しの天気の列。行のWeatherChecksと同じくenumの定義順に並べる
    public IReadOnlyList<WeatherCondition> WeatherColumns { get; } = Enum.GetValues<WeatherCondition>();

    public IReadOnlyList<DayOffset> OffsetOptions { get; } = Enumerable.Range(-7, 15).Select(value => new DayOffset(value)).ToList();

    public IReadOnlyList<DateOnly> JudgmentDates => WarningConditionRows.Select(row => row.JudgmentDate.Value).ToList();

    public void LoadWarningConditions(WeatherWarningConditions? warningConditions)
    {
        if (warningConditions is null)
        {
            return;
        }

        foreach (var (offset, conditions) in warningConditions.Conditions)
        {
            AddRow(offset, conditions.Value);
        }
    }

    [RelayCommand]
    private void AddWarningConditionRowButtonClicked()
    {
        AddRow(new DayOffset(0), Array.Empty<WeatherCondition>());
    }

    public WarningConditionInputResult BuildWarningConditions()
    {
        var nonEmptyConditions = WarningConditionRows
            .Select(row => (row.Offset, row.Conditions))
            .Where(x => x.Conditions.Count > 0)
            .ToList();
        if (nonEmptyConditions.Select(x => x.Offset).Distinct().Count() != nonEmptyConditions.Count)
        {
            return new WarningConditionInputDuplicateOffset();
        }

        var dictionary = nonEmptyConditions.ToDictionary(x => x.Offset, x => new WarningConditionSet(x.Conditions));
        return WeatherWarningConditions.Create(dictionary) switch
        {
            WeatherWarningConditions created => created,
            EmptyWeatherWarningConditions empty => empty,
        };
    }

    private void AddRow(DayOffset offset, IEnumerable<WeatherCondition> conditions)
    {
        WarningConditionRows.Add(new WarningConditionRowViewModel(
            period,
            weathers,
            RemoveRow,
            NotifyOffsetsChanged,
            offset,
            conditions));
        NotifyOffsetsChanged();
    }

    private void RemoveRow(WarningConditionRowViewModel row)
    {
        WarningConditionRows.Remove(row);
        NotifyOffsetsChanged();
    }

    private void NotifyOffsetsChanged()
    {
        OffsetsChanged?.Invoke(this, EventArgs.Empty);
    }
}

public sealed record WarningConditionInputDuplicateOffset;

public union WarningConditionInputResult(WeatherWarningConditions, EmptyWeatherWarningConditions, WarningConditionInputDuplicateOffset);
