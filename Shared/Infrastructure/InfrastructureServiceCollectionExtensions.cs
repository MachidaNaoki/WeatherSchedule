using Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    private const string OpenMeteoForecastBaseUri = "https://api.open-meteo.com/";
    private const string OpenMeteoArchiveBaseUri = "https://archive-api.open-meteo.com/";

    // どの版でも、画面とバッチの両方のコンテナが使うものだけを登録する。片方しか使わないものは、それぞれのコンポジションルートで登録する
    // ISharedDbContextの実装は版によって違うため、版ごとの登録に任せる
    // どのUseCaseを使うかは使う側が決めるため、UseCaseはここでは登録しない
    public static IServiceCollection AddSharedInfrastructure(this IServiceCollection services, ILoggerFactory loggerFactory)
    {
        services.AddSingleton(loggerFactory);
        services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
        services.AddSingleton(TimeProvider.System);

        AddOpenMeteo(services);

        return services;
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
                provider.GetRequiredService<ISharedDbContext>(),
                provider.GetRequiredService<TimeProvider>()));
        services.AddTransient<IOpenMeteoForecastWeatherApi>(provider => provider.GetRequiredService<CachingOpenMeteoWeatherApiClient>());
        services.AddTransient<IOpenMeteoArchiveWeatherApi>(provider => provider.GetRequiredService<CachingOpenMeteoWeatherApiClient>());
        services.AddTransient<OpenMeteoWeatherAdapter>();
        services.AddTransient<IWeatherQueryRepository>(provider => provider.GetRequiredService<OpenMeteoWeatherAdapter>());
    }
}
