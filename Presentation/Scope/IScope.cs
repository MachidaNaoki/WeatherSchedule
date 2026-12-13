namespace Presentation;

public interface IScope<out T> : IAsyncDisposable
{
    T Instance { get; }
}
