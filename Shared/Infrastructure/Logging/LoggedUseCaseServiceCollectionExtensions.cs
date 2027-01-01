using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class LoggedUseCaseServiceCollectionExtensions
{
    // UseCaseを、記録用のDecoratorを挟んでIFに登録する。標準のDIコンテナにはDecoratorを登録する機能が無いため、ここで組み立てる
    public static IServiceCollection AddLoggedUseCase<TUseCase, TImplementation, TLoggingDecorator>(this IServiceCollection services)
        where TUseCase : class
        where TImplementation : class, TUseCase
        where TLoggingDecorator : class, TUseCase
    {
        services.AddTransient<TImplementation>();
        services.AddTransient<TUseCase>(provider =>
            ActivatorUtilities.CreateInstance<TLoggingDecorator>(provider, provider.GetRequiredService<TImplementation>()));
        return services;
    }
}
