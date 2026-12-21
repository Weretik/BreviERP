using Counterparties.Contracts.Customers;
using Counterparties.Contracts.Customers.LegalEntities;
using Deals.Application.Abstractions.Counterparties;

namespace Deals.Infrastructure.Adapters.Counterparties;

/// <summary>
/// The client a deal picks (DEAL-002 D2) and the deals of a client card (CARD-001 R-04), through
/// <see cref="ICustomerDirectory"/>.
/// </summary>
internal sealed class DealCustomerLookup(ICustomerDirectory customers, ICustomerLegalEntityDirectory legalEntities) : IDealCustomerLookup
{
    public async Task<DealCustomerMatch?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindActiveAsync(publicId, cancellationToken) is { } found
            ? new DealCustomerMatch(found.PublicId, found.DisplayName)
            : null;

    public async Task<DealLegalEntityMatch?> FindLegalEntityAsync(Guid customerId, Guid legalEntityId,
        CancellationToken cancellationToken) =>
        await legalEntities.FindAsync(legalEntityId, cancellationToken) is { } found && found.CustomerPublicId == customerId
            ? new DealLegalEntityMatch(found.Id, found.Name, found.TaxCode)
            : null;

    public async Task<DealCustomerLink?> FindLinkAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindLinkKeysAsync(publicId, cancellationToken) is { } keys
            ? new DealCustomerLink(keys.PublicIds, keys.Names)
            : null;
}
