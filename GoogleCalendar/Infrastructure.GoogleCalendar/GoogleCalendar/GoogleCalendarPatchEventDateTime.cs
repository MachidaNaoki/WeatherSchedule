using Google.Apis.Calendar.v3.Data;
using Newtonsoft.Json;

namespace Infrastructure;

// PATCHで送る予定の開始・終了。PATCHではstart・endの中身も既存の値と合成されるため、使わない側(終日ならdateTime、時刻ありならdate)を
// nullで消さないと、終日と時刻ありを切り替えたときに両方が残る。SDKのEventDateTimeはnullの項目を省くため、nullも送るように上書きする。
internal sealed class GoogleCalendarPatchEventDateTime : EventDateTime
{
    [JsonProperty("date", NullValueHandling = NullValueHandling.Include)]
    public new string? Date { get; }

    [JsonProperty("dateTime", NullValueHandling = NullValueHandling.Include)]
    public new string? DateTimeRaw { get; }

    internal GoogleCalendarPatchEventDateTime(EventDateTime source)
    {
        Date = source.Date;
        DateTimeRaw = source.DateTimeRaw;
        TimeZone = source.TimeZone;
    }
}
