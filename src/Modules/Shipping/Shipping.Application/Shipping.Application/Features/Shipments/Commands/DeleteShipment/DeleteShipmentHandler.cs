namespace Shipping.Application.Features.Shipments.Commands.DeleteShipment;

/// <summary>
/// Removes the shipment with a journal entry; one someone already removed answers 204 as well, one someone changed
/// meanwhile answers 409.
/// </summary>
public sealed class DeleteShipmentHandler(IShipmentRepository shipments, IShippingDbContext db)
    : ICommandHandler<DeleteShipmentCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteShipmentCommand command, CancellationToken cancellationToken)
    {
        var shipment = await shipments.FindAsync(new ShipmentId(command.Id), cancellationToken);
        if (shipment is null) return Result.Success();
        shipment.MarkRemoved();
        shipments.Remove(shipment);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Removed by someone else first: the same result. Changed by someone else: the person sees it again.
            var exists = await db.Shipments.AsNoTracking().AnyAsync(x => x.Id == shipment.Id, cancellationToken);
            if (exists) return Result.Conflict(Shared.ShipmentMessages.Concurrent);
        }

        return Result.Success();
    }
}
