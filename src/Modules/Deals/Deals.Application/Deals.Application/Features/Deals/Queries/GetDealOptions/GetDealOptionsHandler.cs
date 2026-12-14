using Deals.Application.Abstractions.Identity;

namespace Deals.Application.Features.Deals.Queries.GetDealOptions;

/// <summary>
/// Reads without tracking: one <c>SELECT DISTINCT</c> of funnels, the stage list by position, and the employees from
/// Identity through <see cref="IDealStaffLookup"/>.
/// </summary>
public sealed class GetDealOptionsHandler(IDealsDbContext db, IDealStaffLookup staff)
    : IQueryHandler<GetDealOptionsQuery, Result<DealOptionsDto>>
{
    public async ValueTask<Result<DealOptionsDto>> Handle(GetDealOptionsQuery query, CancellationToken cancellationToken)
    {
        var people = (await staff.ListAsync(cancellationToken))
            .Select(x => new DealResponsibleOptionDto(x.Id, x.Name)).ToArray();
        var funnels = await db.Deals.AsNoTracking().Select(x => x.FunnelName).Where(x => x != null).Distinct()
            .OrderBy(x => x).Take(GetDealOptionsQuery.MaxNames).ToListAsync(cancellationToken);
        var stages = await db.DealStages.AsNoTracking().OrderBy(x => x.Position).Select(x => x.Name)
            .ToListAsync(cancellationToken);
        return Result.Success(new DealOptionsDto(people, funnels!, stages));
    }
}
