using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Specs;

/// <summary>A client's history lines; with <paramref name="action"/>, only those of that action.</summary>
internal sealed class CustomerHistoryCountSpec : Specification<CustomerChange>
{
    public CustomerHistoryCountSpec(CustomerId customerId, string? action = null)
    {
        Query.Where(x => x.CustomerId == customerId);
        if (action is not null) Query.Where(x => x.Action == action);
    }
}
