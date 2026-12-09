namespace Deals.Application.Features.Deals.Queries.GetDeal;

/// <summary>Reads one deal and its lines without tracking, as a projection (database rules 1).</summary>
public sealed class GetDealHandler(IDealsDbContext db) : IQueryHandler<GetDealQuery, Result<DealDetailDto>>
{
    public async ValueTask<Result<DealDetailDto>> Handle(GetDealQuery query, CancellationToken cancellationToken)
    {
        var id = new DealId(query.Id);
        var row = await db.Deals.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id, x.Title, x.CustomerPublicId, x.CustomerName, x.ResponsibleName, x.FunnelName, x.StageName,
                x.Total.Amount, x.Total.Currency, x.Comment, x.Result, x.OpenedAt, x.ClosedAt, x.KeepinCrmAgreementId,
                x.KeepinCrmUpdatedAt, x.CreatedAt, x.UpdatedAt,
                Lines = x.Lines.OrderBy(l => l.Position)
                    .Select(l => new DealLineDto(l.Position, l.Title, l.Sku, l.Quantity, l.Price, l.Total)).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (row is null) return DealErrors.NotFound.ToResult<DealDetailDto>();

        return Result.Success(new DealDetailDto(row.Id.Value, row.Title, row.CustomerPublicId, row.CustomerName,
            row.ResponsibleName, row.FunnelName, row.StageName, row.Amount, row.Currency, row.Comment, row.Result,
            row.OpenedAt, row.ClosedAt, row.KeepinCrmAgreementId?.Value, row.KeepinCrmUpdatedAt, row.CreatedAt,
            row.UpdatedAt, row.Lines));
    }
}
