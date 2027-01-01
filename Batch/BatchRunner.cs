using System.Diagnostics;
using Application;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Batch;

// 天気警告バッチの組み立てと実行
// 想定外の例外はcatchせず、プロセスを異常終了させてWindowsのイベントログに残す
public static class BatchRunner
{
    private enum ExitCode
    {
        Succeeded = 0,
        // 1は一般的な失敗を表す値として使われることが多いため、想定内の失敗には使わない
        InvalidArguments = 2,
        NotLoggedIn = 3,
    }

    public static async Task<int> RunAsync(IReadOnlyList<string> args)
    {
        ScheduleRetrievalPeriod? period = null;
        switch (BatchArgumentsParser.Parse(args))
        {
            case ScheduleRetrievalPeriod parsed:
                period = parsed;
                break;
            case InvalidBatchArguments:
                return (int)ExitCode.InvalidArguments;
        }
        period = period ?? throw new UnreachableException();

        switch (await RunBatchAsync(period))
        {
            case WeatherWarningBatchCompleted:
                return (int)ExitCode.Succeeded;
            case WeatherWarningBatchNotLoggedIn:
                return (int)ExitCode.NotLoggedIn;
        }
        throw new UnreachableException();
    }

    private static async Task<WeatherWarningBatchResult> RunBatchAsync(ScheduleRetrievalPeriod period)
    {
        await using var serviceProvider = BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();

        WeatherScheduleDbContextFactory.EnsureDefaultDbDirectory();
        await scope.ServiceProvider.GetRequiredService<WeatherScheduleDbContext>().Database.MigrateAsync();

        // 未ログインのままカレンダーを取得すると、認証のためにブラウザが開いて待ち続けるため、先に確かめる
        var isLoggedInUseCase = scope.ServiceProvider.GetRequiredService<IsLoggedInUseCase>();
        if (!await isLoggedInUseCase.ExecuteAsync(CancellationToken.None))
        {
            return new WeatherWarningBatchNotLoggedIn();
        }

        using var notificationRegistration = new WindowsAppNotificationRegistration();
        await scope.ServiceProvider.GetRequiredService<NotifyWeatherWarningsUseCase>().ExecuteAsync(period);
        return new WeatherWarningBatchCompleted();
    }

    private static ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();

        services.AddSharedInfrastructure();

        // 期間指定の取得はキャッシュを読まないため、キャッシュを挟まずAPIClientを直接使う
        services.AddTransient<IGoogleCalendarRawEventListApi>(provider => provider.GetRequiredService<GoogleCalendarEventApiClient>());
        services.AddTransient<IScheduleWarningSourceQueryRepository, GoogleCalendarScheduleWarningSourceAdapter>();
        services.AddTransient<IWeatherWarningNotifier, WindowsAppNotificationWeatherWarningNotifier>();
        services.AddTransient<IsLoggedInUseCase>();
        services.AddTransient<NotifyWeatherWarningsUseCase>();

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }
}

// 最後まで進んだ。警告する予定が無かった場合も含む
public sealed record WeatherWarningBatchCompleted;

// 未ログインのため、予定を取得せずに終えた
public sealed record WeatherWarningBatchNotLoggedIn;

public union WeatherWarningBatchResult(WeatherWarningBatchCompleted, WeatherWarningBatchNotLoggedIn);
