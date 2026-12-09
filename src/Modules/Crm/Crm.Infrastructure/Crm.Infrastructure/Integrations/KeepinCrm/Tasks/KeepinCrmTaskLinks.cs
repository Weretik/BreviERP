using System.Globalization;
using Crm.Application.Abstractions.Tasks.KeepinCrm;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;
using Counterparties.Contracts.Customers;
using Crm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crm.Infrastructure.Integrations.KeepinCrm.Tasks;

/// <summary>
/// KeepinCRM client ids as Brevi records (TSK-002 R-03): clients of «Клієнти» through <see cref="ICustomerDirectory"/>,
/// then leads by <c>Lead.KeepinCrmClientId</c> for the rest, each in batches of <see cref="BatchSize"/>, never per task.
/// </summary>
internal sealed class KeepinCrmTaskLinks(ICustomerDirectory customers, CrmDbContext db) : IKeepinCrmTaskLinks
{
    public const int BatchSize = 5000;

    public async Task<IReadOnlyDictionary<long, KeepinCrmTaskLink>> FindAsync(IReadOnlyCollection<long> keepinClientIds,
        CancellationToken cancellationToken)
    {
        var found = new Dictionary<long, KeepinCrmTaskLink>();
        foreach (var batch in keepinClientIds.Distinct().Chunk(BatchSize))
        {
            var keys = batch.Select(x => x.ToString(CultureInfo.InvariantCulture)).ToArray();
            foreach (var customer in await customers.FindByKeepinIdsAsync(keys, cancellationToken))
            {
                if (long.TryParse(customer.KeepinId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
                    found.TryAdd(id, KeepinCrmTaskLink.Customer(customer.PublicId, customer.DisplayName));
            }
        }

        foreach (var batch in keepinClientIds.Distinct().Where(x => !found.ContainsKey(x)).Chunk(BatchSize))
        {
            var ids = batch.Select(x => (long?)x).ToArray();
            var leads = await db.Leads.AsNoTracking().Where(x => ids.Contains(x.KeepinCrmClientId))
                .Select(x => new { x.Id, x.KeepinCrmClientId }).ToListAsync(cancellationToken);
            foreach (var lead in leads) found.TryAdd(lead.KeepinCrmClientId!.Value, KeepinCrmTaskLink.Lead(lead.Id));
        }

        return found;
    }
}
