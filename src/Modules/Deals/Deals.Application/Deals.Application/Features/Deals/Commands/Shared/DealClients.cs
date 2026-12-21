using BuildingBlocks.Domain.Identifiers.People;
using Deals.Application.Abstractions.Counterparties;

namespace Deals.Application.Features.Deals.Commands.Shared;

/// <summary>
/// The client of the form with the chosen legal entity: a new choice must be active and belong to the client; the same
/// client and the same entity keep the names the deal was saved with (DEAL-002 D2, CP-004 R-05).
/// </summary>
internal sealed class DealClients(IDealCustomerLookup customers)
{
    /// <param name="saved">The deal as it is saved; null for «Нова угода».</param>
    public async Task<DomainResult<DealCustomer>> ResolveAsync(DealInput input, Deal? saved,
        CancellationToken cancellationToken)
    {
        if (input.CustomerId is not { } customerId)
            return saved is null || input.LegalEntityId is not null
                ? DealErrors.CustomerRequired
                : DealCustomer.Create(null, saved.CustomerName);

        var name = saved?.CustomerName;
        if (saved is null || customerId != saved.CustomerPublicId)
        {
            if (await customers.FindActiveAsync(customerId, cancellationToken) is not { } customer)
                return DealErrors.CustomerNotFound;
            name = customer.Name.Length <= Deal.NameMaxLength ? customer.Name : customer.Name[..Deal.NameMaxLength];
        }

        if (input.LegalEntityId is not { } entityId) return DealCustomer.Create(customerId, name);
        var entity = await EntityAsync(customerId, entityId, saved, cancellationToken);
        return entity.IsFailure ? entity.Error! : DealCustomer.Create(customerId, name, entity.Value);
    }

    private async Task<DomainResult<DealLegalEntity>> EntityAsync(Guid customerId, Guid entityId, Deal? saved,
        CancellationToken cancellationToken)
    {
        if (saved?.LegalEntityId is { } kept && kept.Value == entityId && saved.CustomerPublicId == customerId)
            return DealLegalEntity.Create(kept, saved.LegalEntityName, saved.LegalEntityTaxCode);
        return await customers.FindLegalEntityAsync(customerId, entityId, cancellationToken) is { } found
            ? DealLegalEntity.Create(new CustomerLegalEntityId(found.Id), found.Name, found.TaxCode)
            : DealErrors.LegalEntityNotFound;
    }
}
