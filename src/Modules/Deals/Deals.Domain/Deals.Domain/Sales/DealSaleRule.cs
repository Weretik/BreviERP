namespace Deals.Domain.Sales;

/// <summary>
/// The one rule of which deals count as sales (DEAL-004 D3, R-03), shared by «Продажі за місяць» and the managers' salary:
/// prepaid, not failed, in UAH. Open or closed, partly or fully paid does not matter.
/// </summary>
public static class DealSaleRule
{
    public const string Currency = "UAH";

    /// <summary>KeepinCRM's result of a lost deal, «Неуспішна».</summary>
    public const string Failed = "failed";

    /// <summary>Null when the deal is a sale; otherwise the first reason it is not.</summary>
    public static DealSaleExclusion? Exclusion(DateOnly? prepaidOn, string? result, string currency)
    {
        if (result == Failed) return DealSaleExclusion.Failed;
        if (currency != Currency) return DealSaleExclusion.Currency;
        return prepaidOn is null ? DealSaleExclusion.NoPrepayment : null;
    }
}
