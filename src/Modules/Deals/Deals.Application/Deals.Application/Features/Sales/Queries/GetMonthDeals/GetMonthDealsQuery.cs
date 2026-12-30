using Deals.Contracts.Sales;

namespace Deals.Application.Features.Sales.Queries.GetMonthDeals;

/// <summary>Every deal opened in the month and whether it is a sale, for the managers' salary (DEAL-004 R-07).</summary>
public sealed record GetMonthDealsQuery(int Year, int Month) : IQuery<Result<IReadOnlyList<MonthDeal>>>;
