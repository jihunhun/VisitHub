namespace VisitHub.Infrastructure.Helpers;

/// <summary>
/// 한국 시간(KST) 변환 헬퍼.
/// UTC로 저장된 시각을 화면에 표시할 때 사용한다. 서버의 시간대 설정과 관계없이 Asia/Seoul 기준으로 변환한다.
/// </summary>
public static class KoreanTime
{
    private static readonly TimeZoneInfo Zone = FindZone();

    /// <summary>UTC 시각 → 한국 시간</summary>
    public static DateTime FromUtc(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    /// <summary>UTC 시각 → 한국 시간 (null 허용)</summary>
    public static DateTime? FromUtc(DateTime? utc)
        => utc.HasValue ? FromUtc(utc.Value) : null;

    /// <summary>IANA(리눅스/맥) 이름을 우선 찾고, 없으면 윈도우 이름, 둘 다 없으면 UTC+9 고정</summary>
    private static TimeZoneInfo FindZone()
    {
        foreach (var id in new[] { "Asia/Seoul", "Korea Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
                // 다음 이름으로 재시도
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("KST", TimeSpan.FromHours(9), "KST", "KST");
    }
}
