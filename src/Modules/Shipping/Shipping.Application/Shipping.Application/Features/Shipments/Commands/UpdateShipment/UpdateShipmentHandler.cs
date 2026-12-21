using BuildingBlocks.Application.Idempotency;
using Shipping.Application.Abstractions.Customers;
using Shipping.Application.Features.Shipments.Shared;
using Shipping.Application.Features.Shipments.Shared.Reading;

namespace Shipping.Application.Features.Shipments.Commands.UpdateShipment;

/// <summary>
/// Changes the shipment (R-04): the address is taken again from the client's addresses, a new waybill must be free and
/// forgets the old status. A change that differs in nothing saves nothing.
/// </summary>
public sealed class UpdateShipmentHandler(IShipmentRepository shipments, ICustomerLookup customers, IShippingDbContext db,
    TimeProvider time)
    : ICommandHandler<UpdateShipmentCommand, Result<ShipmentDto>>
{
    public async ValueTask<Result<ShipmentDto>> Handle(UpdateShipmentCommand command, CancellationToken cancellationToken)
    {
        var shipment = await shipments.FindAsync(new ShipmentId(command.Id), cancellationToken);
        if (shipment is null) return ShipmentErrors.NotFound.ToResult<ShipmentDto>();
        var now = time.GetUtcNow();
        var input = command.Input;
        var waybill = WaybillNumber.Create(input.WaybillNumber);
        if (waybill.IsFailure) return waybill.Error!.ToResult<ShipmentDto>();
        var details = ShipmentDetails.Create(input.SentOn, input.Seats, input.Comment, ShipmentClock.Today(now));
        if (details.IsFailure) return details.Error!.ToResult<ShipmentDto>();
        var address = await ShipmentAddresses.PickAsync(db, shipment.CustomerId, input.AddressId, cancellationToken);
        if (address.IsFailure) return address.Error!.ToResult<ShipmentDto>();
        var legalEntity = await ShipmentLegalEntities.PickAsync(customers, shipment.CustomerId, input.LegalEntityId, shipment,
            cancellationToken);
        if (legalEntity.IsFailure) return legalEntity.Error!.ToResult<ShipmentDto>();
        if (await shipments.WaybillTakenAsync(waybill.Value.Value, shipment.Id, cancellationToken))
            return ShipmentErrors.WaybillTaken.ToResult<ShipmentDto>();

        var changed = shipment.Edit(waybill.Value, details.Value, address.Value, now, legalEntity.Value);
        if (changed.IsFailure) return changed.Error!.ToResult<ShipmentDto>();
        if (changed.Value)
        {
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                return ShipmentErrors.WaybillTaken.ToResult<ShipmentDto>();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Result.Conflict(ShipmentMessages.Concurrent);
            }
        }

        return Result.Success(ShipmentDto.Of(shipment));
    }
}
