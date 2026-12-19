using Shipping.Application.Abstractions.NovaPoshta;
using Shipping.Application.Features.Shipments.Shared;

namespace Shipping.Application.Features.Tracking.Queries.GetShippingStatus;

/// <summary>Reads the sync row and two counts without tracking.</summary>
public sealed class GetShippingStatusHandler(INovaPoshtaSettings settings, IShippingDbContext db, TimeProvider time)
    : IQueryHandler<GetShippingStatusQuery, Result<ShippingStatusDto>>
{
    public async ValueTask<Result<ShippingStatusDto>> Handle(GetShippingStatusQuery query,
        CancellationToken cancellationToken)
    {
        var sync = await db.TrackingSyncs.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        var sentFrom = ShipmentClock.Today(time.GetUtcNow()).AddDays(-Shipment.TrackingDays);
        var total = await db.Shipments.CountAsync(cancellationToken);
        var tracked = await db.Shipments.CountAsync(x => x.State != TrackingState.Received
                                                         && x.State != TrackingState.Returned
                                                         && x.State != TrackingState.Deleted
                                                         && x.Details.SentOn >= sentFrom, cancellationToken);
        return Result.Success(new ShippingStatusDto(settings.Configured, sync?.LastRunAt, sync?.LastChecked ?? 0,
            sync?.LastChanged ?? 0, sync?.LastError, tracked, total));
    }
}
