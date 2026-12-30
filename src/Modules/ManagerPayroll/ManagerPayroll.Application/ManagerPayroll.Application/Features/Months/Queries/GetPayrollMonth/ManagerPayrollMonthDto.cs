using System.Text.Json.Serialization;

namespace ManagerPayroll.Application.Features.Months.Queries.GetPayrollMonth;

/// <summary>The managers' salary of a month in UAH; a paid manager is shown as paid, not as the deals are now.</summary>
/// <param name="WorkDays">Working days of the month as set, or Monday–Friday.</param>
/// <param name="CommissionPercent">The rate in force this month; a paid manager has the rate of the payout.</param>
/// <param name="ToPay">Accrued to managers not paid yet.</param>
public sealed record ManagerPayrollMonthDto(
    string Month,
    int WorkDays,
    decimal CommissionPercent,
    decimal FixedAmount,
    decimal Accrued,
    decimal Paid,
    decimal ToPay,
    IReadOnlyList<ManagerSalaryDto> Managers,
    IReadOnlyList<LeftOutDealDto> LeftOut);

/// <summary>One manager: sales before deductions, the base without the retro bonus, the percent, the fixed part and the sum.</summary>
public sealed record ManagerSalaryDto(
    int UserId,
    string Name,
    int WorkDays,
    int WorkedDays,
    decimal CommissionPercent,
    decimal FixedAmount,
    decimal SalesTotal,
    decimal RetroBonusTotal,
    decimal Base,
    decimal Commission,
    decimal FixedPart,
    decimal Accrued,
    SalaryPayoutDto? Payout,
    IReadOnlyList<SalaryDealDto> Deals);

public sealed record SalaryDealDto(
    Guid DealId,
    string Title,
    string? CustomerName,
    DateOnly OpenedOn,
    DateOnly PrepaidOn,
    decimal Total,
    decimal RetroBonus,
    decimal Base,
    decimal Accrual);

public sealed record SalaryPayoutDto(Guid Id, DateOnly PaidOn, DateTimeOffset PaidAt, string PaidBy, decimal Amount,
    PayoutExpenseState Expense);

/// <summary>The payout's expense in «Бухгалтерія» (R-09).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PayoutExpenseState>))]
public enum PayoutExpenseState
{
    /// <summary>Not written yet; the outbox tries again.</summary>
    Pending,
    Recorded,

    /// <summary>Voided by hand in «Бухгалтерія»; the payout stays.</summary>
    Voided
}

/// <summary>A deal of the month in nobody's salary now, with the reason (R-08).</summary>
public sealed record LeftOutDealDto(
    Guid DealId,
    string Title,
    string? CustomerName,
    string? ManagerName,
    DateOnly OpenedOn,
    DateOnly? PrepaidOn,
    decimal Base,
    LeftOutReason Reason);
