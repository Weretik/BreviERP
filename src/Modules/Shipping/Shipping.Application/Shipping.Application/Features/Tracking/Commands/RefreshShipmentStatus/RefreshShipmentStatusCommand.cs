using Shipping.Application.Features.Shipments.Shared.Reading;

namespace Shipping.Application.Features.Tracking.Commands.RefreshShipmentStatus;

/// <summary>«Оновити статус» of one shipment now (SHP-001 R-05).</summary>
public sealed record RefreshShipmentStatusCommand(Guid Id) : ICommand<Result<ShipmentDto>>;
