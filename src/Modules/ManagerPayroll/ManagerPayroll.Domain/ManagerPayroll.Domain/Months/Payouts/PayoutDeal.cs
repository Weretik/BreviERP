using ManagerPayroll.Domain.Calculation;

namespace ManagerPayroll.Domain.Months.Payouts;

/// <summary>
/// A paid deal as it was on the payday, a part of <see cref="SalaryPayout"/>; a deal is in one payout only, whatever the
/// month or manager (MPAY-001 R-01, R-07).
/// </summary>
public sealed class PayoutDeal
{
    private PayoutDeal()
    {
        Title = string.Empty;
    }

    internal PayoutDeal(PayoutDealId id, SalaryLine line)
    {
        Id = id;
        DealId = line.Deal.Id;
        Title = line.Deal.Title;
        CustomerName = line.Deal.CustomerName;
        OpenedOn = line.Deal.OpenedOn;
        PrepaidOn = line.Deal.PrepaidOn;
        Total = line.Deal.Total;
        RetroBonus = line.Deal.RetroBonus;
        Accrual = line.Accrual;
    }

    public PayoutDealId Id { get; private set; }
    public DealId DealId { get; private set; }
    public string Title { get; private set; }
    public string? CustomerName { get; private set; }
    public DateOnly OpenedOn { get; private set; }
    public DateOnly PrepaidOn { get; private set; }
    public decimal Total { get; private set; }
    public decimal RetroBonus { get; private set; }
    public decimal Accrual { get; private set; }
}
