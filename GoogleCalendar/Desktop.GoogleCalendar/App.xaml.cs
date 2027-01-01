using System.Net.Http;
using System.Windows;
using System.Windows.Threading;
using Application;
using Composition;
using Domain;
using Google;
using Google.Apis.Auth.OAuth2.Responses;
using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Presentation;
using Wpf;
using Wpf.Views;

namespace Desktop;

public partial class App : System.Windows.Application
{
    private readonly ILoggerFactory loggerFactory = DeveloperLoggerFactory.Create(
        DeveloperLoggerFactory.GetLogDirectory(WeatherScheduleDbContextFactory.DefaultDbPath), "WeatherSchedule");
    private ServiceProvider? serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        loggerFactory.CreateLogger<App>().LogInformation("アプリを開始しました");

        serviceProvider = BuildServiceProvider(loggerFactory);

        if (!InitializeDatabase(serviceProvider.GetRequiredService<IDbContextFactory<WeatherScheduleDbContext>>()))
        {
            return;
        }

        var checkLoginStatusUseCase = serviceProvider.GetRequiredService<ICheckLoginStatusUseCase>();
        var loginStatus = await checkLoginStatusUseCase.ExecuteAsync(CancellationToken.None);
        switch (loginStatus)
        {
            case LoggedIn:
                break;
            case NotLoggedIn:
                if (!ShowLoginWaitingWindow(serviceProvider.GetRequiredService<ILoginUseCase>()))
                {
                    Shutdown();
                    return;
                }
                break;
        }

        await ShowCalendarWindowAsync();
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

        // 認証切れは再ログインが必要なため、アプリを終了する(再起動後に起動時のログインへ進む)。
        // ShutdownModeがOnExplicitShutdownのため、起動時にカレンダー画面を開けなかった場合など、
        // 開いている画面が1つも無いまま残るとプロセスだけが残り続ける。その場合もアプリを終了する。
        if (e.Exception is TokenResponseException || Windows.Count == 0)
        {
            Shutdown();
        }
    }

    private static string UnexpectedErrorMessage(Exception exception) => exception switch
    {
        HttpRequestException or GoogleApiException => "外部サービスに接続できませんでした。インターネット接続を確認し、しばらく経ってから再度お試しください。",
        SqliteException or DbUpdateException => "データの保存または読み込みに失敗しました。操作が保存されていない可能性があります。繰り返し発生する場合は、データベースファイルが壊れている可能性があります。",
        TokenResponseException => "Googleアカウントの認証が切れました。アプリを再起動し、再度ログインしてください。",
        _ => "予期しないエラーが発生しました。",
    };

    private bool InitializeDatabase(IDbContextFactory<WeatherScheduleDbContext> dbContextFactory)
    {
        try
        {
            WeatherScheduleDbContextFactory.EnsureDefaultDbDirectory();
            using var migrationContext = dbContextFactory.CreateDbContext();
            migrationContext.Database.Migrate();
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

    private static bool ShowLoginWaitingWindow(ILoginUseCase loginUseCase)
    {
        MessageBox.Show("アプリの利用にはGoogleアカウントへのログインが必要です。", "確認", MessageBoxButton.OK, MessageBoxImage.Information);

        var loginWaitingViewModel = new LoginWaitingViewModel(loginUseCase);
        var loggedIn = false;
        loginWaitingViewModel.LoginSucceeded += (_, _) => loggedIn = true;

        var loginWaitingWindow = new LoginWaitingWindow(loginWaitingViewModel);
        loginWaitingWindow.ShowDialog();

        return loggedIn;
    }

    private static ServiceProvider BuildServiceProvider(ILoggerFactory loggerFactory)
    {
        var services = new ServiceCollection();

        services.AddGoogleCalendarInfrastructure(loggerFactory);
        services.AddSingleton(typeof(IScopeFactory<>), typeof(ServiceProviderScopeFactory<>));

        services.AddTransient<ILocationMasterRepository, EfCoreLocationMasterRepository>();
        services.AddTransient<ILocationMasterQueryRepository, EfCoreLocationMasterQueryRepository>();
        services.AddTransient<IScheduleLocationQueryRepository, EfCoreScheduleLocationQueryRepository>();
        services.AddTransient<IGoogleCalendarRawEventListApi>(provider => provider.GetRequiredService<GoogleCalendarEventApiClient>());
        services.AddTransient<IGoogleCalendarRawEventGetApi>(provider => provider.GetRequiredService<GoogleCalendarEventApiClient>());
        services.AddTransient<IGoogleCalendarRawEventWriteApi>(provider => provider.GetRequiredService<GoogleCalendarEventApiClient>());
        // 読み込んだ予定の状態を覚えて更新時に使うため、UseCaseの実行1回(Scope)につき1つにする
        services.AddScoped<GoogleCalendarEventAdapter>();
        services.AddTransient<IScheduleListQueryRepository>(provider => provider.GetRequiredService<GoogleCalendarEventAdapter>());
        services.AddTransient<ILocationGroupedScheduleQueryService, LocationGroupedScheduleQueryService>();
        services.AddTransient<IScheduleDetailQueryRepository>(provider => provider.GetRequiredService<GoogleCalendarEventAdapter>());
        services.AddTransient<IScheduleRepository>(provider => provider.GetRequiredService<GoogleCalendarEventAdapter>());
        services.AddTransient<IRegisteredLocationCoordinateQueryRepository, EfCoreRegisteredLocationCoordinateQueryRepository>();
        services.AddTransient<ISingleCoordinateWeatherQueryRepository>(sp => sp.GetRequiredService<OpenMeteoWeatherAdapter>());

        services.AddLoggedUseCase<ICheckLoginStatusUseCase, CheckLoginStatusUseCase, LoggingCheckLoginStatusUseCase>();
        services.AddLoggedUseCase<ILoginUseCase, LoginUseCase, LoggingLoginUseCase>();
        services.AddLoggedUseCase<ILogoutUseCase, LogoutUseCase, LoggingLogoutUseCase>();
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

    private async Task ShowCalendarWindowAsync()
    {
        var calendarWindowFactory = serviceProvider!.GetRequiredService<CalendarWindowFactory>();
        var logoutUseCaseScopeFactory = serviceProvider!.GetRequiredService<IScopeFactory<ILogoutUseCase>>();
        var calendarWindow = await calendarWindowFactory.CreateAsync([new LogoutMenuItem(new LogoutViewModel(logoutUseCaseScopeFactory))]);
        MainWindow = calendarWindow;
        calendarWindow.Closed += (_, _) => Shutdown();
        calendarWindow.Show();
    }
}
