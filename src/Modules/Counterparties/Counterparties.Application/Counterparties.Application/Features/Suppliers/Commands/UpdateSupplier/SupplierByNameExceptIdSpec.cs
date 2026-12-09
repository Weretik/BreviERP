using BuildingBlocks.Domain.Identifiers.ReferenceData;
using SupplierEntity = Counterparties.Domain.Suppliers.Supplier;
using Counterparties.Domain.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Commands.UpdateSupplier;

public sealed class SupplierByNameExceptIdSpec : Specification<SupplierEntity>
{
    public SupplierByNameExceptIdSpec(int id, string name)
    {
        Query.Where(x => x.Id != new SupplierId(id) && x.Name == name);
    }
}
