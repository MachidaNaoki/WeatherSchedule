namespace Presentation;

public interface IScopeFactory<out T>
{
    IScope<T> Create();
}
