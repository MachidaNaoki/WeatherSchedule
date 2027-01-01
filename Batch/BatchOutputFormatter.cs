using Application;
using Domain;
using Google;
using Google.Apis.Auth.OAuth2.Responses;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Batch;

// 利用者に見せる文の組み立て。複数行になるものは1行ずつ返す
public static class BatchOutputFormatter
{
    // U+FF5E。見た目が同じU+301Cは、日本語Windowsのコンソールの文字コード(CP932)に無く「?」になる
    private const string RangeSeparator = "～";

    public static string FormatPeriod(ScheduleRetrievalPeriod period)
        => $"対象期間: {period.StartDate:yyyy-MM-dd}{RangeSeparator}{period.LastDate:yyyy-MM-dd}";

    public static string[] FormatUnregisteredLocations(IReadOnlySet<LocationName> locations)
        => ["場所が未登録のため対象外:", .. locations.Select(location => $"  {location.Value}")];

    // 例外のメッセージは利用者に見せない(英語や内部情報を含むため)
    public static string FormatUnexpectedError(Exception exception) => exception switch
    {
        HttpRequestException or GoogleApiException => "外部サービスに接続できませんでした。インターネット接続を確認し、しばらく経ってから再度お試しください。",
        SqliteException or DbUpdateException => "データの読み込みまたは保存に失敗しました。繰り返し発生する場合は、データベースファイルが壊れている可能性があります。",
        TokenResponseException => "Googleアカウントの認証が切れました。WeatherScheduleを起動し、再度ログインしてください。",
        _ => "予期しないエラーが発生しました。",
    };
}
