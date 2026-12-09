using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Catalog.Infrastructure.Persistence;
using Catalog.Infrastructure.Persistence.Configurations.Pricing.PpeSupplierPrices;
using Counterparties.Contracts.Suppliers;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Adapters.Reference;

/// <summary>
/// The port Counterparties declares and Catalog implements (ADR-0019, CP-001 R-04): a supplier that a PPE product, a
/// product's supplier offer or an «Імпорт цін» source names is in use and is not deleted.
/// </summary>
internal sealed class CatalogSupplierUsage(CatalogDbContext dbContext) : ISupplierUsageSource
{
    public async Task<bool> IsUsedAsync(int supplierId, CancellationToken cancellationToken)
    {
        var id = new SupplierId(supplierId);
        return await dbContext.Products.AsNoTracking().AnyAsync(x =>
                   x.PpeDetails != null && x.PpeDetails.SupplierId == id ||
                   x.CatalogProfile != null && x.CatalogProfile.SupplierId == id, cancellationToken)
               || await dbContext.Set<PpePriceSourceSettingsRecord>().AsNoTracking()
                   .AnyAsync(x => x.SupplierId == supplierId, cancellationToken);
    }
}
