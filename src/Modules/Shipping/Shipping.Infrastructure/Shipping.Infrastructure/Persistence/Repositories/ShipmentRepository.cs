using Microsoft.EntityFrameworkCore;
using Shipping.Application.Abstractions;
using Shipping.Domain.Shipments;
using Shipping.Domain.Shipments.Tracking;

namespace Shipping.Infrastructure.Persistence.Repositories;

/// <summary>Shipments, tracked; the handler saves.</summary>
internal sealed class ShipmentRepository(ShippingDbContext db) : IShipmentRepository
{
    private static readonly TrackingState[] FinalStates = [TrackingState.Received, TrackingState.Returned, TrackingState.Deleted];

    public Task<Shipment?> FindAsync(ShipmentId id, CancellationToken cancellationToken) =>
        db.Shipments.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> WaybillTakenAsync(string waybillNumber, ShipmentId? except, CancellationToken cancellationToken) =>
        db.Shipments.AsNoTracking().AnyAsync(x => x.WaybillNumber == waybillNumber && (except == null || x.Id != except),
            cancellationToken);

    public async Task<IReadOnlyList<Shipment>> ListToTrackAsync(DateOnly sentFrom, int limit,
        CancellationToken cancellationToken) =>
        await db.Shipments
            .Where(x => !FinalStates.Contains(x.State) && x.Details.SentOn >= sentFrom)
            .OrderBy(x => x.CheckedAt == null ? 0 : 1).ThenBy(x => x.CheckedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public void Add(Shipment shipment) => db.Shipments.Add(shipment);

    public void Remove(Shipment shipment) => db.Shipments.Remove(shipment);

    public void Forget(Shipment shipment) => db.Entry(shipment).State = EntityState.Detached;
}
