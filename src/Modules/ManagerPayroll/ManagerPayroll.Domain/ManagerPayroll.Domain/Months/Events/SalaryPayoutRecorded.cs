using ManagerPayroll.Domain.Calculation;
using ManagerPayroll.Domain.Months.Payouts;

namespace ManagerPayroll.Domain.Months.Events;

/// <summary>A manager's salary was marked as paid, or its payout was cancelled (MPAY-001 R-12).</summary>
public sealed record SalaryPayoutRecorded(
    PayrollPeriod Period,
    SalaryPayoutId PayoutId,
    string ManagerName,
    decimal Amount,
    DateOnly PaidOn,
    bool Cancelled) : IDomainEvent;
