using Application;
using Batch;
using Domain;
using Google;
using Google.Apis.Auth.OAuth2.Responses;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Batch.Tests;

// 期待値の「～」はU+FF5E。見た目が同じU+301Cは、日本語Windowsのコンソールで「?」になる
public class BatchOutputFormatterTests
{
    [Fact]
    public void 対象期間は開始日と最終日を表示する()
    {
        // 終了日時は最終日の翌日の0時。そのまま表示すると1日多くなる
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 12, 28), new DateTime(2027, 1, 4));

        var line = BatchOutputFormatter.FormatPeriod(period);

        Assert.Equal("対象期間: 2026-12-28～2027-01-03", line);
    }

    [Fact]
    public void 未登録の場所は見出しに続けて1行ずつ表示する()
    {
        var lines = BatchOutputFormatter.FormatUnregisteredLocations(new HashSet<LocationName> { new("大阪"), new("名古屋") });

        Assert.Equal("場所が未登録のため対象外:", lines[0]);
        Assert.Equal(new HashSet<string> { "  大阪", "  名古屋" }, lines.Skip(1).ToHashSet());
    }

    // 例外のメッセージ(英語や内部情報を含む)は出さず、種類ごとに決まった文だけを出す
    public static TheoryData<Exception, string> UnexpectedErrors => new()
    {
        { new HttpRequestException("detail"), ConnectionFailed },
        { new GoogleApiException("calendar", "detail"), ConnectionFailed },
        { new SqliteException("detail", 1), DatabaseFailed },
        { new DbUpdateException("detail"), DatabaseFailed },
        { new TokenResponseException(new TokenErrorResponse { Error = "detail" }), "Googleアカウントの認証が切れました。WeatherScheduleを起動し、再度ログインしてください。" },
        { new InvalidOperationException("detail"), "予期しないエラーが発生しました。" },
    };

    private const string ConnectionFailed = "外部サービスに接続できませんでした。インターネット接続を確認し、しばらく経ってから再度お試しください。";
    private const string DatabaseFailed = "データの読み込みまたは保存に失敗しました。繰り返し発生する場合は、データベースファイルが壊れている可能性があります。";

    [Theory]
    [MemberData(nameof(UnexpectedErrors))]
    public void 想定外のエラーは例外の種類に応じた文になる(Exception exception, string expected)
    {
        var message = BatchOutputFormatter.FormatUnexpectedError(exception);

        Assert.Equal(expected, message);
    }
}
