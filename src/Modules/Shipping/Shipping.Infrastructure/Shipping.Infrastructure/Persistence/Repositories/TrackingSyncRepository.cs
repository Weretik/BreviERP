using Microsoft.EntityFrameworkCore;
using Shipping.Application.Abstractions;
using Shipping.Domain.Sync;

namespace Shipping.Infrastructure.Persistence.Repositories;

/// <summary>The one row of the status task, tracked; the handler saves.</summary>
internal sealed class TrackingSyncRepository(ShippingDbContext db) : ITrackingSyncRepository
{
    public Task<TrackingSync?> GetAsync(CancellationToken cancellationToken) =>
        db.TrackingSyncs.SingleOrDefaultAsync(x => x.Id == TrackingSyncId.Single, cancellationToken);

    public void Add(TrackingSync sync) => db.TrackingSyncs.Add(sync);
}
