using Counterparties.Contracts.Customers;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Leads;

namespace Counterparties.Application.Features.Customers.Queries.GetLeadHolder;

internal sealed class LeadHolderSpec : SingleResultSpecification<Customer, CustomerRef>
{
    public LeadHolderSpec(string leadId)
    {
        Query.AsNoTracking().Where(x => x.MergedIntoId == null && x.ExternalIdentities.Any(i =>
            i.Source == LeadOrigin.Source && i.Type == LeadOrigin.Type && i.ExternalId == leadId));
        Query.Select(x => new CustomerRef(x.Id.Value, x.PublicId, x.DisplayName));
    }
}
