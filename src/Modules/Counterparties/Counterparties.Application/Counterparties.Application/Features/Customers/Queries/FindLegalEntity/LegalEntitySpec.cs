using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.FindLegalEntity;

internal sealed class LegalEntitySpec : SingleResultSpecification<Customer, LegalEntityRow>
{
    public LegalEntitySpec(CustomerLegalEntityId id)
    {
        Query.AsNoTracking().Where(x => x.MergedIntoId == null && x.LegalEntities.Any(e => e.Id == id));
        Query.Select(x => x.LegalEntities.Where(e => e.Id == id)
            .Select(e => new LegalEntityRow(e.Id.Value, x.Id.Value, x.PublicId, e.Name, e.TaxCode)).First());
    }
}
