namespace ManagerPayroll.Application.Features.Rates.Commands.SetPayrollRates;

/// <summary>The rates of every manager from <paramref name="FromMonth"/> (<c>yyyy-MM</c>) on (MPAY-001 R-04).</summary>
public sealed record SetPayrollRatesCommand(string FromMonth, decimal CommissionPercent, decimal FixedAmount)
    : ICommand<Result>;
