using Counterparties.Contracts.Customers;
using Crm.Infrastructure.Persistence;

namespace Crm.Infrastructure.Adapters.Counterparties;

/// <summary>
/// The port Counterparties declares and Crm implements (ADR-0019): clients a КП refers to, which the KeepinCRM client
/// sync hides instead of deleting.
/// </summary>
internal sealed class QuoteCustomerUsage(CrmDbContext db) : ICustomerUsageSource
{
    public async Task<IReadOnlyCollection<long>> ListUsedCustomerIdsAsync(CancellationToken cancellationToken) =>
        await db.Quotes.AsNoTracking().Where(x => x.CustomerId != null)
            .Select(x => x.CustomerId!.Value.Value).Distinct().ToListAsync(cancellationToken);
}
