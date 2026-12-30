namespace ManagerPayroll.Domain.Calculation;

/// <summary>The rates every manager is paid by (MPAY-001 R-04): a percent of the base and a fixed amount for a full month.</summary>
public readonly record struct SalaryRates
{
    public const decimal MaxFixedAmount = 1_000_000m;

    private SalaryRates(decimal commissionPercent, decimal fixedAmount)
    {
        CommissionPercent = commissionPercent;
        FixedAmount = fixedAmount;
    }

    public decimal CommissionPercent { get; }
    public decimal FixedAmount { get; }

    /// <summary>What applies until the director saves other rates: 4 % and 2 000 грн.</summary>
    public static SalaryRates Default { get; } = new(4m, 2000m);

    public static DomainResult<SalaryRates> Create(decimal commissionPercent, decimal fixedAmount)
    {
        if (commissionPercent is < 0 or > 100) return SalaryErrors.Percent;
        if (fixedAmount is < 0 or > MaxFixedAmount) return SalaryErrors.FixedAmount;
        return new SalaryRates(decimal.Round(commissionPercent, 2, MidpointRounding.AwayFromZero),
            decimal.Round(fixedAmount, 2, MidpointRounding.AwayFromZero));
    }
}
