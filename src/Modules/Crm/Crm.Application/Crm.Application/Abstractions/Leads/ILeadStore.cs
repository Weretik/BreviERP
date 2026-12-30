using Crm.Domain.Leads;
using Crm.Domain.Tasks;

namespace Crm.Application.Abstractions.Leads;

/// <summary>Persistence port of leads; implemented by the Crm DbContext. Tasks are here for «Подзвонити» (R-08).</summary>
public interface ILeadStore
{
    DbSet<Lead> Leads { get; }
    /// <summary>Lead calls for reading; a call is recorded only through its lead.</summary>
    IQueryable<LeadCall> LeadCalls { get; }
    DbSet<LeadCallResult> LeadCallResults { get; }
    DbSet<LeadCategory> LeadCategories { get; }
    DbSet<LeadSyncState> LeadSyncStates { get; }
    DbSet<ManagerTask> ManagerTasks { get; }

    /// <summary>
    /// Opens a transaction holding the leads sync lock; null when another sync holds it (R-03). Disposing without
    /// commit rolls back.
    /// </summary>
    Task<ILeadScope?> TryBeginSyncAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Opens a transaction that holds this lead's row, so a second conversion waits for the first (LEAD-003 R-03).
    /// Disposing without commit rolls back.
    /// </summary>
    Task<ILeadScope> HoldAsync(long leadId, CancellationToken cancellationToken);

    /// <summary>Saves; a stale <see cref="Lead.Version"/> throws <see cref="DbUpdateConcurrencyException"/>.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>A transaction of the leads store.</summary>
public interface ILeadScope : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}
