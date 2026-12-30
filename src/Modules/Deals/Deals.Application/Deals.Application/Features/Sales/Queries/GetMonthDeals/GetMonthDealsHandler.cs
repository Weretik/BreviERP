using Deals.Application.Abstractions.Identity;
using Deals.Application.Features.Sales.Shared;
using Deals.Contracts.Sales;
using Deals.Domain.Sales;

namespace Deals.Application.Features.Sales.Queries.GetMonthDeals;

public sealed class GetMonthDealsHandler(IDealsDbContext db, IDealStaffLookup staff)
    : IQueryHandler<GetMonthDealsQuery, Result<IReadOnlyList<MonthDeal>>>
{
    public async ValueTask<Result<IReadOnlyList<MonthDeal>>> Handle(GetMonthDealsQuery query,
        CancellationToken cancellationToken)
    {
        var month = new SalesMonth(query.Year, query.Month);
        DateTimeOffset start = month.Start, end = month.End;
        var rows = await db.Deals.AsNoTracking().Where(x => x.OpenedAt >= start && x.OpenedAt < end)
            .OrderBy(x => x.OpenedAt).ThenBy(x => x.Id)
            .Select(DealSaleRow.Projection).ToListAsync(cancellationToken);
        var people = new SalesPeople(await staff.ListAsync(cancellationToken));
        return Result.Success<IReadOnlyList<MonthDeal>>(rows.Select(x => new MonthDeal(x.Id.Value, x.Title,
            x.CustomerName, people.UserIdOf(x), x.ResponsibleName, x.OpenedOn, x.PrepaidOn, x.Total, x.RetroBonus,
            x.Currency, Reason(x.Exclusion))).ToArray());
    }

    private static MonthDealExclusion? Reason(DealSaleExclusion? exclusion) => exclusion switch
    {
        null => null,
        DealSaleExclusion.NoPrepayment => MonthDealExclusion.NoPrepayment,
        DealSaleExclusion.Failed => MonthDealExclusion.Failed,
        DealSaleExclusion.Currency => MonthDealExclusion.Currency,
        _ => throw new InvalidOperationException($"Unknown reason {exclusion}.")
    };
}
