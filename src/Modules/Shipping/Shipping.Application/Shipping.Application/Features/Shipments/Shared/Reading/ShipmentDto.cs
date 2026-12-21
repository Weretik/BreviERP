using System.Linq.Expressions;
using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Shipments.Shared.Reading;

/// <summary>
/// A shipment as «Відправки» shows it (SHP-001 R-05, R-06). <paramref name="State"/> is one of <c>notChecked</c>,
/// <c>created</c>, <c>inTransit</c>, <c>atBranch</c>, <c>received</c>, <c>returned</c>, <c>deleted</c>,
/// <c>notFound</c>, <c>other</c>; <paramref name="StatusText"/> is Nova Poshta's own words. The legal entity is as it was
/// when chosen; null when not chosen (CP-004).
/// </summary>
public sealed record ShipmentDto(
    Guid Id,
    string WaybillNumber,
    DateOnly SentOn,
    int Seats,
    string? Comment,
    ShipmentAddressDto Address,
    Guid? LegalEntityId,
    string? LegalEntityName,
    string? LegalEntityTaxCode,
    string State,
    string? StatusText,
    DateOnly? ScheduledOn,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset? CheckedAt,
    bool CanEdit,
    DateTimeOffset CreatedAt)
{
    /// <summary>
    /// The read projection (module rules, CQRS level 1): SQL selects only these columns, never the aggregate; the
    /// names and the title are made from them on the client.
    /// </summary>
    public static readonly Expression<Func<Shipment, ShipmentDto>> Projection = x => new ShipmentDto(x.Id.Value,
        x.WaybillNumber, x.Details.SentOn, x.Details.Seats, x.Details.Comment,
        new ShipmentAddressDto(AddressKinds.Name(x.Address.Kind), x.Address.City, x.Address.Point,
            x.Address.RecipientName, x.Address.RecipientPhone,
            AddressContent.TitleOf(x.Address.Kind, x.Address.City, x.Address.Point)),
        x.LegalEntityId == null ? null : x.LegalEntityId.Value.Value, x.LegalEntityName, x.LegalEntityTaxCode,
        StateName(x.State), x.StatusText, x.ScheduledOn, x.ReceivedAt, x.CheckedAt, x.State != TrackingState.Received,
        x.CreatedAt);

    /// <summary>The answer of a command that has just changed the shipment.</summary>
    public static ShipmentDto Of(Shipment x) => new(x.Id.Value, x.WaybillNumber, x.Details.SentOn, x.Details.Seats,
        x.Details.Comment, ShipmentAddressDto.Of(x.Address), x.LegalEntityId?.Value, x.LegalEntityName,
        x.LegalEntityTaxCode, StateName(x.State), x.StatusText, x.ScheduledOn,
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
