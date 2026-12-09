using Counterparties.Contracts.Suppliers;
using Counterparties.Domain.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Queries.GetSupplierByName;

internal sealed class SupplierByNameInfoSpec : SingleResultSpecification<Supplier, SupplierInfo>
{
    public SupplierByNameInfoSpec(string name)
    {
        Query.AsNoTracking().Where(x => x.Name == name);
        Query.Select(x => new SupplierInfo(x.Id.Value, x.Name, x.IsActive, x.KeepinCrmId));
    }
}
