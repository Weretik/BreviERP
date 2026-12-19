using Shipping.Application.Features.Shipments.Shared;

namespace Shipping.Api.Endpoints.Shipments.CreateShipment;

/// <param name="WaybillNumber">The Nova Poshta waybill (ТТН), 14 digits; spaces and dashes are dropped.</param>
/// <param name="SentOn">The day it was sent, not in the future.</param>
/// <param name="Seats">Seats, 1–99.</param>
/// <param name="Comment">An optional note: what was sent.</param>
/// <param name="AddressId">One of the client's delivery addresses; the shipment keeps a copy of it.</param>
/// <param name="RequestId">New for every form: a repeat returns the first shipment.</param>
public sealed record CreateShipmentRequest(
    string? WaybillNumber,
    DateOnly SentOn,
    int Seats,
    string? Comment,
    Guid AddressId,
    Guid? RequestId)
{
    public ShipmentInput ToInput() => new(WaybillNumber, SentOn, Seats, Comment, AddressId);
}
