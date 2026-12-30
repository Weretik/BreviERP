using Crm.Application.Abstractions.Leads;
using Crm.Application.Features.Leads.Shared.Emails;

namespace Crm.Application.Features.Leads.Queries.GetCustomerLeads;

public sealed class GetCustomerLeadsHandler(ILeadStore store)
    : IQueryHandler<GetCustomerLeadsQuery, IReadOnlyList<LeadEmailRow>>
{
    public async ValueTask<IReadOnlyList<LeadEmailRow>> Handle(GetCustomerLeadsQuery query,
        CancellationToken cancellationToken)
    {
        var keepinIds = query.KeepinIds.Select(x => long.TryParse(x, CultureInfo.InvariantCulture, out var id) ? id : 0)
            .Where(x => x > 0).Select(x => (long?)x).ToList();
        if (keepinIds.Count == 0) return [];
        return await store.Leads.AsNoTracking().Where(x => keepinIds.Contains(x.KeepinCrmClientId))
            .Select(LeadEmailRow.Projection).ToListAsync(cancellationToken);
    }
}
