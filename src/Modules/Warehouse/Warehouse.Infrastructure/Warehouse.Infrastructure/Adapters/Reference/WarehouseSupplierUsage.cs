using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Counterparties.Contracts.Suppliers;
using Microsoft.EntityFrameworkCore;
using Warehouse.Infrastructure.Persistence;

namespace Warehouse.Infrastructure.Adapters.Reference;

/// <summary>
/// The port Counterparties declares and Warehouse implements (ADR-0019, CP-001 R-04): a supplier that a «Склад тканин»
/// movement names is in use and is not deleted.
/// </summary>
internal sealed class WarehouseSupplierUsage(WarehouseDbContext db) : ISupplierUsageSource
{
    public Task<bool> IsUsedAsync(int supplierId, CancellationToken cancellationToken)
    {
        var id = new SupplierId(supplierId);
        return db.FabricMovements.AsNoTracking().AnyAsync(x => x.SupplierId == id, cancellationToken);
    }
}
