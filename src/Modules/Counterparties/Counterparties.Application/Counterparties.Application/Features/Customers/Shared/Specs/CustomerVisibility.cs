using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Shared.Specs;

/// <summary>Resolves the client a card tab reads, with the card's access rule (CP-002 R-07).</summary>
public static class CustomerVisibility
{
    public static async Task<CustomerId?> FindAsync(ICustomerReadRepository customers, Guid publicId, CustomerActor actor,
        CancellationToken cancellationToken) =>
        actor.UserId <= 0 ? null : await customers.FirstOrDefaultAsync(new VisibleCustomerIdSpec(publicId, actor), cancellationToken);
}
