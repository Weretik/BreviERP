namespace ManagerPayroll.Application.Features.Months.Queries.GetPayrollMonth;

/// <summary>A manager's row: from the payout when paid (R-07), else counted from the deals as they are now.</summary>
internal static class SalaryRows
{
    public static ManagerSalaryDto Paid(UserId userId, SavedPayout payout, bool? expenseActive) => new(userId.Value,
        payout.ManagerName, payout.WorkDays, payout.WorkedDays, payout.CommissionPercent, payout.FixedAmount,
        payout.SalesTotal, payout.RetroBonusTotal, payout.SalesTotal - payout.RetroBonusTotal, payout.Commission,
        payout.FixedPart, payout.Amount,
        new SalaryPayoutDto(payout.Id.Value, payout.PaidOn, payout.PaidAt, payout.PaidBy, payout.Amount,
            expenseActive switch
            {
                null => PayoutExpenseState.Pending,
                true => PayoutExpenseState.Recorded,
                false => PayoutExpenseState.Voided
            }),
        payout.Deals);

    public static ManagerSalaryDto Counted(PayrollManager manager, SalaryCalculation salary) => new(manager.Id.Value,
        manager.Name, salary.Days.WorkDays, salary.Days.WorkedDays, salary.Rates.CommissionPercent,
        salary.Rates.FixedAmount, salary.SalesTotal, salary.RetroBonusTotal, salary.Base, salary.Commission,
        salary.FixedPart, salary.Amount, null,
        salary.Lines.Select(x => new SalaryDealDto(x.Deal.Id.Value, x.Deal.Title, x.Deal.CustomerName, x.Deal.OpenedOn,
            x.Deal.PrepaidOn, x.Deal.Total, x.Deal.RetroBonus, x.Deal.Base, x.Accrual)).ToArray());
}
