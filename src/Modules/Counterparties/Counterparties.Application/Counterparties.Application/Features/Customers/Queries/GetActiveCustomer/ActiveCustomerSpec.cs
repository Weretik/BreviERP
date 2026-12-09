using Counterparties.Contracts.Customers;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetActiveCustomer;

internal sealed class ActiveCustomerSpec : SingleResultSpecification<Customer, CustomerRef>
{
    public ActiveCustomerSpec(Guid publicId)
    {
        Query.AsNoTracking().Where(x => x.PublicId == publicId && x.Active && x.MergedIntoId == null);
        Query.Select(x => new CustomerRef(x.Id.Value, x.PublicId, x.DisplayName));
    }
}
