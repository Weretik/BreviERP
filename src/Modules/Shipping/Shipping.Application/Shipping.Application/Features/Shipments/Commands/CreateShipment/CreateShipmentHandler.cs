using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Domain;
using Shipping.Application.Abstractions.Customers;
using Shipping.Application.Features.Shipments.Shared;
using Shipping.Application.Features.Shipments.Shared.Reading;

namespace Shipping.Application.Features.Shipments.Commands.CreateShipment;

/// <summary>
/// Adds a shipment of an active client to one of its addresses (R-03). Under a <c>requestId</c> a repeat returns the
/// first shipment and the same id with other data answers 409 (idempotency rules 2). A waybill already in Brevi is 409,
/// checked first and caught by the unique index when two people race.
/// </summary>
public sealed class CreateShipmentHandler(
    IShipmentRepository shipments,
    ICustomerLookup customers,
    IShippingDbContext db,
    TimeProvider time) : ICommandHandler<CreateShipmentCommand, Result<ShipmentDto>>
{
    public async ValueTask<Result<ShipmentDto>> Handle(CreateShipmentCommand command, CancellationToken cancellationToken)
    {
        var request = RequestKeys.Of(command.RequestId, command with { RequestId = null });
        if (await SavedAsync(request, cancellationToken) is { } saved) return saved;

        var customer = await customers.FindActiveAsync(command.CustomerId, cancellationToken);
        if (customer is null) return Result.NotFound(ShipmentMessages.CustomerNotFound);
        var now = time.GetUtcNow();
        var input = command.Input;
        var waybill = WaybillNumber.Create(input.WaybillNumber);
        if (waybill.IsFailure) return waybill.Error!.ToResult<ShipmentDto>();
        var details = ShipmentDetails.Create(input.SentOn, input.Seats, input.Comment, ShipmentClock.Today(now));
        if (details.IsFailure) return details.Error!.ToResult<ShipmentDto>();
        var address = await ShipmentAddresses.PickAsync(db, customer.Id, input.AddressId, cancellationToken);
        if (address.IsFailure) return address.Error!.ToResult<ShipmentDto>();
        var legalEntity = await ShipmentLegalEntities.PickAsync(customers, customer.Id, input.LegalEntityId, null,
            cancellationToken);
        if (legalEntity.IsFailure) return legalEntity.Error!.ToResult<ShipmentDto>();
        if (await shipments.WaybillTakenAsync(waybill.Value.Value, null, cancellationToken))
            return ShipmentErrors.WaybillTaken.ToResult<ShipmentDto>();

        var shipment = Shipment.Create(customer.Id, waybill.Value, details.Value, address.Value, request, now,
            legalEntity.Value);
        shipments.Add(shipment);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            shipments.Forget(shipment);
            if (await SavedAsync(request, cancellationToken) is { } other) return other;
            return ShipmentErrors.WaybillTaken.ToResult<ShipmentDto>();
        }

        return Result.Created(ShipmentDto.Of(shipment));
    }

    private async Task<Result<ShipmentDto>?> SavedAsync(RequestKey? request, CancellationToken cancellationToken)
    {
        if (request is not { } key) return null;
        var saved = await db.Shipments.AsNoTracking().SingleOrDefaultAsync(x => x.RequestId == key.Id, cancellationToken);
        if (saved is null) return null;
        return key.Matches(saved.RequestHash) ? Result.Success(ShipmentDto.Of(saved)) : RequestKeys.Conflict<ShipmentDto>();
    }
}
