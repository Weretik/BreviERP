using Crm.Application.Abstractions.Leads;
using Crm.Application.Features.Leads.Shared.Emails;

namespace Crm.Application.Features.Leads.Queries.GetLeadEmails;

public sealed class GetLeadEmailsHandler(ILeadStore store) : IQueryHandler<GetLeadEmailsQuery, LeadEmailRow?>
{
    public async ValueTask<LeadEmailRow?> Handle(GetLeadEmailsQuery query, CancellationToken cancellationToken) =>
        await store.Leads.AsNoTracking().Where(x => x.Id == new LeadId(query.Id)).Select(LeadEmailRow.Projection)
            .SingleOrDefaultAsync(cancellationToken);
}
