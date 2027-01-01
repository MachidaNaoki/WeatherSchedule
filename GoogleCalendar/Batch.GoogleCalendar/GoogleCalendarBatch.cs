using Application;
using Composition;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Batch;

// GoogleCalendar版の天気警告バッチの組み立てと実行
public static class GoogleCalendarBatch
{
    // 1と2は、共通のBatchRunnerが使う
    private enum ExitCode
    {
        Succeeded = 0,
        NotLoggedIn = 3,
    }

    public static async Task<int> RunAsync(ScheduleRetrievalPeriod period, ILoggerFactory loggerFactory)
    {
        await using var serviceProvider = BuildServiceProvider(loggerFactory);
        await using var scope = serviceProvider.CreateAsyncScope();

        WeatherScheduleDbContextFactory.EnsureDefaultDbDirectory();
        await scope.ServiceProvider.GetRequiredService<WeatherScheduleDbContext>().Database.MigrateAsync();

        using var notificationRegistration = new WindowsAppNotificationRegistration();
        var batch = new LoginRequiredWeatherWarningBatch(
            scope.ServiceProvider.GetRequiredService<ICheckLoginStatusUseCase>(),
            new WeatherWarningBatch(
                scope.ServiceProvider.GetRequiredService<IGetWeatherWarningTargetsUseCase>(),
                scope.ServiceProvider.GetRequiredService<INotifyWeatherWarningsUseCase>(),
                Console.Out),
            Console.Out,
            Console.Error);
        var exitCode = (await batch.ExecuteAsync(period)) switch
        {
            WeatherWarningBatchCompleted => ExitCode.Succeeded,
            WeatherWarningBatchNotLoggedIn => ExitCode.NotLoggedIn,
        };
        return (int)exitCode;
    }

    private static ServiceProvider BuildServiceProvider(ILoggerFactory loggerFactory)
    {
        var services = new ServiceCollection();

        services.AddGoogleCalendarInfrastructure(loggerFactory);

        services.AddTransient<IGoogleCalendarRawEventListApi>(provider => provider.GetRequiredService<GoogleCalendarEventApiClient>());
        services.AddTransient<IScheduleWarningSourceQueryRepository, GoogleCalendarScheduleWarningSourceAdapter>();
        services.AddTransient<IWeatherWarningTargetQueryService, WeatherWarningTargetQueryService>();
        services.AddTransient<IWeatherWarningNotifier, WindowsAppNotificationWeatherWarningNotifier>();
        services.AddLoggedUseCase<ICheckLoginStatusUseCase, CheckLoginStatusUseCase, LoggingCheckLoginStatusUseCase>();
        services.AddLoggedUseCase<IGetWeatherWarningTargetsUseCase, GetWeatherWarningTargetsUseCase, LoggingGetWeatherWarningTargetsUseCase>();
        services.AddLoggedUseCase<INotifyWeatherWarningsUseCase, NotifyWeatherWarningsUseCase, LoggingNotifyWeatherWarningsUseCase>();

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }
}
