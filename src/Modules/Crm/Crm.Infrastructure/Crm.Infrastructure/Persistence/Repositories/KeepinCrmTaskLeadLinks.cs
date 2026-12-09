using Crm.Application.Abstractions.Tasks.KeepinCrm;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;
using Microsoft.EntityFrameworkCore;

namespace Crm.Infrastructure.Persistence.Repositories;

/// <summary>
/// KeepinCRM client ids as Brevi leads by <c>Lead.KeepinCrmClientId</c> (TSK-002 R-03): a no-tracking projection in
/// batches of <see cref="BatchSize"/>, never per task.
/// </summary>
internal sealed class KeepinCrmTaskLeadLinks(CrmDbContext db) : IKeepinCrmTaskLeadLinks
{
    public const int BatchSize = 5000;

    public async Task<IReadOnlyDictionary<long, KeepinCrmTaskLink>> FindAsync(IReadOnlyCollection<long> keepinClientIds,
        CancellationToken cancellationToken)
    {
        var found = new Dictionary<long, KeepinCrmTaskLink>();
        foreach (var batch in keepinClientIds.Distinct().Chunk(BatchSize))
        {
            var ids = batch.Select(x => (long?)x).ToArray();
            var leads = await db.Leads.AsNoTracking().Where(x => ids.Contains(x.KeepinCrmClientId))
                .Select(x => new { x.Id, x.KeepinCrmClientId }).ToListAsync(cancellationToken);
            foreach (var lead in leads) found.TryAdd(lead.KeepinCrmClientId!.Value, KeepinCrmTaskLink.Lead(lead.Id));
        }

        return found;
    }
}
