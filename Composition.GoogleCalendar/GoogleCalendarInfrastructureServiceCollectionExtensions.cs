using System.Runtime.Versioning;
using Application;
using Google.Apis.Util.Store;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Composition;

[SupportedOSPlatform("windows")]
public static class GoogleCalendarInfrastructureServiceCollectionExtensions
{
    private const string GoogleOAuthBaseUri = "https://oauth2.googleapis.com/";

    // GoogleCalendar版の画面とバッチの両方が使うものを、どの版でも使うものと合わせて登録する
    // 片方しか使わないものは、それぞれのコンポジションルートで登録する
    public static IServiceCollection AddGoogleCalendarInfrastructure(this IServiceCollection services, ILoggerFactory loggerFactory)
    {
        services.AddSharedInfrastructure(loggerFactory);

        var connectionString = WeatherScheduleDbContextFactory.DefaultConnectionString;
        services.AddDbContextFactory<WeatherScheduleDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<ISharedDbContext>(provider => provider.GetRequiredService<WeatherScheduleDbContext>());
        // EfCoreDataStoreはシングルトンでScopeの外から使われるため、DbContextをIDbContextFactoryで受け取る
        services.AddDbContextFactory<GoogleCalendarDbContext>(options => options.UseSqlite(connectionString));

        services.AddTransient<IRegisteredLocationCoordinatesQueryRepository, EfCoreRegisteredLocationCoordinatesQueryRepository>();

        AddGoogleAuthentication(services);

        services.AddTransient<GoogleCalendarEventApiClient>(provider =>
            new GoogleCalendarEventApiClient(provider.GetRequiredService<GoogleAuthenticatedSession>()));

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
}
