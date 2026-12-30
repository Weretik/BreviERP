namespace ManagerPayroll.Application.Features.Months.Queries.GetPayrollMonth;

/// <summary>What is saved for a month: working days, and per manager the days worked and the payout as it was paid.</summary>
internal sealed record SavedSalaries(int WorkDays, IReadOnlyDictionary<UserId, SavedSalary> Managers)
{
    public static async Task<SavedSalaries> ReadAsync(IManagerPayrollDbContext db, PayrollPeriod period,
        CancellationToken cancellationToken)
    {
        var month = await db.Months.AsNoTracking().Where(x => x.Period == period)
            .Select(x => new
            {
                x.WorkDays,
                Managers = x.Salaries.Select(s => new SavedSalary(s.UserId, s.WorkedDays,
                    s.Payout == null ? null : new SavedPayout(s.Payout.Id, s.Payout.ManagerName, s.Payout.WorkDays,
                        s.Payout.WorkedDays, s.Payout.CommissionPercent, s.Payout.FixedAmount, s.Payout.SalesTotal,
                        s.Payout.RetroBonusTotal, s.Payout.Commission, s.Payout.FixedPart, s.Payout.Amount,
                        s.Payout.PaidOn, s.Payout.PaidAt, s.Payout.PaidBy,
                        s.Payout.Deals.OrderBy(d => d.OpenedOn).ThenBy(d => d.Id).Select(d => new SalaryDealDto(
                            d.DealId.Value, d.Title, d.CustomerName, d.OpenedOn, d.PrepaidOn, d.Total, d.RetroBonus,
                            d.Total - d.RetroBonus, d.Accrual)).ToList()))).ToList()
            })
            .AsSplitQuery().SingleOrDefaultAsync(cancellationToken);
        return month is null
            ? new SavedSalaries(period.DefaultWorkDays, new Dictionary<UserId, SavedSalary>())
            : new SavedSalaries(month.WorkDays, month.Managers.ToDictionary(x => x.UserId));
    }
}

internal sealed record SavedSalary(UserId UserId, int? WorkedDays, SavedPayout? Payout);

internal sealed record SavedPayout(SalaryPayoutId Id, string ManagerName, int WorkDays, int WorkedDays,
    decimal CommissionPercent, decimal FixedAmount, decimal SalesTotal, decimal RetroBonusTotal, decimal Commission,
    decimal FixedPart, decimal Amount, DateOnly PaidOn, DateTimeOffset PaidAt, string PaidBy,
    IReadOnlyList<SalaryDealDto> Deals);
