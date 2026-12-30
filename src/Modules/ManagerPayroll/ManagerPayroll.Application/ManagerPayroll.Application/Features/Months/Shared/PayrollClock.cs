namespace ManagerPayroll.Application.Features.Months.Shared;

/// <summary>Paydays and months follow the Kyiv calendar.</summary>
internal static class PayrollClock
{
    private static readonly TimeZoneInfo Kyiv = TimeZoneInfo.FindSystemTimeZoneById("Europe/Kyiv");

    public static DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Kyiv).DateTime);
}
