using Application;

namespace Batch;

// 天気警告バッチの流れ。UseCaseを順に呼び、結果に応じて利用者に見せる文を出力する
public sealed class WeatherWarningBatch(
    IGetWeatherWarningTargetsUseCase getWeatherWarningTargetsUseCase,
    INotifyWeatherWarningsUseCase notifyWeatherWarningsUseCase,
    TextWriter output)
{
    public async Task ExecuteAsync(ScheduleRetrievalPeriod period)
    {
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
