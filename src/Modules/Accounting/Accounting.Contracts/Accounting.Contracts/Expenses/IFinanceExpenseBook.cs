namespace Accounting.Contracts.Expenses;

/// <summary>
/// Expenses of the current books that another module writes for its own document (MPAY-001 R-09: a manager's paid
/// salary). The caller's request id names the expense: a repeat never writes a second one.
/// </summary>
public interface IFinanceExpenseBook
{
    /// <summary>Active UAH accounts and active expense categories a new expense may use.</summary>
    Task<FinanceExpenseChoices> GetChoicesAsync(CancellationToken cancellationToken);

    /// <summary>Writes the expense, or does nothing when it is already written; the reason in Ukrainian when it could not.</summary>
    Task<string?> RecordAsync(FinanceExpenseRequest expense, CancellationToken cancellationToken);

    /// <summary>Voids the expense of the request; nothing to do when there is none or it is void. The reason when it could not.</summary>
    Task<string?> CancelAsync(Guid requestId, string by, CancellationToken cancellationToken);

    /// <summary>The expenses written for the requests; unknown requests are left out.</summary>
    Task<IReadOnlyList<FinanceExpense>> FindAsync(IReadOnlyCollection<Guid> requestIds, CancellationToken cancellationToken);
}
