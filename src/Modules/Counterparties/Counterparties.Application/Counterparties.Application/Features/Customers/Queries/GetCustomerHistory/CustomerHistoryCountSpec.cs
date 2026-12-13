using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerHistory;

internal sealed class CustomerHistoryCountSpec : Specification<CustomerChange>
{
    public CustomerHistoryCountSpec(CustomerId customerId) => Query.Where(x => x.CustomerId == customerId);
}
