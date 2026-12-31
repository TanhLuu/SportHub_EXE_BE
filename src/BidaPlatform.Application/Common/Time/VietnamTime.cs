namespace BidaPlatform.Application.Common.Time;

/// <summary>Venues work in Vietnam time (UTC+7, no daylight saving). The database stores UTC.</summary>
public static class VietnamTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(7);

    public static DateTime ToUtc(DateTime local)
        => DateTime.SpecifyKind(local - Offset, DateTimeKind.Utc);
}
