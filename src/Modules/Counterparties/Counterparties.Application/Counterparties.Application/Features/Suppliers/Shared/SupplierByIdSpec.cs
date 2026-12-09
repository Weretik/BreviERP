using BuildingBlocks.Domain.Identifiers.ReferenceData;
using SupplierEntity = Counterparties.Domain.Suppliers.Supplier;
using Counterparties.Domain.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Shared;

/// <summary>The supplier with this id; shared by create (id taken?), update, Brevi fields and delete.</summary>

public sealed class SupplierByIdSpec : Specification<SupplierEntity>
{
    public SupplierByIdSpec(int id)
    {
        Query.Where(x => x.Id == new SupplierId(id));
    }
}
