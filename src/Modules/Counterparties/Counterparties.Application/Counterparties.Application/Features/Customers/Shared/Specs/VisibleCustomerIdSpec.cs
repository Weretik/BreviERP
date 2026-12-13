using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Shared.Specs;

/// <summary>The internal id of a client the actor may open, as the card itself (owner scope for a Manager); else null.</summary>
public sealed class VisibleCustomerIdSpec : SingleResultSpecification<Customer, CustomerId?>
{
    public VisibleCustomerIdSpec(Guid publicId, CustomerActor actor)
    {
        Query.AsNoTracking().Where(x => x.PublicId == publicId && x.MergedIntoId == null
                                        && (actor.IsAdmin || x.OwnerId == new UserId(actor.UserId)));
        Query.Select(x => (CustomerId?)x.Id);
    }
}
