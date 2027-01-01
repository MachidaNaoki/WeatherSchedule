namespace Application;

public interface ILogoutUseCase
{
    Task ExecuteAsync();
}

public sealed class LogoutUseCase(IGoogleAccountAuthenticator authenticator) : ILogoutUseCase
{
    public async Task ExecuteAsync()
    {
        await authenticator.LogoutAsync();
    }
}
