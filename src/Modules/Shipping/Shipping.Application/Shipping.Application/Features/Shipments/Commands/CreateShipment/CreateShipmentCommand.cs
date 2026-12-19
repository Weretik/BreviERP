using Shipping.Application.Features.Shipments.Shared;
using Shipping.Application.Features.Shipments.Shared.Reading;

namespace Shipping.Application.Features.Shipments.Commands.CreateShipment;

/// <summary>«Додати відправку» for a client (SHP-001 R-03); <paramref name="RequestId"/> is reused on a retry.</summary>
public sealed record CreateShipmentCommand(Guid CustomerId, ShipmentInput Input, Guid? RequestId = null)
    : ICommand<Result<ShipmentDto>>;
