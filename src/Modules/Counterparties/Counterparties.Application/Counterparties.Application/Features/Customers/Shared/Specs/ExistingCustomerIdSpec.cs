using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Shared.Specs;

/// <summary>
/// The internal id of a client that exists and was not merged, for every staff member with access to «Контрагенти»
/// (CP-003 R-07: files of a client are shared by all managers, without the card's owner scope).
/// </summary>
public sealed class ExistingCustomerIdSpec : SingleResultSpecification<Customer, CustomerId?>
{
    public ExistingCustomerIdSpec(Guid publicId)
    {
        Query.AsNoTracking().Where(x => x.PublicId == publicId && x.MergedIntoId == null);
        Query.Select(x => (CustomerId?)x.Id);
    }
}
