using Shipping.Application.Features.Shipments.Shared;

namespace Shipping.Api.Endpoints.Shipments.UpdateShipment;

/// <summary>The fields of «Відправка», as in creating it.</summary>
public sealed record UpdateShipmentRequest(
    string? WaybillNumber,
    DateOnly SentOn,
    int Seats,
    string? Comment,
    Guid AddressId,
    Guid? LegalEntityId = null)
{
    public ShipmentInput ToInput() => new(WaybillNumber, SentOn, Seats, Comment, AddressId, LegalEntityId);
}
