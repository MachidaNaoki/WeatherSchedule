using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Composition;

public static class LocalInfrastructureServiceCollectionExtensions
{
    // ローカル版の画面とバッチの両方が使うものを、どの版でも使うものと合わせて登録する
    // 片方しか使わないものは、それぞれのコンポジションルートで登録する
    public static IServiceCollection AddLocalInfrastructure(this IServiceCollection services, ILoggerFactory loggerFactory)
    {
        services.AddSharedInfrastructure(loggerFactory);

        services.AddDbContext<LocalWeatherScheduleDbContext>(options => options.UseSqlite(LocalWeatherScheduleDbContextFactory.DefaultConnectionString));
        services.AddScoped<ISharedDbContext>(provider => provider.GetRequiredService<LocalWeatherScheduleDbContext>());
        services.AddScoped<ILocalDbContext>(provider => provider.GetRequiredService<LocalWeatherScheduleDbContext>());

        return services;
    }
}
