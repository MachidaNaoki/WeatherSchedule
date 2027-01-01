namespace Application;

public interface ICheckLoginStatusUseCase
{
    Task<LoginStatus> ExecuteAsync(CancellationToken cancellationToken);
}

public sealed class CheckLoginStatusUseCase(IGoogleAccountAuthenticator authenticator) : ICheckLoginStatusUseCase
{
    public Task<LoginStatus> ExecuteAsync(CancellationToken cancellationToken)
    {
        return authenticator.GetLoginStatusAsync(cancellationToken);
    }
}
