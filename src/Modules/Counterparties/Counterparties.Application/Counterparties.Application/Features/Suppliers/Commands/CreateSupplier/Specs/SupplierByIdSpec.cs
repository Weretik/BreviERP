using BuildingBlocks.Domain.Identifiers.ReferenceData;
using SupplierEntity = Counterparties.Domain.Suppliers.Supplier;
using Counterparties.Domain.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Commands.CreateSupplier.Specs;

public sealed class SupplierByIdSpec : Specification<SupplierEntity>
{
    public SupplierByIdSpec(int id)
    {
        Query.Where(x => x.Id == new SupplierId(id));
    }
}
