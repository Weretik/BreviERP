using Crm.Application.Features.Leads.Shared;
using Crm.Application.Abstractions.Tasks;

namespace Crm.Application.Features.Leads.Queries.GetLeadManagers;

public sealed class GetLeadManagersHandler(ITaskStaffReader staff)
    : IQueryHandler<GetLeadManagersQuery, Result<IReadOnlyList<LeadManagerResponse>>>
{
    public async ValueTask<Result<IReadOnlyList<LeadManagerResponse>>> Handle(GetLeadManagersQuery query,
        CancellationToken cancellationToken)
    {
        var managers = await staff.ListAssigneesAsync(cancellationToken);
        return Result.Success<IReadOnlyList<LeadManagerResponse>>(
            managers.Select(x => new LeadManagerResponse(x.UserId, x.Name)).ToArray());
    }
}
