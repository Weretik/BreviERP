namespace Deals.Contracts.Sales;

/// <summary>Why a deal of the month is not a sale (DEAL-004 R-03).</summary>
public enum MonthDealExclusion
{
    NoPrepayment = 1,
    Failed = 2,
    Currency = 3
}
