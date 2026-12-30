using ManagerPayroll.Domain.Calculation;

namespace ManagerPayroll.Domain.Months.Payouts;

/// <summary>
/// A paid salary with a copy of everything it was counted from (MPAY-001 R-07), a part of <see cref="PayrollMonth"/>. It
/// never changes; cancelling removes it.
/// </summary>
public sealed class SalaryPayout
{
    private readonly List<PayoutDeal> _deals = [];

    private SalaryPayout()
    {
        ManagerName = PaidBy = RequestHash = string.Empty;
    }

    internal SalaryPayout(PayoutOrder order, SalaryCalculation salary, DateTimeOffset now)
    {
        Id = SalaryPayoutId.New(now);
        ManagerName = order.ManagerName;
        WorkDays = salary.Days.WorkDays;
        WorkedDays = salary.Days.WorkedDays;
        CommissionPercent = salary.Rates.CommissionPercent;
        FixedAmount = salary.Rates.FixedAmount;
        SalesTotal = salary.SalesTotal;
        RetroBonusTotal = salary.RetroBonusTotal;
        Commission = salary.Commission;
        FixedPart = salary.FixedPart;
        Amount = salary.Amount;
        PaidOn = order.PaidOn;
        PaidAt = now;
        PaidBy = order.PaidBy;
        RequestId = order.Request.Id;
        RequestHash = order.Request.Hash;
        _deals.AddRange(salary.Lines.Select(x => new PayoutDeal(PayoutDealId.New(now), x)));
    }

    public SalaryPayoutId Id { get; private set; }
    public string ManagerName { get; private set; }
    public int WorkDays { get; private set; }
    public int WorkedDays { get; private set; }
    public decimal CommissionPercent { get; private set; }
    public decimal FixedAmount { get; private set; }
    public decimal SalesTotal { get; private set; }
    public decimal RetroBonusTotal { get; private set; }
    public decimal Commission { get; private set; }
    public decimal FixedPart { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly PaidOn { get; private set; }
    public DateTimeOffset PaidAt { get; private set; }

    /// <summary>Who marked the payout, as «Бухгалтерія» records people: the e-mail.</summary>
    public string PaidBy { get; private set; }

    /// <summary>The <c>requestId</c> that made it; unique among payouts (idempotency rules 2).</summary>
    public Guid RequestId { get; private set; }

    public string RequestHash { get; private set; }
    public IReadOnlyList<PayoutDeal> Deals => _deals;
}
