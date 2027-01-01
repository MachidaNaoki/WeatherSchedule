namespace Application;

public sealed class LogoutUseCase(IGoogleAccountAuthenticator authenticator)
{
    public async Task ExecuteAsync()
    {
        await authenticator.LogoutAsync();
    }
}
