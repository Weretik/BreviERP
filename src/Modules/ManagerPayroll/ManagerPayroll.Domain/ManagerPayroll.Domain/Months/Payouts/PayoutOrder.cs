using ManagerPayroll.Domain.Calculation;

namespace ManagerPayroll.Domain.Months.Payouts;

/// <summary>What «Виплатити» asks for: the manager, what the salary is counted from and the sum the page showed.</summary>
public readonly record struct PayoutOrder(
    UserId UserId,
    string ManagerName,
    SalaryRates Rates,
    IReadOnlyList<SalaryDeal> Deals,
    decimal ExpectedAmount,
    DateOnly PaidOn,
    DateOnly Today,
    string PaidBy,
    RequestKey Request);
