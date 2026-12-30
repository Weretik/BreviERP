namespace ManagerPayroll.Application.Features.Rates.Queries.GetPayrollRates;

/// <summary>Every rate with the month it starts in, newest first; empty while the default rates apply.</summary>
public sealed record GetPayrollRatesQuery : IQuery<Result<IReadOnlyList<ManagerPayrollRatesDto>>>;

public sealed record ManagerPayrollRatesDto(string FromMonth, decimal CommissionPercent, decimal FixedAmount);
