using Crm.Application.Abstractions.Customers.Leads;
using Crm.Application.Abstractions.Leads;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;
using Crm.Application.Features.Leads.Shared.Converting;
using Crm.Domain.Leads.Identifiers;

namespace Crm.Application.Features.Leads.Queries.GetLeadClientMatches;

public sealed class GetLeadClientMatchesHandler(ILeadStore store, ILeadClients clients, LeadResponsible responsible)
    : IQueryHandler<GetLeadClientMatchesQuery, Result<LeadClientMatchesResponse>>
{
    public async ValueTask<Result<LeadClientMatchesResponse>> Handle(GetLeadClientMatchesQuery query,
        CancellationToken cancellationToken)
    {
        var lead = await store.Leads.AsNoTracking().SingleOrDefaultAsync(x => x.Id == new LeadId(query.Id), cancellationToken);
        if (lead is null) return Result.NotFound(LeadMessages.NotFound);
        var search = LeadClientSearch.Of(lead, query.TaxCode);
        var matches = await clients.FindMatchesAsync(search, cancellationToken);
        return Result.Success(new LeadClientMatchesResponse(
            matches.Select(x => new LeadClientMatchResponse(x.PublicId, x.Name, x.TaxCode, x.ResponsibleName, x.Active,
                x.IsSame || x.HasLead, x.Reasons.Select(r => r.ToString()).ToArray())).ToArray(),
            await responsible.IsNeededAsync(lead, cancellationToken),
            search.Contacts.Phones,
            search.Contacts.Emails));
    }
}
