namespace Accounting.Contracts.Expenses;

/// <summary>What a new expense may be paid from and filed under.</summary>
/// <param name="EarliestDate">The first day of the current books.</param>
public sealed record FinanceExpenseChoices(
    DateOnly EarliestDate,
    IReadOnlyList<FinanceExpenseAccount> Accounts,
    IReadOnlyList<FinanceExpenseCategory> Categories);

/// <summary>An account; an expense cannot be earlier than <paramref name="OpeningDate"/>.</summary>
public sealed record FinanceExpenseAccount(Guid Id, string Name, DateOnly OpeningDate);

/// <summary>A category; <paramref name="ParentName"/> is null for a root.</summary>
public sealed record FinanceExpenseCategory(Guid Id, string Name, string? ParentName);
