using Google;
using Google.Apis.Auth.OAuth2.Responses;

namespace Batch;

// 想定外の例外のうち、GoogleCalendar版だけで起こるものを利用者に見せる文にする。それ以外は共通の文にする
public static class GoogleCalendarUnexpectedErrorFormatter
{
    public static string Format(Exception exception) => exception switch
    {
        GoogleApiException => BatchOutputFormatter.ConnectionFailedMessage,
        TokenResponseException => "Googleアカウントの認証が切れました。WeatherScheduleを起動し、再度ログインしてください。",
        _ => BatchOutputFormatter.FormatUnexpectedError(exception),
    };
}
