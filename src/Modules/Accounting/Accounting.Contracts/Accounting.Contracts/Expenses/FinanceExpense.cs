namespace Accounting.Contracts.Expenses;

/// <summary>An expense written for a request of another module.</summary>
/// <param name="IsActive">False when it was voided in «Бухгалтерія».</param>
public sealed record FinanceExpense(Guid RequestId, Guid Id, bool IsActive);
