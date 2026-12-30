using Crm.Application.Abstractions.Leads;
using Crm.Application.Features.Leads.Shared.Emails;

namespace Crm.Application.Features.Leads.Queries.GetCustomerLeadEmails;

public sealed class GetCustomerLeadEmailsHandler(ILeadStore store)
    : IQueryHandler<GetCustomerLeadEmailsQuery, IReadOnlyList<LeadEmailRow>>
{
    public async ValueTask<IReadOnlyList<LeadEmailRow>> Handle(GetCustomerLeadEmailsQuery query,
        CancellationToken cancellationToken)
    {
        var publicIds = query.CustomerPublicIds.Select(x => (Guid?)x).ToList();
        var keepinIds = query.KeepinIds.Select(x => long.TryParse(x, CultureInfo.InvariantCulture, out var id) ? id : 0)
            .Where(x => x > 0).Select(x => (long?)x).ToList();
        return await store.Leads.AsNoTracking()
            .Where(x => publicIds.Contains(x.ConvertedCustomerPublicId) || keepinIds.Contains(x.KeepinCrmClientId))
            .Select(LeadEmailRow.Projection).ToListAsync(cancellationToken);
    }
}
