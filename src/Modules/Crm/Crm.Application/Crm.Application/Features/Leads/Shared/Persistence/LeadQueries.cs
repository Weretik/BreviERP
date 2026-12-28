using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Leads;
using Crm.Domain.Tasks;
using Crm.Application.Abstractions.Leads;
using Crm.Domain.Tasks.Enums;

namespace Crm.Application.Features.Leads.Shared.Persistence;

internal static class LeadQueries
{
    public static Task<Lead?> LoadAsync(this ILeadStore store, long id, CancellationToken cancellationToken) =>
        store.Leads.Include(x => x.Calls).AsSplitQuery().SingleOrDefaultAsync(x => x.Id == new LeadId(id), cancellationToken);

    /// <summary>
    /// The open «Подзвонити» tasks recorded calls made (normally one); tasks given by hand about the lead are not here.
    /// </summary>
    public static Task<List<ManagerTask>> OpenCallTasksAsync(this ILeadStore store, long leadId,
        CancellationToken cancellationToken) =>
        store.ManagerTasks.Where(x => x.LeadId == new LeadId(leadId) && x.IsLeadCall && x.Status != ManagerTaskStatus.Done)
            .ToListAsync(cancellationToken);

    /// <summary>Saves and maps a stale version to false (409).</summary>
    public static async Task<bool> TrySaveAsync(this ILeadStore store, CancellationToken cancellationToken)
    {
        try
        {
            await store.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
