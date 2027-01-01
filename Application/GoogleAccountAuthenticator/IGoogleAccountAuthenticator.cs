namespace Application;

public interface IGoogleAccountAuthenticator
{
    Task<LoginResult> LoginAsync(CancellationToken cancellationToken);
    Task LogoutAsync();
    Task<bool> IsLoggedInAsync(CancellationToken cancellationToken);
}

public sealed record LoginSucceeded;

public sealed record LoginDenied;

public union LoginResult(LoginSucceeded, LoginDenied);
