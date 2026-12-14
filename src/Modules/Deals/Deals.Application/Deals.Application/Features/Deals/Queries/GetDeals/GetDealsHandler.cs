namespace Deals.Application.Features.Deals.Queries.GetDeals;

/// <summary>
/// Reads without tracking and pages in SQL (database rules 1): stage and client are equality filters on indexed
/// columns, the search is one escaped <c>LIKE</c> per word on the trigram-indexed <c>SearchText</c> (title and client).
/// </summary>
public sealed class GetDealsHandler(IDealsDbContext db) : IQueryHandler<GetDealsQuery, Result<DealsPageDto>>
{
    public async ValueTask<Result<DealsPageDto>> Handle(GetDealsQuery query, CancellationToken cancellationToken)
    {
        var rows = db.Deals.AsNoTracking();
        var stage = Deal.Clean(query.Stage);
        if (stage is not null) rows = rows.Where(x => x.StageName == stage);
        if (query.CustomerId is { } customerId) rows = rows.Where(x => x.CustomerPublicId == customerId);
        rows = rows.WhereSearchText(query.Search);

        var total = await rows.CountAsync(cancellationToken);
        var page = await rows.OrderByDescending(x => x.OpenedAt).ThenByDescending(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(x => new
            {
                x.Id, x.Title, x.CustomerPublicId, x.CustomerName, x.ResponsibleUserId, x.ResponsibleName, x.FunnelName,
                x.StageName, x.Total.Amount, x.Total.Currency, x.RetroBonus, x.Result, x.OpenedAt, x.ClosedAt,
                x.KeepinCrmAgreementId
            })
            .ToListAsync(cancellationToken);
        var items = page.Select(x => new DealSummaryDto(x.Id.Value, x.Title, x.CustomerPublicId, x.CustomerName,
                x.ResponsibleUserId?.Value, x.ResponsibleName, x.FunnelName, x.StageName, x.Amount, x.Currency,
                x.RetroBonus, x.Amount - x.RetroBonus, x.Result, x.OpenedAt, x.ClosedAt, x.KeepinCrmAgreementId?.Value))
            .ToArray();
        return Result.Success(new DealsPageDto(items, query.Page, query.PageSize, total));
    }
}
