using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Counterparties.Contracts.Suppliers;
using Microsoft.EntityFrameworkCore;
using Purchasing.Infrastructure.Persistence;

namespace Purchasing.Infrastructure.Adapters.Counterparties;

/// <summary>
/// The port Counterparties declares and Purchasing implements (ADR-0019, CP-001 R-04): a supplier that a purchase
/// message or invoice is linked to is in use and is not deleted.
/// </summary>
internal sealed class PurchaseSupplierUsage(PurchasingDbContext db) : ISupplierUsageSource
{
    public Task<bool> IsUsedAsync(int supplierId, CancellationToken cancellationToken)
    {
        var id = new SupplierId(supplierId);
        return db.Messages.AsNoTracking().AnyAsync(x => x.SupplierId == id, cancellationToken);
    }
}
