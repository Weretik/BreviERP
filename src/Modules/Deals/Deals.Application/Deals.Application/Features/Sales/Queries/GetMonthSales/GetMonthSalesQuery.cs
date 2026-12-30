namespace Deals.Application.Features.Sales.Queries.GetMonthSales;

/// <summary>«Продажі за місяць» of «Робочий стіл» (DEAL-004 R-05); <paramref name="Month"/> is <c>yyyy-MM</c>.</summary>
public sealed record GetMonthSalesQuery(string Month) : IQuery<Result<MonthSalesDto>>;
