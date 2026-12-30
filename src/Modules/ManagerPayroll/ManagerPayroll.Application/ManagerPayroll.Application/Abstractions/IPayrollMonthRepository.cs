namespace ManagerPayroll.Application.Abstractions;

/// <summary>Salary months for commands, tracked with their managers and payouts; the handler saves.</summary>
public interface IPayrollMonthRepository
{
    Task<PayrollMonth?> FindAsync(PayrollPeriod period, CancellationToken cancellationToken);

    Task<PayrollMonth?> FindByPayoutAsync(SalaryPayoutId payoutId, CancellationToken cancellationToken);

    void Add(PayrollMonth month);
}
