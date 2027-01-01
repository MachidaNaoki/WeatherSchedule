using Google.Apis.Auth.OAuth2;
using Google.Apis.Util.Store;

namespace Infrastructure;

public sealed class GoogleAuthenticatedSession(string credentialsPath, IDataStore dataStore)
{
    private const string UserId = "user";
    private static readonly string[] Scopes = { "https://www.googleapis.com/auth/calendar.events.owned" };

    public async Task<UserCredential> GetCredentialAsync(CancellationToken cancellationToken)
    {
        using var stream = new FileStream(credentialsPath, FileMode.Open, FileAccess.Read);
        return await GoogleWebAuthorizationBroker.AuthorizeAsync(
            GoogleClientSecrets.FromStream(stream).Secrets,
            Scopes,
            UserId,
            cancellationToken,
            dataStore);
    }
}
