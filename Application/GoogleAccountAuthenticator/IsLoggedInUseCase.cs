namespace Application;

public sealed class IsLoggedInUseCase(IGoogleAccountAuthenticator authenticator)
{
    public Task<bool> ExecuteAsync(CancellationToken cancellationToken)
    {
        return authenticator.IsLoggedInAsync(cancellationToken);
    }
}
