using ManagerPayroll.Application.Abstractions;
using ManagerPayroll.Domain.Calculation;
using ManagerPayroll.Domain.Months;
using ManagerPayroll.Domain.Months.Payouts;
using Microsoft.EntityFrameworkCore;

namespace ManagerPayroll.Infrastructure.Persistence.Repositories;

/// <summary>Salary months with managers, payouts and their deals, tracked; the handler saves.</summary>
internal sealed class PayrollMonthRepository(ManagerPayrollDbContext db) : IPayrollMonthRepository
{
    public Task<PayrollMonth?> FindAsync(PayrollPeriod period, CancellationToken cancellationToken) =>
        Whole.SingleOrDefaultAsync(x => x.Period == period, cancellationToken);

    public Task<PayrollMonth?> FindByPayoutAsync(SalaryPayoutId payoutId, CancellationToken cancellationToken) =>
        Whole.SingleOrDefaultAsync(x => x.Salaries.Any(s => s.Payout != null && s.Payout.Id == payoutId), cancellationToken);

    public void Add(PayrollMonth month) => db.Months.Add(month);

    private IQueryable<PayrollMonth> Whole => db.Months.Include(x => x.Salaries).ThenInclude(x => x.Payout!)
        .ThenInclude(x => x.Deals).AsSplitQuery();
}
