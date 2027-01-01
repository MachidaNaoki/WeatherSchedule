using System.Runtime.Versioning;
using Application;
using Google.Apis.Util.Store;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

[SupportedOSPlatform("windows")]
public static class InfrastructureServiceCollectionExtensions
{
    private const string GoogleOAuthBaseUri = "https://oauth2.googleapis.com/";
    private const string OpenMeteoForecastBaseUri = "https://api.open-meteo.com/";
    private const string OpenMeteoArchiveBaseUri = "https://archive-api.open-meteo.com/";

    // 画面(Wpf)とバッチの両方のコンテナが使うものだけを登録する。片方しか使わないものは、それぞれのコンポジションルートで登録する
    // どのUseCaseを使うかは使う側が決めるため、UseCaseはここでは登録しない
    public static IServiceCollection AddSharedInfrastructure(this IServiceCollection services, ILoggerFactory loggerFactory)
    {
        services.AddSingleton(loggerFactory);
        services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
        services.AddSingleton(TimeProvider.System);

        // Repository等が受け取るScopedのDbContextと、EfCoreDataStoreが受け取るIDbContextFactoryの両方が登録される
        services.AddDbContextFactory<WeatherScheduleDbContext>(options =>
            options.UseSqlite(WeatherScheduleDbContextFactory.DefaultConnectionString));

        AddGoogleAuthentication(services);
        AddOpenMeteo(services);

        services.AddTransient<GoogleCalendarEventApiClient>(provider =>
            new GoogleCalendarEventApiClient(provider.GetRequiredService<GoogleAuthenticatedSession>()));
        services.AddTransient<EfCoreRegisteredLocationCoordinatesQueryRepository>();
        services.AddTransient<IRegisteredLocationCoordinatesQueryRepository>(provider => provider.GetRequiredService<EfCoreRegisteredLocationCoordinatesQueryRepository>());

        return services;
    }

    private static void AddGoogleAuthentication(IServiceCollection services)
    {
        services.AddSingleton<IDataStore, EfCoreDataStore>();
        services.AddKeyedSingleton<HttpClient>(nameof(GoogleOAuthBaseUri), (_, _) =>
            new HttpClient { BaseAddress = new Uri(GoogleOAuthBaseUri) });
        services.AddSingleton<IGoogleAccountAuthenticator>(provider =>
            new GoogleAccountAuthenticator(
                provider.GetRequiredKeyedService<HttpClient>(nameof(GoogleOAuthBaseUri)),
                GoogleAccountAuthenticator.DefaultCredentialsPath,
                provider.GetRequiredService<IDataStore>()));
        services.AddSingleton<GoogleAuthenticatedSession>(provider =>
            new GoogleAuthenticatedSession(
                GoogleAccountAuthenticator.DefaultCredentialsPath,
                provider.GetRequiredService<IDataStore>()));
    }

    private static void AddOpenMeteo(IServiceCollection services)
    {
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
        services.AddTransient<IWeatherQueryRepository>(provider => provider.GetRequiredService<OpenMeteoWeatherAdapter>());
    }
}
