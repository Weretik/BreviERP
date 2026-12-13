namespace Deals.Application.Features.Deals.Queries.GetDeal;

/// <summary>Reads one deal and its lines without tracking, as a projection (database rules 1).</summary>
public sealed class GetDealHandler(IDealsDbContext db) : IQueryHandler<GetDealQuery, Result<DealDetailDto>>
{
    public async ValueTask<Result<DealDetailDto>> Handle(GetDealQuery query, CancellationToken cancellationToken)
    {
        var card = await DealCards.ReadAsync(db, new DealId(query.Id), cancellationToken);
        return card is null ? DealErrors.NotFound.ToResult<DealDetailDto>() : Result.Success(card);
    }
}
