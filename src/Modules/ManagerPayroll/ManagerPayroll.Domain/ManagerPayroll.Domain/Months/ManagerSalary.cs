using ManagerPayroll.Domain.Calculation;
using ManagerPayroll.Domain.Months.Payouts;

namespace ManagerPayroll.Domain.Months;

/// <summary>
/// One manager in a salary month, a part of <see cref="PayrollMonth"/>: the days worked and the payout. There is a row only
/// when something was typed or paid.
/// </summary>
public sealed class ManagerSalary
{
    private ManagerSalary()
    {
    }

    internal ManagerSalary(ManagerSalaryId id, UserId userId)
    {
        Id = id;
        UserId = userId;
    }

    public ManagerSalaryId Id { get; private set; }
    public UserId UserId { get; private set; }

    /// <summary>Null means every working day of the month.</summary>
    public int? WorkedDays { get; private set; }

    public SalaryPayout? Payout { get; private set; }
    public bool IsPaid => Payout is not null;

    internal bool SetWorkedDays(int? days)
    {
        if (WorkedDays == days) return false;
        WorkedDays = days;
        return true;
    }

    internal void Pay(SalaryPayout payout) => Payout = payout;

    internal void Unpay() => Payout = null;
}
