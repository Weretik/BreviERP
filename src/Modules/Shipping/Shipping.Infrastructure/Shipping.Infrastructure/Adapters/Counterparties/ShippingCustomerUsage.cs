using Counterparties.Contracts.Customers;
using Microsoft.EntityFrameworkCore;
using Shipping.Infrastructure.Persistence;

namespace Shipping.Infrastructure.Adapters.Counterparties;

/// <summary>
/// The port Counterparties declares and Shipping implements (ADR-0019): clients with addresses or shipments, which the
/// KeepinCRM client sync hides instead of deleting.
/// </summary>
internal sealed class ShippingCustomerUsage(ShippingDbContext db) : ICustomerUsageSource
{
    public async Task<IReadOnlyCollection<long>> ListUsedCustomerIdsAsync(CancellationToken cancellationToken)
    {
        var books = await db.AddressBooks.AsNoTracking().Where(x => x.Addresses.Any())
            .Select(x => x.CustomerId.Value).ToListAsync(cancellationToken);
        var shipments = await db.Shipments.AsNoTracking().Select(x => x.CustomerId.Value).Distinct()
            .ToListAsync(cancellationToken);
        return books.Union(shipments).ToList();
    }
}
