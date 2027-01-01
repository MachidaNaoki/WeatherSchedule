using Application;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Util.Store;

namespace Infrastructure;

public sealed class GoogleAccountAuthenticator(HttpClient httpClient, string credentialsPath, IDataStore dataStore, string? tokenServerUriOverride = null) : IGoogleAccountAuthenticator
{
    private const string UserId = "user";
    private static readonly string[] Scopes = { "https://www.googleapis.com/auth/calendar.events.owned" };

    // DBと同じくユーザーごとのLocalApplicationDataに置く(各ユーザーが取得したファイルを配置する運用のため)。
    public static string DefaultCredentialsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WeatherSchedule",
        "client_secret.json");

    public async Task<LoginResult> LoginAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var stream = new FileStream(credentialsPath, FileMode.Open, FileAccess.Read);
            await GoogleWebAuthorizationBroker.AuthorizeAsync(
                GoogleClientSecrets.FromStream(stream).Secrets,
                Scopes,
                UserId,
                cancellationToken,
                dataStore);
            return new LoginSucceeded();
        }
        catch (TokenResponseException ex) when (ex.Error?.Error == "access_denied")
        {
            return new LoginDenied();
        }
    }

    public async Task<LoginStatus> GetLoginStatusAsync(CancellationToken cancellationToken)
    {
        var token = await dataStore.GetAsync<TokenResponse>(UserId);
        if (token is null)
        {
            return new NotLoggedIn();
        }

        using var stream = new FileStream(credentialsPath, FileMode.Open, FileAccess.Read);
        var initializer = new AuthorizationCodeFlow.Initializer(
            GoogleAuthConsts.AuthorizationUrl,
            tokenServerUriOverride ?? GoogleAuthConsts.TokenUrl)
        {
            ClientSecrets = GoogleClientSecrets.FromStream(stream).Secrets,
            Scopes = Scopes,
            DataStore = dataStore,
        };

        using var flow = new AuthorizationCodeFlow(initializer);

        try
        {
            await flow.RefreshTokenAsync(UserId, token.RefreshToken, cancellationToken);
            return new LoggedIn();
        }
        catch (TokenResponseException ex) when (ex.Error?.Error == "invalid_grant")
        {
            return new NotLoggedIn();
        }
    }

    public async Task LogoutAsync()
    {
        var token = await dataStore.GetAsync<TokenResponse>(UserId);
        if (token is null)
        {
            return;
        }

        var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("token", token.RefreshToken),
        });

        var response = await httpClient.PostAsync("revoke", content);
        response.EnsureSuccessStatusCode();

        await dataStore.DeleteAsync<TokenResponse>(UserId);
    }
}
