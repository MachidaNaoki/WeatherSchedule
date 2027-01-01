using Application;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Util.Store;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Infrastructure.Tests;

[Collection("Database")]
public class GoogleAccountAuthenticatorTests : IDisposable
{
    private readonly IDataStore dataStore;
    private readonly string credentialsPath;
    private readonly WireMockServer server;

    public GoogleAccountAuthenticatorTests(SqliteTestDatabaseFixture fixture)
    {
        var dbContextOptions = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
            .UseSqlite(fixture.Connection)
            .Options;
        fixture.ResetData();
        dataStore = new EfCoreDataStore(new TestDbContextFactory(dbContextOptions));

        credentialsPath = Path.Combine(Path.GetTempPath(), "WeatherSchedule.Tests", $"{Guid.NewGuid():N}.json");
        Directory.CreateDirectory(Path.GetDirectoryName(credentialsPath)!);
        File.WriteAllText(credentialsPath, """
            {
              "installed": {
                "client_id": "dummy-client-id",
                "client_secret": "dummy-client-secret",
                "auth_uri": "https://accounts.google.com/o/oauth2/auth",
                "token_uri": "https://oauth2.googleapis.com/token"
              }
            }
            """);
        server = WireMockServer.Start();
    }

    public void Dispose()
    {
        server.Stop();
        server.Dispose();
        if (File.Exists(credentialsPath))
        {
            File.Delete(credentialsPath);
        }
    }

    private GoogleAccountAuthenticator CreateAuthenticator()
    {
        var httpClient = new HttpClient { BaseAddress = new Uri(server.Url!) };
        return new GoogleAccountAuthenticator(httpClient, credentialsPath, dataStore, tokenServerUriOverride: $"{server.Url}/token");
    }

    private void StoreToken(string refreshToken = "dummy-refresh-token")
    {
        dataStore.StoreAsync("user", new TokenResponse { AccessToken = "dummy-token", RefreshToken = refreshToken }).Wait();
    }

    private bool TokenExists() => dataStore.GetAsync<TokenResponse>("user").Result is not null;

    private void SetUpTokenRefreshResponse()
    {
        server.Given(Request.Create().WithPath("/token").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                access_token = "refreshed-access-token",
                token_type = "Bearer",
                expires_in = 3600,
                refresh_token = "dummy-refresh-token",
            }));
    }

    private void SetUpTokenRefreshFailureResponse()
    {
        server.Given(Request.Create().WithPath("/token").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(400).WithBodyAsJson(new
            {
                error = "invalid_grant",
                error_description = "Token has been expired or revoked.",
            }));
    }

    [Fact]
    public async Task トークンがキャッシュされていない場合GetLoginStatusAsyncはNotLoggedInを返す()
    {
        var authenticator = CreateAuthenticator();

        Assert.True(await authenticator.GetLoginStatusAsync(CancellationToken.None) is NotLoggedIn);
    }

    [Fact]
    public async Task リフレッシュに成功する場合GetLoginStatusAsyncはLoggedInを返す()
    {
        StoreToken();
        SetUpTokenRefreshResponse();
        var authenticator = CreateAuthenticator();

        Assert.True(await authenticator.GetLoginStatusAsync(CancellationToken.None) is LoggedIn);
    }

    [Fact]
    public async Task リフレッシュがinvalid_grantで失敗する場合GetLoginStatusAsyncはNotLoggedInを返す()
    {
        StoreToken();
        SetUpTokenRefreshFailureResponse();
        var authenticator = CreateAuthenticator();

        Assert.True(await authenticator.GetLoginStatusAsync(CancellationToken.None) is NotLoggedIn);
    }

    [Fact]
    public async Task LogoutAsyncで失効APIが成功した場合トークンキャッシュが削除される()
    {
        StoreToken();
        server.Given(Request.Create().WithPath("/revoke").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200));
        var authenticator = CreateAuthenticator();

        await authenticator.LogoutAsync();

        Assert.False(TokenExists());
    }

    [Fact]
    public async Task LogoutAsyncでは失効APIにリフレッシュトークンが渡される()
    {
        StoreToken(refreshToken: "dummy-refresh-token");
        server.Given(Request.Create().WithPath("/revoke").UsingPost()
                .WithBody(body => body != null && body.Contains("dummy-refresh-token")))
            .RespondWith(Response.Create().WithStatusCode(200));
        var authenticator = CreateAuthenticator();

        await authenticator.LogoutAsync();

        Assert.Single(server.LogEntries);
        Assert.False(TokenExists());
    }

    [Fact]
    public async Task LogoutAsyncで失効APIが失敗した場合トークンキャッシュは削除されず例外がスローされる()
    {
        StoreToken();
        server.Given(Request.Create().WithPath("/revoke").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(500));
        var authenticator = CreateAuthenticator();

        await Assert.ThrowsAnyAsync<Exception>(() => authenticator.LogoutAsync());

        Assert.True(TokenExists());
    }
}
