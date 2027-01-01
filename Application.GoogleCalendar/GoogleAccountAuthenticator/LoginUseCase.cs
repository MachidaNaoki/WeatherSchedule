namespace Application;

public interface ILoginUseCase
{
    Task<LoginResult> ExecuteAsync(CancellationToken cancellationToken);
}

public sealed class LoginUseCase(IGoogleAccountAuthenticator authenticator) : ILoginUseCase
{
    public Task<LoginResult> ExecuteAsync(CancellationToken cancellationToken)
    {
        return authenticator.LoginAsync(cancellationToken);
    }
}
