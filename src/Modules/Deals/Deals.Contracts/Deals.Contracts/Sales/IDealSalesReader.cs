namespace Deals.Contracts.Sales;

/// <summary>Deals of a month for the managers' salary (DEAL-004 R-07), by the same rule as «Продажі за місяць».</summary>
public interface IDealSalesReader
{
    /// <summary>
    /// Every deal opened in the Kyiv month, oldest first, counted or not. A deal saved only with a KeepinCRM name carries
    /// the employee the name matches.
    /// </summary>
    Task<IReadOnlyList<MonthDeal>> ReadMonthAsync(int year, int month, CancellationToken cancellationToken);
}
