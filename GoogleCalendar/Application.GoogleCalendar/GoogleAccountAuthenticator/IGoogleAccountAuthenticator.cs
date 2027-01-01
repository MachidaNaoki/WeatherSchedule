namespace Application;

public interface IGoogleAccountAuthenticator
{
    Task<LoginResult> LoginAsync(CancellationToken cancellationToken);
    Task LogoutAsync();
    Task<LoginStatus> GetLoginStatusAsync(CancellationToken cancellationToken);
}

public sealed record LoginSucceeded;

public sealed record LoginDenied;

public union LoginResult(LoginSucceeded, LoginDenied);

public sealed record LoggedIn;

public sealed record NotLoggedIn;

public union LoginStatus(LoggedIn, NotLoggedIn);
