using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Specs;

/// <summary>When the client was created and whether it came from KeepinCRM, for the card's first history line.</summary>
internal sealed class CustomerOriginSpec : SingleResultSpecification<Customer, CustomerOrigin>
{
    public CustomerOriginSpec(CustomerId customerId)
    {
        Query.AsNoTracking().Where(x => x.Id == customerId);
        Query.Select(x => new CustomerOrigin(x.CreatedAt,
            x.ExternalIdentities.Any(i => i.Source == KeepinCrmClientIdentity.Source)));
    }
}

public sealed record CustomerOrigin(DateTimeOffset CreatedAt, bool FromKeepinCrm);
