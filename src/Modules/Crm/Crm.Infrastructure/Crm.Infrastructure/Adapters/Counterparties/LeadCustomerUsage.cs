using Counterparties.Contracts.Customers;
using Crm.Infrastructure.Persistence;

namespace Crm.Infrastructure.Adapters.Counterparties;

/// <summary>Clients that leads became (LEAD-003): the KeepinCRM client sync hides them instead of deleting (ADR-0019).</summary>
internal sealed class LeadCustomerUsage(CrmDbContext db) : ICustomerUsageSource
{
    public async Task<IReadOnlyCollection<long>> ListUsedCustomerIdsAsync(CancellationToken cancellationToken) =>
        await db.Leads.AsNoTracking().Where(x => x.ConvertedCustomerId != null)
            .Select(x => x.ConvertedCustomerId!.Value.Value).Distinct().ToListAsync(cancellationToken);
}
