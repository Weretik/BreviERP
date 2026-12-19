namespace Shipping.Application.Features.Shipments.Shared;

/// <summary>The date in Kyiv: a shipment is not sent in the future, and tracking counts days from it.</summary>
public static class ShipmentClock
{
    private static readonly TimeZoneInfo Kyiv = TimeZoneInfo.FindSystemTimeZoneById("Europe/Kyiv");

    public static DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Kyiv).Date);
}
