using BuildingBlocks.Application.Idempotency;
using Shipping.Application.Abstractions.NovaPoshta;
using Shipping.Application.Features.Shipments.Shared;
using Shipping.Application.Features.Shipments.Shared.Reading;
using Shipping.Application.Features.Tracking.Shared;

namespace Shipping.Application.Features.Tracking.Commands.RefreshShipmentStatus;

/// <summary>
/// Asks Nova Poshta about one waybill and saves the answer. Not connected or failed: 503 with the reason. A received
/// shipment is asked again too: the person pressed the button.
/// </summary>
public sealed class RefreshShipmentStatusHandler(
    IShipmentRepository shipments,
    INovaPoshtaSettings settings,
    INovaPoshtaApi api,
    IShippingDbContext db,
    TimeProvider time) : ICommandHandler<RefreshShipmentStatusCommand, Result<ShipmentDto>>
{
    public async ValueTask<Result<ShipmentDto>> Handle(RefreshShipmentStatusCommand command,
        CancellationToken cancellationToken)
    {
        var shipment = await shipments.FindAsync(new ShipmentId(command.Id), cancellationToken);
        if (shipment is null) return ShipmentErrors.NotFound.ToResult<ShipmentDto>();
        if (!settings.Configured) return Result.Unavailable(ShipmentMessages.NotConnected);

        var outcome = await WaybillTracker.ApplyAsync(api, [shipment], time.GetUtcNow(), cancellationToken);
        if (outcome.Failure is not null) return Result.Unavailable(outcome.Failure);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result.Conflict(ShipmentMessages.Concurrent);
        }

        return Result.Success(ShipmentDto.Of(shipment));
    }
}
