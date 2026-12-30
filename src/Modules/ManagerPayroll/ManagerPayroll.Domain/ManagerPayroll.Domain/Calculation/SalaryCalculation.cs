namespace ManagerPayroll.Domain.Calculation;

/// <summary>A sale the salary is counted from; the base is its sum without the retro bonus.</summary>
public readonly record struct SalaryDeal(
    DealId Id,
    string Title,
    string? CustomerName,
    DateOnly OpenedOn,
    DateOnly PrepaidOn,
    decimal Total,
    decimal RetroBonus)
{
    public decimal Base => Total - RetroBonus;
}

/// <summary>A sale with what the manager gets for it.</summary>
public readonly record struct SalaryLine(SalaryDeal Deal, decimal Accrual);

/// <summary>
/// The salary of one manager for a month (MPAY-001 R-02, R-03): each deal's accrual is rounded to kopecks and the
/// commission is their sum, so the list always adds up to the total; the fixed part follows the days worked.
/// </summary>
public sealed class SalaryCalculation
{
    private SalaryCalculation(SalaryRates rates, SalaryDays days, IReadOnlyList<SalaryLine> lines)
    {
        Rates = rates;
        Days = days;
        Lines = lines;
        SalesTotal = lines.Sum(x => x.Deal.Total);
        RetroBonusTotal = lines.Sum(x => x.Deal.RetroBonus);
        Commission = lines.Sum(x => x.Accrual);
        FixedPart = Money(rates.FixedAmount * days.WorkedDays / days.WorkDays);
    }

    public SalaryRates Rates { get; }
    public SalaryDays Days { get; }
    public IReadOnlyList<SalaryLine> Lines { get; }

    /// <summary>The deals' sums before deductions.</summary>
    public decimal SalesTotal { get; }

    public decimal RetroBonusTotal { get; }
    public decimal Base => SalesTotal - RetroBonusTotal;
    public decimal Commission { get; }
    public decimal FixedPart { get; }
    public decimal Amount => Commission + FixedPart;

    public static SalaryCalculation Of(SalaryRates rates, SalaryDays days, IEnumerable<SalaryDeal> deals) =>
        new(rates, days, deals.Select(x => new SalaryLine(x, Money(x.Base * rates.CommissionPercent / 100m))).ToArray());

    private static decimal Money(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
