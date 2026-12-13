using System.Net.Http;
using System.Windows;
using System.Windows.Threading;
using Application;
using Domain;
using Google;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Util.Store;
using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Presentation;
using Wpf.Views;

namespace Wpf;

public partial class App : System.Windows.Application
{
    private const string OpenMeteoForecastBaseUri = "https://api.open-meteo.com/";
    private const string OpenMeteoArchiveBaseUri = "https://archive-api.open-meteo.com/";

    private ServiceProvider? serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var connectionString = $"DataSource={WeatherScheduleDbContextFactory.DefaultDbPath}";
        var dbContextOptions = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
            .UseSqlite(connectionString)
            .Options;

        if (!InitializeDatabase(dbContextOptions))
        {
            return;
        }

        var tokenDataStore = new EfCoreDataStore(new StartupDbContextFactory(dbContextOptions));

        var authenticator = CreateAuthenticator(tokenDataStore);
        var isLoggedInUseCase = new IsLoggedInUseCase(authenticator);
        var loginUseCase = new LoginUseCase(authenticator);

        if (!await isLoggedInUseCase.ExecuteAsync(CancellationToken.None) && !ShowLoginWaitingWindow(loginUseCase))
        {
            Shutdown();
            return;
        }

        var session = new GoogleAuthenticatedSession(
            GoogleAccountAuthenticator.DefaultCredentialsPath,
            tokenDataStore);

        serviceProvider = BuildServiceProvider(connectionString, session, authenticator);

