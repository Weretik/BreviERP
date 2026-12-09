using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Counterparties.Contracts.Suppliers;
using Reference.Infrastructure.Persistence;

namespace Reference.Infrastructure.Adapters.Counterparties;

/// <summary>
/// The port Counterparties declares and Reference implements (ADR-0019): fabrics and accessories that name the supplier.
/// Before CP-001 a foreign key deleted them with the supplier; now the supplier cannot be deleted while they use it.
/// </summary>
internal sealed class MaterialSupplierUsage(ReferenceDbContext db) : ISupplierUsageSource
{
    public async Task<bool> IsUsedAsync(int supplierId, CancellationToken cancellationToken)
    {
        var id = new SupplierId(supplierId);
        return await db.Fabrics.AsNoTracking().AnyAsync(x => x.ProviderId == id, cancellationToken)
               || await db.GarmentAccessories.AsNoTracking().AnyAsync(x => x.SupplierId == id, cancellationToken);
    }
}
