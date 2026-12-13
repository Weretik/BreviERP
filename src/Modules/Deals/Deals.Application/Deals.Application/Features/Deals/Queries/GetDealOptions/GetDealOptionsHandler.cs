using System.Linq.Expressions;

namespace Deals.Application.Features.Deals.Queries.GetDealOptions;

/// <summary>Three <c>SELECT DISTINCT</c> reads without tracking; the stage one runs on its (StageName, OpenedAt) index.</summary>
public sealed class GetDealOptionsHandler(IDealsDbContext db) : IQueryHandler<GetDealOptionsQuery, Result<DealOptionsDto>>
{
    public async ValueTask<Result<DealOptionsDto>> Handle(GetDealOptionsQuery query, CancellationToken cancellationToken)
    {
        var responsible = await NamesAsync(x => x.ResponsibleName, cancellationToken);
        var funnels = await NamesAsync(x => x.FunnelName, cancellationToken);
        var stages = await NamesAsync(x => x.StageName, cancellationToken);
        return Result.Success(new DealOptionsDto(responsible, funnels, stages));
    }

    private async Task<IReadOnlyList<string>> NamesAsync(Expression<Func<Deal, string?>> column,
        CancellationToken cancellationToken) =>
        (await db.Deals.AsNoTracking().Select(column).Where(x => x != null).Distinct().OrderBy(x => x)
            .Take(GetDealOptionsQuery.MaxNames).ToListAsync(cancellationToken))!;
}
