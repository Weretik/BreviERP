using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Specs;

/// <summary>One page of a client's history lines, newest first, on the (CustomerId, OccurredAt, Id) index.</summary>
internal sealed class CustomerHistoryPageSpec : Specification<CustomerChange>
{
    public CustomerHistoryPageSpec(CustomerId customerId, int page, int pageSize)
    {
        Query.AsNoTracking().Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize);
    }
}
