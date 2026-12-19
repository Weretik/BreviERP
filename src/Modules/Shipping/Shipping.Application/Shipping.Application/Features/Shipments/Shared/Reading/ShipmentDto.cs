namespace Shipping.Application.Features.Shipments.Shared.Reading;

/// <summary>
/// A shipment as «Відправки» shows it (SHP-001 R-05, R-06). <paramref name="State"/> is one of <c>notChecked</c>,
/// <c>created</c>, <c>inTransit</c>, <c>atBranch</c>, <c>received</c>, <c>returned</c>, <c>deleted</c>,
/// <c>notFound</c>, <c>other</c>; <paramref name="StatusText"/> is Nova Poshta's own words.
/// </summary>
public sealed record ShipmentDto(
    Guid Id,
    string WaybillNumber,
    DateOnly SentOn,
    int Seats,
    string? Comment,
    ShipmentAddressDto Address,
    string State,
    string? StatusText,
    DateOnly? ScheduledOn,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset? CheckedAt,
    bool CanEdit,
    DateTimeOffset CreatedAt)
{
    public static ShipmentDto Of(Shipment x) => new(x.Id.Value, x.WaybillNumber, x.Details.SentOn, x.Details.Seats,
        x.Details.Comment, ShipmentAddressDto.Of(x.Address), StateName(x.State), x.StatusText, x.ScheduledOn,
        x.ReceivedAt, x.CheckedAt, x.State != TrackingState.Received, x.CreatedAt);

    public static string StateName(TrackingState state) => state switch
    {
        TrackingState.Created => "created",
        TrackingState.InTransit => "inTransit",
        TrackingState.AtBranch => "atBranch",
        TrackingState.Received => "received",
        TrackingState.Returned => "returned",
        TrackingState.Deleted => "deleted",
        TrackingState.NotFound => "notFound",
        TrackingState.Other => "other",
        _ => "notChecked"
    };
}
