namespace Application;

public interface IIsLoggedInUseCase
{
    Task<bool> ExecuteAsync(CancellationToken cancellationToken);
}

public sealed class IsLoggedInUseCase(IGoogleAccountAuthenticator authenticator) : IIsLoggedInUseCase
{
    public Task<bool> ExecuteAsync(CancellationToken cancellationToken)
    {
        return authenticator.IsLoggedInAsync(cancellationToken);
    }
}
