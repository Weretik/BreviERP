using Shipping.Application.Features.Shipments.Shared;
using Shipping.Application.Features.Shipments.Shared.Reading;

namespace Shipping.Application.Features.Shipments.Commands.UpdateShipment;

/// <summary>A change of a shipment that is not received yet (SHP-001 R-04).</summary>
public sealed record UpdateShipmentCommand(Guid Id, ShipmentInput Input) : ICommand<Result<ShipmentDto>>;
