using Microsoft.Extensions.DependencyInjection;
using Presentation;

namespace Wpf;

public sealed class ServiceProviderScopeFactory<T>(IServiceScopeFactory serviceScopeFactory) : IScopeFactory<T>
    where T : notnull
{
    public IScope<T> Create()
    {
        var serviceScope = serviceScopeFactory.CreateAsyncScope();
        try
        {
            return new ServiceProviderScope(serviceScope, serviceScope.ServiceProvider.GetRequiredService<T>());
        }
        catch
        {
            serviceScope.Dispose();
            throw;
        }
    }

    private sealed class ServiceProviderScope(AsyncServiceScope serviceScope, T instance) : IScope<T>
    {
        public T Instance => instance;

        public ValueTask DisposeAsync() => serviceScope.DisposeAsync();
    }
}
