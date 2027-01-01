using System.Diagnostics;
using Application;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Batch;

// 天気警告バッチの組み立てと実行
// 想定外の例外は一番外側のRunToExitCodeAsyncだけで受け止める
public static class BatchRunner
{
    private enum ExitCode
    {
        Succeeded = 0,
        // 1は一般的な失敗を表す値として使われることが多いため、想定外のエラーに使い、想定内の失敗には使わない
        UnexpectedError = 1,
        InvalidArguments = 2,
        NotLoggedIn = 3,
    }

    public static async Task<int> RunAsync(IReadOnlyList<string> args)
    {
        using var loggerFactory = DeveloperLoggerFactory.Create(DeveloperLoggerFactory.DefaultLogDirectory, "WeatherSchedule.Batch");
        var logger = loggerFactory.CreateLogger(typeof(BatchRunner));

        logger.LogInformation("バッチを開始しました");
        var exitCode = (int)await RunToExitCodeAsync(args, loggerFactory, logger);
        logger.LogInformation("バッチを終了しました(終了コード: {ExitCode})", exitCode);
        return exitCode;
    }

    private static async Task<ExitCode> RunToExitCodeAsync(IReadOnlyList<string> args, ILoggerFactory loggerFactory, ILogger logger)
    {
        try
        {
            ScheduleRetrievalPeriod? period = null;
            switch (BatchArgumentsParser.Parse(args))
            {
                case ScheduleRetrievalPeriod parsed:
                    period = parsed;
                    break;
                case InvalidBatchArguments:
                    Console.Error.WriteLine("引数が正しくありません。開始日と最終日をyyyy-MM-ddの形式で指定してください");
                    Console.Error.WriteLine("使い方: WeatherSchedule.Batch.exe 開始日 最終日");
                    return ExitCode.InvalidArguments;
            }
            period = period ?? throw new UnreachableException();

            switch (await RunBatchAsync(period, loggerFactory))
            {
                case WeatherWarningBatchCompleted:
                    return ExitCode.Succeeded;
                case WeatherWarningBatchNotLoggedIn:
                    return ExitCode.NotLoggedIn;
            }
            throw new UnreachableException();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "想定外の例外が起きました");
            Console.Error.WriteLine(BatchOutputFormatter.FormatUnexpectedError(exception));
            return ExitCode.UnexpectedError;
        }
    }

    private static async Task<WeatherWarningBatchResult> RunBatchAsync(ScheduleRetrievalPeriod period, ILoggerFactory loggerFactory)
    {
        await using var serviceProvider = BuildServiceProvider(loggerFactory);
        await using var scope = serviceProvider.CreateAsyncScope();

        WeatherScheduleDbContextFactory.EnsureDefaultDbDirectory();
        await scope.ServiceProvider.GetRequiredService<WeatherScheduleDbContext>().Database.MigrateAsync();

        using var notificationRegistration = new WindowsAppNotificationRegistration();
        var batch = new WeatherWarningBatch(
            scope.ServiceProvider.GetRequiredService<ICheckLoginStatusUseCase>(),
            scope.ServiceProvider.GetRequiredService<IGetWeatherWarningTargetsUseCase>(),
            scope.ServiceProvider.GetRequiredService<INotifyWeatherWarningsUseCase>(),
            Console.Out,
            Console.Error);
        return await batch.ExecuteAsync(period);
    }

    private static ServiceProvider BuildServiceProvider(ILoggerFactory loggerFactory)
    {
        var services = new ServiceCollection();

        services.AddSharedInfrastructure(loggerFactory);

        // 期間指定の取得はキャッシュを読まないため、キャッシュを挟まずAPIClientを直接使う
        services.AddTransient<IGoogleCalendarRawEventListApi>(provider => provider.GetRequiredService<GoogleCalendarEventApiClient>());
        services.AddTransient<IScheduleWarningSourceQueryRepository, GoogleCalendarScheduleWarningSourceAdapter>();
        services.AddTransient<IWeatherWarningNotifier, WindowsAppNotificationWeatherWarningNotifier>();
        services.AddLoggedUseCase<ICheckLoginStatusUseCase, CheckLoginStatusUseCase, LoggingCheckLoginStatusUseCase>();
        services.AddLoggedUseCase<IGetWeatherWarningTargetsUseCase, GetWeatherWarningTargetsUseCase, LoggingGetWeatherWarningTargetsUseCase>();
        services.AddLoggedUseCase<INotifyWeatherWarningsUseCase, NotifyWeatherWarningsUseCase, LoggingNotifyWeatherWarningsUseCase>();

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }
}
