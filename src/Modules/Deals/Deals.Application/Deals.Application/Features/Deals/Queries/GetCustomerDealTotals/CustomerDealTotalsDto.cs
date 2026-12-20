namespace Deals.Application.Features.Deals.Queries.GetCustomerDealTotals;

/// <summary>Deals in UAH opened on the start date or later (counted) and before it (left out): how many and their sum.</summary>
public sealed record CustomerDealTotalsDto(int Count, decimal Amount, int LeftOutCount, decimal LeftOutAmount);
