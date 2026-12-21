using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Features.Customers.Queries.FindLegalEntity;
using Counterparties.Application.Features.Customers.Queries.GetCustomersByTaxIds;
using Counterparties.Contracts.Customers.LegalEntities;
using Mediator;

namespace Counterparties.Infrastructure.Contracts.Customers;

/// <summary>Clients' legal entities for other modules through the Counterparties customer queries (CP-004).</summary>
internal sealed class CustomerLegalEntityDirectory(ISender sender) : ICustomerLegalEntityDirectory
{
    public async Task<CustomerLegalEntityInfo?> FindAsync(Guid legalEntityId, CancellationToken cancellationToken) =>
        legalEntityId == Guid.Empty || await sender.Send(new FindLegalEntityQuery(new CustomerLegalEntityId(legalEntityId)),
            cancellationToken) is not { } row
            ? null
            : new CustomerLegalEntityInfo(row.Id, row.CustomerId, row.CustomerPublicId, row.Name, row.TaxCode);

    public async Task<IReadOnlyList<CustomerTaxCodeMatch>> FindByTaxCodesAsync(IReadOnlyCollection<string> taxCodes,
        CancellationToken cancellationToken) =>
        taxCodes.Count == 0
            ? []
            : (await sender.Send(new GetCustomersByTaxIdsQuery(taxCodes), cancellationToken))
                .Select(x => new CustomerTaxCodeMatch(x.PublicId, x.DisplayName, x.Active, x.LegalEntityId, x.LegalEntityName,
                    x.TaxCode)).ToArray();
}
