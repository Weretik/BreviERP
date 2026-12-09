using SupplierEntity = Counterparties.Domain.Suppliers.Supplier;

namespace Counterparties.Application.Features.Suppliers.Commands.CreateSupplier.Specs;

public sealed class SupplierByNameSpec : Specification<SupplierEntity>
{
    public SupplierByNameSpec(string name)
    {
        Query.Where(x => x.Name == name);
    }
}
