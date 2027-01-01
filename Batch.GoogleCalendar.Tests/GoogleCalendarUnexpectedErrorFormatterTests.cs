using Batch;
using Google;
using Google.Apis.Auth.OAuth2.Responses;

namespace Batch.Tests;

public class GoogleCalendarUnexpectedErrorFormatterTests
{
    // 例外のメッセージ(英語や内部情報を含む)は出さず、種類ごとに決まった文だけを出す
    public static TheoryData<Exception, string> UnexpectedErrors => new()
    {
        { new GoogleApiException("calendar", "detail"), "外部サービスに接続できませんでした。インターネット接続を確認し、しばらく経ってから再度お試しください。" },
        { new TokenResponseException(new TokenErrorResponse { Error = "detail" }), "Googleアカウントの認証が切れました。WeatherScheduleを起動し、再度ログインしてください。" },
        // Googleに関係しない例外は、共通の文になる
        { new HttpRequestException("detail"), "外部サービスに接続できませんでした。インターネット接続を確認し、しばらく経ってから再度お試しください。" },
    };

    [Theory]
    [MemberData(nameof(UnexpectedErrors))]
    public void 想定外のエラーは例外の種類に応じた文になる(Exception exception, string expected)
    {
        var message = GoogleCalendarUnexpectedErrorFormatter.Format(exception);

        Assert.Equal(expected, message);
    }
}
