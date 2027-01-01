using Application;

namespace Batch;

// ログインの確認を先に行う天気警告バッチ。ログイン済みなら、共通の流れをそのまま実行する
public sealed class LoginRequiredWeatherWarningBatch(
    ICheckLoginStatusUseCase checkLoginStatusUseCase,
    WeatherWarningBatch weatherWarningBatch,
    TextWriter output,
    TextWriter error)
{
    public async Task<LoginRequiredWeatherWarningBatchResult> ExecuteAsync(ScheduleRetrievalPeriod period)
    {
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

        await weatherWarningBatch.ExecuteAsync(period);
        return new WeatherWarningBatchCompleted();
    }
}

// 最後まで進んだ。対象の予定や警告する予定が無かった場合も含む
public sealed record WeatherWarningBatchCompleted;

// 未ログインのため、予定を取得せずに終えた
public sealed record WeatherWarningBatchNotLoggedIn;

public union LoginRequiredWeatherWarningBatchResult(WeatherWarningBatchCompleted, WeatherWarningBatchNotLoggedIn);
