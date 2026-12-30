namespace Deals.Application.Features.Deals.Shared;

/// <summary>«Угоди» follow the Kyiv calendar: the opened-date filter, the prepayment day and the months of sales.</summary>
internal static class DealPeriod
{
    private static readonly TimeZoneInfo Kyiv = TimeZoneInfo.FindSystemTimeZoneById("Europe/Kyiv");

    /// <summary>The UTC instant a Kyiv calendar day starts.</summary>
    public static DateTimeOffset StartOf(DateOnly kyivDate)
    {
        var local = kyivDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, Kyiv.GetUtcOffset(local)).ToUniversalTime();
    }

    /// <summary>The Kyiv calendar day of an instant.</summary>
    public static DateOnly DayOf(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Kyiv).DateTime);
}
