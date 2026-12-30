using Crm.Domain.Leads.Identifiers;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;
using Crm.Application.Features.Leads.Shared.Calling;
using Crm.Application.Features.Leads.Shared.Persistence;
using Crm.Application.Abstractions.Customers.Leads;
using Crm.Application.Abstractions.Leads;
using Crm.Application.Features.Leads.Shared.Converting;

namespace Crm.Application.Features.Leads.Queries.GetLead;

public sealed class GetLeadHandler(ILeadStore store, ILeadClients clients, TimeProvider clock)
    : IQueryHandler<GetLeadQuery, Result<LeadDetailResponse>>
{
    public async ValueTask<Result<LeadDetailResponse>> Handle(GetLeadQuery query, CancellationToken cancellationToken)
    {
        var lead = await store.Leads.AsNoTracking().Include(x => x.Calls).AsSplitQuery()
            .SingleOrDefaultAsync(x => x.Id == new LeadId(query.Id), cancellationToken);
        if (lead is null) return Result.NotFound(LeadMessages.NotFound);
        var detail = await store.DetailAsync(lead, clock.GetUtcNow(), cancellationToken);
        return Result.Success(await clients.WithCurrentClientAsync(detail, cancellationToken));
    }
}
