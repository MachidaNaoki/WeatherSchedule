using System.Diagnostics;
using Application;
using CommunityToolkit.Mvvm.ComponentModel;
using Domain;

namespace Presentation;

public partial class ScheduleWeatherViewModel : ObservableObject
{
    private readonly IScopeFactory<GetLocationWeatherUseCase> getLocationWeatherUseCaseScopeFactory;
    private readonly SchedulePeriodInputViewModel period;
    private readonly ScheduleLocationInputViewModel location;
    private CancellationTokenSource? weatherRefreshCancellation;

    [ObservableProperty]
    private IReadOnlyList<KeyValuePair<DateOnly, WeatherCondition>> weathers = Array.Empty<KeyValuePair<DateOnly, WeatherCondition>>();

    private ScheduleWeatherViewModel(
        IScopeFactory<GetLocationWeatherUseCase> getLocationWeatherUseCaseScopeFactory,
        SchedulePeriodInputViewModel period,
        ScheduleLocationInputViewModel location)
    {
        this.getLocationWeatherUseCaseScopeFactory = getLocationWeatherUseCaseScopeFactory;
        this.period = period;
        this.location = location;

        // 結果を待たずに捨てる(_ = RefreshAsync())と想定外の例外がTaskの中に残って消えるため、async voidで受ける。
        // async voidで起きた例外はDispatcherに戻されるため、グローバル例外ハンドラ(App.OnDispatcherUnhandledException)に届く。
        period.Changed += async (_, _) => await RefreshAsync();
        location.Changed += async (_, _) => await RefreshAsync();
    }

    public static async Task<ScheduleWeatherViewModel> CreateAsync(
        IScopeFactory<GetLocationWeatherUseCase> getLocationWeatherUseCaseScopeFactory,
        SchedulePeriodInputViewModel period,
        ScheduleLocationInputViewModel location)
    {
        var viewModel = new ScheduleWeatherViewModel(getLocationWeatherUseCaseScopeFactory, period, location);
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
        // 完了順が入れ替わっても古い結果でWeathersが上書きされないようにするため。
        weatherRefreshCancellation?.Cancel();
        weatherRefreshCancellation?.Dispose();
        weatherRefreshCancellation = null;
        Weathers = Array.Empty<KeyValuePair<DateOnly, WeatherCondition>>();

        SchedulePeriod? target = null;
        switch (period.BuildPeriod())
        {
            case SchedulePeriod created:
                target = created;
                break;
            case SchedulePeriodStartAfterEnd:
                return;
        }
        target = target ?? throw new UnreachableException();

        if (!location.LocationNames.Contains(location.Location))
        {
            return;
        }

        var cancellation = new CancellationTokenSource();
        weatherRefreshCancellation = cancellation;

        await using var scope = getLocationWeatherUseCaseScopeFactory.Create();
        var weatherByDate = await scope.Instance.ExecuteAsync(
            new LocationName(location.Location), target.StartDate, target.LastDate, cancellation.Token);
        Weathers = weatherByDate.OrderBy(pair => pair.Key).ToList();
    }
}
