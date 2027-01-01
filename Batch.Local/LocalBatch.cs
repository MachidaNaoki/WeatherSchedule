using Application;
using Composition;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Batch;

// ローカル版の天気警告バッチの組み立てと実行
public static class LocalBatch
{
    public static async Task<int> RunAsync(ScheduleRetrievalPeriod period, ILoggerFactory loggerFactory)
    {
        await using var serviceProvider = BuildServiceProvider(loggerFactory);
        await using var scope = serviceProvider.CreateAsyncScope();

        LocalWeatherScheduleDbContextFactory.EnsureDefaultDbDirectory();
        await scope.ServiceProvider.GetRequiredService<LocalWeatherScheduleDbContext>().Database.MigrateAsync();

        using var notificationRegistration = new WindowsAppNotificationRegistration();
        var batch = new WeatherWarningBatch(
            scope.ServiceProvider.GetRequiredService<IGetWeatherWarningTargetsUseCase>(),
            scope.ServiceProvider.GetRequiredService<INotifyWeatherWarningsUseCase>(),
            Console.Out);
        await batch.ExecuteAsync(period);

        // ログインが無く、版ごとの想定内の失敗も無いため、最後まで進めば必ず正常終了になる
        return 0;
    }

    private static ServiceProvider BuildServiceProvider(ILoggerFactory loggerFactory)
    {
        var services = new ServiceCollection();

        services.AddLocalInfrastructure(loggerFactory);

        services.AddTransient<IWeatherWarningTargetQueryService, EfCoreWeatherWarningTargetQueryService>();
        services.AddTransient<IWeatherWarningNotifier, WindowsAppNotificationWeatherWarningNotifier>();
        services.AddLoggedUseCase<IGetWeatherWarningTargetsUseCase, GetWeatherWarningTargetsUseCase, LoggingGetWeatherWarningTargetsUseCase>();
        services.AddLoggedUseCase<INotifyWeatherWarningsUseCase, NotifyWeatherWarningsUseCase, LoggingNotifyWeatherWarningsUseCase>();

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }
}
