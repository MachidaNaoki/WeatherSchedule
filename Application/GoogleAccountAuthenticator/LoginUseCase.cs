namespace Application;

public sealed class LoginUseCase(IGoogleAccountAuthenticator authenticator)
{
    public Task<LoginResult> ExecuteAsync(CancellationToken cancellationToken)
    {
        return authenticator.LoginAsync(cancellationToken);
    }
}
