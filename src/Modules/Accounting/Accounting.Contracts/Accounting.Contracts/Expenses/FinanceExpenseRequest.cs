namespace Accounting.Contracts.Expenses;

/// <summary>What to write: positive kopecks, the one-time counterparty by name and who did it.</summary>
public sealed record FinanceExpenseRequest(
    Guid RequestId,
    DateOnly Date,
    Guid AccountId,
    Guid CategoryId,
    long AmountMinor,
    string PayeeName,
    string Description,
    string By);