        await ShowCalendarWindowAsync();
    }

    // 画面を開く際の初期ロード等で誰もcatchしなかった例外をここで一括して受け止め、
    // 例外の区分に応じた固定の文言をメッセージボックスで通知する。例外は画面生成(ShowDialog/Show)より前に発生するため、その画面は開かれない。
    // 例外メッセージはユーザーに見せない(英語や内部情報を含むため)。ログは将来の計画として、今は記録せず捨てる。
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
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

    private bool InitializeDatabase(DbContextOptions<WeatherScheduleDbContext> dbContextOptions)
    {
        try
        {
            WeatherScheduleDbContextFactory.EnsureDefaultDbDirectory();
            using var migrationContext = new WeatherScheduleDbContext(dbContextOptions, TimeProvider.System);
            migrationContext.Database.Migrate();
            return true;
        }
        catch (Exception)
        {
            MessageBox.Show("データベースの初期化に失敗しました。アプリケーションを終了します。", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return false;
        }
    }

    private static IGoogleAccountAuthenticator CreateAuthenticator(IDataStore tokenDataStore)
    {
        var httpClient = new HttpClient { BaseAddress = new Uri("https://oauth2.googleapis.com/") };
        return new GoogleAccountAuthenticator(
            httpClient,
            GoogleAccountAuthenticator.DefaultCredentialsPath,
            tokenDataStore);
    }

    private static bool ShowLoginWaitingWindow(LoginUseCase loginUseCase)
    {
        MessageBox.Show("アプリの利用にはGoogleアカウントへのログインが必要です。", "確認", MessageBoxButton.OK, MessageBoxImage.Information);

        var loginWaitingViewModel = new LoginWaitingViewModel(loginUseCase);
        var loggedIn = false;
        loginWaitingViewModel.LoginSucceeded += (_, _) => loggedIn = true;

        var loginWaitingWindow = new LoginWaitingWindow(loginWaitingViewModel);
        loginWaitingWindow.ShowDialog();

        return loggedIn;
    }

    private static ServiceProvider BuildServiceProvider(
        string connectionString,
        GoogleAuthenticatedSession session,
        IGoogleAccountAuthenticator authenticator)
    {
        var services = new ServiceCollection();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(session);
        services.AddSingleton(authenticator);
        services.AddSingleton(typeof(IScopeFactory<>), typeof(ServiceProviderScopeFactory<>));
        services.AddDbContext<WeatherScheduleDbContext>(options => options.UseSqlite(connectionString));

        services.AddTransient<ILocationMasterRepository, EfCoreLocationMasterRepository>();
        services.AddTransient<ILocationMasterQueryRepository, EfCoreLocationMasterQueryRepository>();
        services.AddTransient<IScheduleLocationQueryRepository, EfCoreScheduleLocationQueryRepository>();
        services.AddTransient<GoogleCalendarEventApiClient>(provider =>
            new GoogleCalendarEventApiClient(provider.GetRequiredService<GoogleAuthenticatedSession>()));
        services.AddTransient<CachingGoogleCalendarEventApiClient>(provider =>
            new CachingGoogleCalendarEventApiClient(
                provider.GetRequiredService<GoogleCalendarEventApiClient>(),
                provider.GetRequiredService<WeatherScheduleDbContext>(),
                provider.GetRequiredService<TimeProvider>()));
        services.AddTransient<IGoogleCalendarRawEventListApi>(provider => provider.GetRequiredService<CachingGoogleCalendarEventApiClient>());
        services.AddTransient<IGoogleCalendarRawEventGetApi>(provider => provider.GetRequiredService<CachingGoogleCalendarEventApiClient>());
        services.AddTransient<IGoogleCalendarRawEventWriteApi>(provider => provider.GetRequiredService<CachingGoogleCalendarEventApiClient>());
        services.AddTransient<GoogleCalendarEventAdapter>();
        services.AddTransient<IScheduleListQueryRepository>(provider => provider.GetRequiredService<GoogleCalendarEventAdapter>());
        services.AddTransient<IScheduleDetailQueryRepository>(provider => provider.GetRequiredService<GoogleCalendarEventAdapter>());
        services.AddTransient<IScheduleRepository>(provider => provider.GetRequiredService<GoogleCalendarEventAdapter>());
        services.AddTransient<EfCoreRegisteredLocationCoordinatesQueryRepository>();
        services.AddTransient<IRegisteredLocationCoordinatesQueryRepository>(provider => provider.GetRequiredService<EfCoreRegisteredLocationCoordinatesQueryRepository>());
        services.AddTransient<IRegisteredLocationCoordinateQueryRepository>(provider => provider.GetRequiredService<EfCoreRegisteredLocationCoordinatesQueryRepository>());
        services.AddKeyedSingleton<HttpClient>(nameof(OpenMeteoForecastBaseUri), (_, _) =>
            new HttpClient { BaseAddress = new Uri(OpenMeteoForecastBaseUri) });
        services.AddKeyedSingleton<HttpClient>(nameof(OpenMeteoArchiveBaseUri), (_, _) =>
            new HttpClient { BaseAddress = new Uri(OpenMeteoArchiveBaseUri) });
        services.AddSingleton<OpenMeteoWeatherApiClient>(provider =>
            new OpenMeteoWeatherApiClient(
                provider.GetRequiredKeyedService<HttpClient>(nameof(OpenMeteoForecastBaseUri)),
                provider.GetRequiredKeyedService<HttpClient>(nameof(OpenMeteoArchiveBaseUri))));
        services.AddTransient<CachingOpenMeteoWeatherApiClient>(provider =>
            new CachingOpenMeteoWeatherApiClient(
                provider.GetRequiredService<OpenMeteoWeatherApiClient>(),
                provider.GetRequiredService<WeatherScheduleDbContext>(),
                provider.GetRequiredService<TimeProvider>()));
        services.AddTransient<IOpenMeteoForecastWeatherApi>(provider => provider.GetRequiredService<CachingOpenMeteoWeatherApiClient>());
        services.AddTransient<IOpenMeteoArchiveWeatherApi>(provider => provider.GetRequiredService<CachingOpenMeteoWeatherApiClient>());
        services.AddTransient<OpenMeteoWeatherAdapter>();
        services.AddTransient<IWeatherQueryRepository>(sp => sp.GetRequiredService<OpenMeteoWeatherAdapter>());
        services.AddTransient<ISingleCoordinateWeatherQueryRepository>(sp => sp.GetRequiredService<OpenMeteoWeatherAdapter>());

        services.AddTransient<LogoutUseCase>();
        services.AddTransient<SearchLocationMastersUseCase>();
        services.AddTransient<DeleteLocationMasterUseCase>();
        services.AddTransient<LocationMasterRegistrationService>();
        services.AddTransient<RegisterLocationMasterUseCase>();
        services.AddTransient<UpdateLocationMasterUseCase>();
        services.AddTransient<GetScheduleLocationsUseCase>();
        services.AddTransient<RegisterScheduleUseCase>();
        services.AddTransient<UpdateScheduleUseCase>();
        services.AddTransient<DeleteScheduleUseCase>();
        services.AddTransient<GetSchedulesGroupedByLocationUseCase>();
        services.AddTransient<GetScheduleUseCase>();
        services.AddTransient<GetLocationWeatherUseCase>();

        services.AddTransient<LocationMasterListWindowFactory>();
        services.AddTransient<LocationMasterRegistrationWindowFactory>();
        services.AddTransient<ScheduleRegistrationWindowFactory>();
        services.AddTransient<CalendarWindowFactory>();

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    private async Task ShowCalendarWindowAsync()
    {
        var calendarWindowFactory = serviceProvider!.GetRequiredService<CalendarWindowFactory>();
        var calendarWindow = await calendarWindowFactory.CreateAsync();
        MainWindow = calendarWindow;
        calendarWindow.Closed += (_, _) => Shutdown();
        calendarWindow.Show();
    }

    private sealed class StartupDbContextFactory(DbContextOptions<WeatherScheduleDbContext> options) : IDbContextFactory<WeatherScheduleDbContext>
    {
        public WeatherScheduleDbContext CreateDbContext() => new(options, TimeProvider.System);
    }
}
