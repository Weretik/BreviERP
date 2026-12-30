namespace Deals.Domain.Sales;

/// <summary>Why a deal is not a sale (DEAL-004 R-03).</summary>
public enum DealSaleExclusion
{
    NoPrepayment = 1,
    Failed = 2,
    Currency = 3
}
