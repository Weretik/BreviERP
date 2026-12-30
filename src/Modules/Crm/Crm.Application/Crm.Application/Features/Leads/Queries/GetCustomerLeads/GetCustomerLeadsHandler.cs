using Crm.Application.Abstractions.Customers;
using Crm.Application.Abstractions.Leads;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Mapping;

namespace Crm.Application.Features.Leads.Queries.GetCustomerLeads;

public sealed class GetCustomerLeadsHandler(ILeadStore store, ICrmCustomerReader customers)
    : IQueryHandler<GetCustomerLeadsQuery, Result<IReadOnlyList<CustomerLeadResponse>>>
{
    /// <summary>A company has one lead, a merged card a few; the limit only keeps a broken card readable.</summary>
    private const int Limit = 50;

    public async ValueTask<Result<IReadOnlyList<CustomerLeadResponse>>> Handle(GetCustomerLeadsQuery query,
        CancellationToken cancellationToken)
    {
        var ids = (await customers.FindLinkedPublicIdsAsync(query.CustomerPublicId, cancellationToken))
            .Select(x => (Guid?)x).ToList();
        var leads = await store.Leads.AsNoTracking().Include(x => x.Calls).AsSplitQuery()
            .Where(x => ids.Contains(x.ConvertedCustomerPublicId))
            .OrderByDescending(x => x.ConvertedAt).ThenByDescending(x => x.Id).Take(Limit)
            .ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<CustomerLeadResponse>>(leads.Select(x => x.ToCustomerLead()).ToArray());
    }
}
