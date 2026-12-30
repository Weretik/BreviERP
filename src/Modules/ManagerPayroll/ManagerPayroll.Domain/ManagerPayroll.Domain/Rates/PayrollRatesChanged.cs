using ManagerPayroll.Domain.Calculation;

namespace ManagerPayroll.Domain.Rates;

/// <summary>The rates from a month on were set or changed (MPAY-001 R-12); <paramref name="Before"/> applied to that month until then.</summary>
public sealed record PayrollRatesChanged(PayrollRateId Id, PayrollPeriod From, SalaryRates Before, SalaryRates After)
    : IDomainEvent;
