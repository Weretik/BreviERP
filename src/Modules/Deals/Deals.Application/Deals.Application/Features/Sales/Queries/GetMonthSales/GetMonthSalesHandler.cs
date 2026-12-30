using Deals.Application.Abstractions.Identity;
using Deals.Application.Features.Sales.Shared;
using Deals.Domain.Sales;

namespace Deals.Application.Features.Sales.Queries.GetMonthSales;

/// <summary>
/// One read of the year's prepaid deals without tracking (a filtered index), and the figures counted from those rows, so
/// the chart, the totals and the list always agree (DEAL-004 R-05).
/// </summary>
public sealed class GetMonthSalesHandler(IDealsDbContext db, IDealStaffLookup staff)
    : IQueryHandler<GetMonthSalesQuery, Result<MonthSalesDto>>
{
    public async ValueTask<Result<MonthSalesDto>> Handle(GetMonthSalesQuery query, CancellationToken cancellationToken)
    {
        if (!SalesMonth.TryParse(query.Month, out var month))
            return Result.Invalid(new ValidationError(nameof(query.Month), SalesMonth.Message));
        DateTimeOffset from = new SalesMonth(month.Year, 1).Start, to = new SalesMonth(month.Year, 12).End;
        var year = (await db.Deals.AsNoTracking()
                .Where(x => x.PrepaidOn != null && x.OpenedAt >= from && x.OpenedAt < to)
                .OrderByDescending(x => x.OpenedAt).ThenByDescending(x => x.Id)
                .Select(DealSaleRow.Projection).ToListAsync(cancellationToken))
            .Where(x => x.Exclusion is null).ToArray();
        var people = new SalesPeople(await staff.ListAsync(cancellationToken));
        var byMonth = year.ToLookup(x => SalesMonth.Of(x.OpenedOn));
        var sales = byMonth[month].ToArray();

        return Result.Success(new MonthSalesDto(month.ToString(), sales.Sum(x => x.Net), sales.Length,
            await CountWithoutPrepaymentAsync(month, cancellationToken),
            Managers(year, sales, people),
            Enumerable.Range(1, 12).Select(x => new SalesMonth(month.Year, x)).Select(x => Bar(x, byMonth[x], people)).ToArray(),
            sales.Select(x => new DealSaleDto(x.Id.Value, x.OpenedOn, x.Title, x.CustomerId, x.CustomerName,
                people.UserIdOf(x), people.NameOf(x), x.StageName, x.Net)).ToArray()));
    }

    /// <summary>The active managers and anyone else with a sale in the year; deals without a responsible come last.</summary>
    private static SalesManagerDto[] Managers(DealSaleRow[] year, DealSaleRow[] sales, SalesPeople people)
    {
        var figures = sales.ToLookup(people.UserIdOf);
        return people.Managers.Select(x => (UserId: (int?)x.Id, x.Name))
            .Concat(year.Select(x => (UserId: people.UserIdOf(x), Name: people.NameOf(x))))
            .DistinctBy(x => x.UserId)
            .OrderBy(x => x.UserId is null).ThenBy(x => x.Name, StringComparer.Ordinal)
            .Select(x => new SalesManagerDto(x.UserId, x.Name, figures[x.UserId].Sum(d => d.Net), figures[x.UserId].Count()))
            .ToArray();
    }

    private static SalesMonthDto Bar(SalesMonth month, IEnumerable<DealSaleRow> sales, SalesPeople people)
    {
        var parts = sales.GroupBy(people.UserIdOf)
            .Select(x => new SalesPartDto(x.Key, x.Sum(d => d.Net), x.Count())).ToArray();
        return new SalesMonthDto(month.ToString(), parts.Sum(x => x.Total), parts.Sum(x => x.Count), parts);
    }

    private async Task<int> CountWithoutPrepaymentAsync(SalesMonth month, CancellationToken cancellationToken)
    {
        DateTimeOffset start = month.Start, end = month.End;
        var rows = await db.Deals.AsNoTracking()
            .Where(x => x.PrepaidOn == null && x.OpenedAt >= start && x.OpenedAt < end)
            .Select(DealSaleRow.Projection).ToListAsync(cancellationToken);
        return rows.Count(x => x.Exclusion == DealSaleExclusion.NoPrepayment);
    }
}
