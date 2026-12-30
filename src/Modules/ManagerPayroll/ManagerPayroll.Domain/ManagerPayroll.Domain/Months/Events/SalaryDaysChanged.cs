using ManagerPayroll.Domain.Calculation;

namespace ManagerPayroll.Domain.Months.Events;

/// <summary>The working days of a month or the days managers worked changed (MPAY-001 R-12).</summary>
public sealed record SalaryDaysChanged(
    PayrollPeriod Period,
    int WorkDaysBefore,
    int WorkDays,
    IReadOnlyList<WorkedDaysChange> Managers) : IDomainEvent;

/// <summary>Days worked before and after; null means the whole month.</summary>
public readonly record struct WorkedDaysChange(UserId UserId, int? Before, int? After);
