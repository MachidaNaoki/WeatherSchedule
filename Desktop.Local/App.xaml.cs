using System.Net.Http;
using System.Windows;
using System.Windows.Threading;
using Application;
using Composition;
using Domain;
using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Presentation;
using Wpf;

namespace Desktop;

public partial class App : System.Windows.Application
{
    private readonly ILoggerFactory loggerFactory = DeveloperLoggerFactory.Create(
        DeveloperLoggerFactory.GetLogDirectory(LocalWeatherScheduleDbContextFactory.DefaultDbPath), "WeatherSchedule");

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        loggerFactory.CreateLogger<App>().LogInformation("アプリを開始しました");

        var serviceProvider = BuildServiceProvider(loggerFactory);

        if (!InitializeDatabase(serviceProvider))
        {
            return;
        }

        await ShowCalendarWindowAsync(serviceProvider.GetRequiredService<CalendarWindowFactory>());
    }

    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
        loggerFactory.CreateLogger<App>().LogInformation("アプリを終了しました");
        loggerFactory.Dispose();
    }

    // 画面を開く際の初期ロード等で誰もcatchしなかった例外をここで一括して受け止め、
    // 例外の区分に応じた固定の文言をメッセージボックスで通知する。例外は画面生成(ShowDialog/Show)より前に発生するため、その画面は開かれない。
    // 例外メッセージはユーザーに見せない(英語や内部情報を含むため)。原因を後から調べられるよう、例外の内容は開発者用のログに残す。
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        loggerFactory.CreateLogger<App>().LogError(e.Exception, "想定外の例外が起きました");
        MessageBox.Show(UnexpectedErrorMessage(e.Exception), "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;

        // ShutdownModeがOnExplicitShutdownのため、起動時にカレンダー画面を開けなかった場合など、
        // 開いている画面が1つも無いまま残るとプロセスだけが残り続ける。その場合はアプリを終了する。
        if (Windows.Count == 0)
        {
            Shutdown();
        }
    }

    private static string UnexpectedErrorMessage(Exception exception) => exception switch
    {
        HttpRequestException => "外部サービスに接続できませんでした。インターネット接続を確認し、しばらく経ってから再度お試しください。",
        SqliteException or DbUpdateException => "データの保存または読み込みに失敗しました。操作が保存されていない可能性があります。繰り返し発生する場合は、データベースファイルが壊れている可能性があります。",
        _ => "予期しないエラーが発生しました。",
    };

    private bool InitializeDatabase(ServiceProvider serviceProvider)
    {
        try
        {
            LocalWeatherScheduleDbContextFactory.EnsureDefaultDbDirectory();
            using var scope = serviceProvider.CreateScope();
            scope.ServiceProvider.GetRequiredService<LocalWeatherScheduleDbContext>().Database.Migrate();
            return true;
        }
        catch (Exception exception)
        {
            loggerFactory.CreateLogger<App>().LogError(exception, "データベースの初期化に失敗しました");
            MessageBox.Show("データベースの初期化に失敗しました。アプリケーションを終了します。", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return false;
        }
    }

    private static ServiceProvider BuildServiceProvider(ILoggerFactory loggerFactory)
    {
        var services = new ServiceCollection();

        services.AddLocalInfrastructure(loggerFactory);
        services.AddSingleton(typeof(IScopeFactory<>), typeof(ServiceProviderScopeFactory<>));

        services.AddTransient<ILocationMasterRepository, EfCoreLocationMasterRepository>();
        services.AddTransient<ILocationMasterQueryRepository, EfCoreLocationMasterQueryRepository>();
        services.AddTransient<IScheduleLocationQueryRepository, EfCoreScheduleLocationQueryRepository>();
        services.AddTransient<IScheduleRepository, EfCoreScheduleRepository>();
        services.AddTransient<ILocationGroupedScheduleQueryService, EfCoreLocationGroupedScheduleQueryService>();
        services.AddTransient<IScheduleDetailQueryRepository, EfCoreScheduleDetailQueryRepository>();
        services.AddTransient<IRegisteredLocationCoordinateQueryRepository, EfCoreRegisteredLocationCoordinateQueryRepository>();
        services.AddTransient<ISingleCoordinateWeatherQueryRepository>(provider => provider.GetRequiredService<OpenMeteoWeatherAdapter>());

        services.AddLoggedUseCase<ISearchLocationMastersUseCase, SearchLocationMastersUseCase, LoggingSearchLocationMastersUseCase>();
        services.AddLoggedUseCase<IDeleteLocationMasterUseCase, DeleteLocationMasterUseCase, LoggingDeleteLocationMasterUseCase>();
        services.AddTransient<LocationMasterRegistrationService>();
        services.AddLoggedUseCase<IRegisterLocationMasterUseCase, RegisterLocationMasterUseCase, LoggingRegisterLocationMasterUseCase>();
        services.AddLoggedUseCase<IUpdateLocationMasterUseCase, UpdateLocationMasterUseCase, LoggingUpdateLocationMasterUseCase>();
        services.AddLoggedUseCase<IGetScheduleLocationsUseCase, GetScheduleLocationsUseCase, LoggingGetScheduleLocationsUseCase>();
        services.AddLoggedUseCase<IRegisterScheduleUseCase, RegisterScheduleUseCase, LoggingRegisterScheduleUseCase>();
        services.AddLoggedUseCase<IUpdateScheduleUseCase, UpdateScheduleUseCase, LoggingUpdateScheduleUseCase>();
        services.AddLoggedUseCase<IDeleteScheduleUseCase, DeleteScheduleUseCase, LoggingDeleteScheduleUseCase>();
        services.AddLoggedUseCase<IGetSchedulesGroupedByLocationUseCase, GetSchedulesGroupedByLocationUseCase, LoggingGetSchedulesGroupedByLocationUseCase>();
        services.AddLoggedUseCase<IGetScheduleUseCase, GetScheduleUseCase, LoggingGetScheduleUseCase>();
        services.AddLoggedUseCase<IGetLocationWeatherUseCase, GetLocationWeatherUseCase, LoggingGetLocationWeatherUseCase>();

        services.AddTransient<LocationMasterListWindowFactory>();
        services.AddTransient<LocationMasterRegistrationWindowFactory>();
        services.AddTransient<ScheduleRegistrationWindowFactory>();
        services.AddTransient<CalendarWindowFactory>();

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    private async Task ShowCalendarWindowAsync(CalendarWindowFactory calendarWindowFactory)
    {
        var calendarWindow = await calendarWindowFactory.CreateAsync([]);
        MainWindow = calendarWindow;
        calendarWindow.Closed += (_, _) => Shutdown();
        calendarWindow.Show();
    }
}
