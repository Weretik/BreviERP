using Deals.Application.Abstractions.Counterparties;
using Deals.Application.Features.Deals.Queries.Shared;

namespace Deals.Application.Features.Deals.Queries.GetCustomerDealTotals;

/// <summary>
/// Sums in SQL without tracking (REC-001 R-02, R-03, R-07): the client's deals as «Угоди» match them, in UAH, without
/// failed ones (result «Неуспішна»), split by the Kyiv start of the start date.
/// </summary>
public sealed class GetCustomerDealTotalsHandler(IDealsDbContext db, IDealCustomerLookup customers)
    : IQueryHandler<GetCustomerDealTotalsQuery, Result<CustomerDealTotalsDto>>
{
    public const string Currency = "UAH";
    public const string Failed = "failed";

    public async ValueTask<Result<CustomerDealTotalsDto>> Handle(GetCustomerDealTotalsQuery query,
        CancellationToken cancellationToken)
    {
        var rows = (await DealCustomerFilter.OfAsync(db.Deals.AsNoTracking(), customers, query.CustomerId,
                cancellationToken))
            .Where(x => x.Total.Currency == Currency && x.Result != Failed);
        var start = query.From is { } from ? DealPeriod.StartOf(from) : DateTimeOffset.MinValue;
        var sums = await rows.GroupBy(x => x.OpenedAt >= start)
            .Select(g => new { Counted = g.Key, Count = g.Count(), Amount = g.Sum(x => x.Total.Amount) })
            .ToListAsync(cancellationToken);
        var counted = sums.SingleOrDefault(x => x.Counted);
        var leftOut = sums.SingleOrDefault(x => !x.Counted);
        return new CustomerDealTotalsDto(counted?.Count ?? 0, counted?.Amount ?? 0m, leftOut?.Count ?? 0,
            leftOut?.Amount ?? 0m);
    }
}
