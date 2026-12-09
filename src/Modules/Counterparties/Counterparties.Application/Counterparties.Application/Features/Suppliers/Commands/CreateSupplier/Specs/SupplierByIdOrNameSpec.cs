using BuildingBlocks.Domain.Identifiers.ReferenceData;
using SupplierEntity = Counterparties.Domain.Suppliers.Supplier;
using Counterparties.Domain.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Commands.CreateSupplier.Specs;

public sealed class SupplierByIdOrNameSpec : Specification<SupplierEntity>
{
    public SupplierByIdOrNameSpec(int id, string name)
    {
        Query.Where(x => x.Id == new SupplierId(id) || x.Name == name);
    }
}
