using Deals.Contracts.Links;

namespace Deals.Application.Features.Deals.Queries.GetDealLinks;

/// <summary>
/// Asks every module that links records to deals (<see cref="IDealLinkCounter"/>, DEAL-003 D4) and keeps the kinds with
/// a count above zero. With no module registered the answer is empty and the admin sees a plain confirmation.
/// </summary>
public sealed class GetDealLinksHandler(IDealsDbContext db, IEnumerable<IDealLinkCounter> counters)
    : IQueryHandler<GetDealLinksQuery, Result<IReadOnlyList<DealLinkCount>>>
{
    public async ValueTask<Result<IReadOnlyList<DealLinkCount>>> Handle(GetDealLinksQuery query,
        CancellationToken cancellationToken)
    {
        var id = new DealId(query.Id);
        if (!await db.Deals.AsNoTracking().AnyAsync(x => x.Id == id, cancellationToken))
            return DealErrors.NotFound.ToResult<IReadOnlyList<DealLinkCount>>();

        var links = new List<DealLinkCount>();
        foreach (var counter in counters)
            links.AddRange((await counter.CountAsync(query.Id, cancellationToken)).Where(x => x.Count > 0));
        return Result.Success<IReadOnlyList<DealLinkCount>>(links);
    }
}
