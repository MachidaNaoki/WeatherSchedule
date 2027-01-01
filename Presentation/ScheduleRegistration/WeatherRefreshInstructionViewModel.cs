using System.Diagnostics;
using Application;
using Domain;

namespace Presentation;

public sealed class WeatherRefreshInstructionViewModel
{
    private readonly SchedulePeriodInputViewModel period;
    private readonly ScheduleLocationInputViewModel location;
    private readonly WarningConditionTableViewModel warningConditions;
    private readonly LocationWeathers weathers;
    private CancellationTokenSource? weatherRefreshCancellation;

    private WeatherRefreshInstructionViewModel(
        SchedulePeriodInputViewModel period,
        ScheduleLocationInputViewModel location,
        WarningConditionTableViewModel warningConditions,
        LocationWeathers weathers)
    {
        this.period = period;
        this.location = location;
        this.warningConditions = warningConditions;
        this.weathers = weathers;

        // 結果を待たずに捨てる(_ = RefreshAsync())と想定外の例外がTaskの中に残って消えるため、async voidで受ける。
        // async voidで起きた例外はDispatcherに戻されるため、グローバル例外ハンドラ(App.OnDispatcherUnhandledException)に届く。
        period.Changed += async (_, _) => await RefreshAsync();
        location.Changed += async (_, _) => await RefreshAsync();
        // 判定日は開始日とOffsetから求まる。開始日の変更はperiod.Changedで受けるため、警告条件表からはOffsetの変更だけを受ける。
        // 判定日そのものの変更を購読すると、開始日の変更1回で期間と判定日の両方から通知が来て、天気取得が重なる。
        warningConditions.OffsetsChanged += async (_, _) => await RefreshAsync();
    }

    public static async Task<WeatherRefreshInstructionViewModel> CreateAsync(
        SchedulePeriodInputViewModel period,
        ScheduleLocationInputViewModel location,
        WarningConditionTableViewModel warningConditions,
        LocationWeathers weathers)
    {
        var viewModel = new WeatherRefreshInstructionViewModel(period, location, warningConditions, weathers);
        await viewModel.LoadAsync();
        return viewModel;
    }

    public async Task RefreshAsync()
    {
        try
        {
            await LoadAsync();
        }
        // 新しい取得を始めるときに自分で前回分を取り消した結果なので、失敗ではない
        catch (OperationCanceledException)
        {
        }
    }

    private async Task LoadAsync()
    {
        // 前回分が実行中でも、ここで必ずキャンセルしてから新しいリクエストを開始する。
        // 完了順が入れ替わっても古い結果で保持が上書きされないようにするため。
        weatherRefreshCancellation?.Cancel();
        weatherRefreshCancellation?.Dispose();
        weatherRefreshCancellation = null;

        SchedulePeriod? target = null;
        switch (period.BuildPeriod())
        {
            case SchedulePeriod created:
                target = created;
                break;
            case SchedulePeriodStartAfterEnd:
                weathers.Clear();
                return;
        }
        target = target ?? throw new UnreachableException();

        if (!location.LocationNames.Contains(location.Location))
        {
            weathers.Clear();
            return;
        }

        var cancellation = new CancellationTokenSource();
        weatherRefreshCancellation = cancellation;

        await weathers.RefreshAsync(new LocationName(location.Location), BuildDates(target), cancellation.Token);
    }

    private HashSet<DateOnly> BuildDates(SchedulePeriod target)
    {
        var dates = new HashSet<DateOnly>();
        for (var date = target.StartDate.Value; date <= target.LastDate; date = date.AddDays(1))
        {
            dates.Add(date);
        }

        foreach (var judgmentDate in warningConditions.JudgmentDates)
        {
            dates.Add(judgmentDate);
        }

        return dates;
    }
}
