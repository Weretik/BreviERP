using CatalogImport.Execution;
using CatalogImport.Planning;
using Counterparties.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Reference.Infrastructure.Persistence;

namespace CatalogImport.Persistence;

public sealed class ReferenceCatalogWriter(ReferenceDbContext db, CounterpartiesDbContext counterparties,
    SourceMappingWriter mappings)
{
    public async Task<ReferenceImportResult> WriteAsync(CatalogImportPlan plan, CatalogImportReport report,
        CancellationToken cancellationToken)
    {
        var suppliers = new SupplierCatalogImporter(counterparties, mappings, report,
            await counterparties.Suppliers.ToListAsync(cancellationToken));
        suppliers.Import(plan.Snapshot);
        var result = new ReferenceImportResult
        {
            Fabrics = await new FabricCatalogImporter(db, mappings, suppliers, report).ImportAsync(plan.Snapshot, cancellationToken),
            Accessories = await new AccessoryCatalogImporter(db, mappings, suppliers, report).ImportAsync(plan.Snapshot, cancellationToken),
            Operations = await new OperationCatalogImporter(db, mappings, report).ImportAsync(plan, cancellationToken)
        };
        foreach (var row in plan.Ppe)
            suppliers.Resolve(row.Text(5));
        foreach (var (name, id) in suppliers.Resolved)
            result.Suppliers.Add(name, id);
        await counterparties.SaveChangesAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        report.References = new Dictionary<string, int>
        {
            ["suppliers"] = result.Suppliers.Count,
            ["fabrics"] = result.Fabrics.Count,
            ["accessories"] = result.Accessories.Count,
            ["operations"] = result.Operations.Count
        };
        return result;
    }
}

