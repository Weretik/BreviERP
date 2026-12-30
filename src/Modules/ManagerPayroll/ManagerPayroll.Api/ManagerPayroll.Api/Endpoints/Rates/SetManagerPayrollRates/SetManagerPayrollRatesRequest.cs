namespace ManagerPayroll.Api.Endpoints.Rates.SetManagerPayrollRates;

/// <param name="FromMonth">The first month (yyyy-MM) the rates apply to.</param>
/// <param name="CommissionPercent">Percent of the sales without the retro bonus.</param>
/// <param name="FixedAmount">UAH for a full month.</param>
public sealed record SetManagerPayrollRatesRequest(string FromMonth, decimal CommissionPercent, decimal FixedAmount);
