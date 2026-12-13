using Microsoft.EntityFrameworkCore;
using Telephony.Application.Abstractions;
using Telephony.Domain.Sync;

namespace Telephony.Infrastructure.Persistence.Repositories;

/// <summary>The one sync row, tracked; the handler saves.</summary>
internal sealed class CallSyncRepository(TelephonyDbContext db) : ICallSyncRepository
{
    public Task<CallSync?> GetAsync(CancellationToken cancellationToken) =>
        db.CallSyncs.SingleOrDefaultAsync(x => x.Id == CallSyncId.Single, cancellationToken);

    public void Add(CallSync sync) => db.CallSyncs.Add(sync);
}
