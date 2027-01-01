using Application;

namespace Batch;

// 天気警告バッチの流れ。UseCaseを順に呼び、結果に応じて利用者に見せる文を出力する
public sealed class WeatherWarningBatch(
    ICheckLoginStatusUseCase checkLoginStatusUseCase,
    IGetWeatherWarningTargetsUseCase getWeatherWarningTargetsUseCase,
    INotifyWeatherWarningsUseCase notifyWeatherWarningsUseCase,
    TextWriter output,
    TextWriter error)
{
    public async Task<WeatherWarningBatchResult> ExecuteAsync(ScheduleRetrievalPeriod period)
    {
        output.WriteLine(BatchOutputFormatter.FormatPeriod(period));
        output.WriteLine("ログインを確認しています...");
        // 未ログインのままカレンダーを取得すると、認証のためにブラウザが開いて待ち続けるため、先に確かめる
        var loginStatus = await checkLoginStatusUseCase.ExecuteAsync(CancellationToken.None);
        switch (loginStatus)
        {
            case LoggedIn:
                break;
            case NotLoggedIn:
                error.WriteLine("ログインしていません。WeatherScheduleを起動してログインしてください");
                return new WeatherWarningBatchNotLoggedIn();
        }

        output.WriteLine("予定を取得しています...");
        var result = await getWeatherWarningTargetsUseCase.ExecuteAsync(period);
        switch (result)
        {
            case WeatherWarningTargetsFound found:
                if (found.UnregisteredLocations.Count > 0)
                {
                    WriteLines(BatchOutputFormatter.FormatUnregisteredLocations(found.UnregisteredLocations));
                }

                await NotifyAsync(found.Targets);
                break;
            case NoWeatherWarningTargetSchedules:
                output.WriteLine("場所と警告条件が設定された予定はありませんでした");
                break;
            case AllWeatherWarningLocationsUnregistered unregistered:
                WriteLines(BatchOutputFormatter.FormatUnregisteredLocations(unregistered.Locations));
                output.WriteLine("天気を確認できる予定はありませんでした");
                break;
        }

        return new WeatherWarningBatchCompleted();
    }

    private async Task NotifyAsync(WeatherWarningTargets targets)
    {
        var scheduleCount = targets.Schedules.Groups.Values.Sum(group => group.Targets.Count);
        output.WriteLine($"{scheduleCount}件の予定を天気予報と照合しています...");
        await notifyWeatherWarningsUseCase.ExecuteAsync(targets);
        // 警告の有無や内容は天気から判断した情報のため、コンソールには出さず、天気データの出典のリンクを付けられる通知だけで知らせる
        output.WriteLine("照合が終わりました。警告する予定がある場合は、Windows の通知でお知らせします");
    }

    private void WriteLines(IEnumerable<string> lines)
    {
        foreach (var line in lines)
        {
            output.WriteLine(line);
        }
    }
}

// 最後まで進んだ。対象の予定や警告する予定が無かった場合も含む
public sealed record WeatherWarningBatchCompleted;

// 未ログインのため、予定を取得せずに終えた
public sealed record WeatherWarningBatchNotLoggedIn;

public union WeatherWarningBatchResult(WeatherWarningBatchCompleted, WeatherWarningBatchNotLoggedIn);
