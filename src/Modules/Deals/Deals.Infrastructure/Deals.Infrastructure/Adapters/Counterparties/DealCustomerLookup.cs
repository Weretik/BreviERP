using Counterparties.Contracts.Customers;
using Deals.Application.Abstractions.Counterparties;

namespace Deals.Infrastructure.Adapters.Counterparties;

/// <summary>The client a deal picks (DEAL-002 D2), through <see cref="ICustomerDirectory.FindActiveAsync"/>.</summary>
internal sealed class DealCustomerLookup(ICustomerDirectory customers) : IDealCustomerLookup
{
    public async Task<DealCustomerMatch?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindActiveAsync(publicId, cancellationToken) is { } found
            ? new DealCustomerMatch(found.PublicId, found.DisplayName)
            : null;
}
