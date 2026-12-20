namespace Deals.Application.Features.Deals.Queries.GetDeals;

/// <summary>The opened-date filter of «Угоди» follows the Kyiv calendar day, both days included.</summary>
internal static class DealPeriod
{
    private static readonly TimeZoneInfo Kyiv = TimeZoneInfo.FindSystemTimeZoneById("Europe/Kyiv");

    /// <summary>The UTC instant a Kyiv calendar day starts.</summary>
    public static DateTimeOffset StartOf(DateOnly kyivDate)
    {
        var local = kyivDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, Kyiv.GetUtcOffset(local)).ToUniversalTime();
    }
}
