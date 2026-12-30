namespace ManagerPayroll.Application.Abstractions.Sources;

/// <summary>Expenses of paid salaries in «Бухгалтерія» (MPAY-001 R-09, R-10); the payout names its expense.</summary>
public interface IPayrollExpenseBook
{
    Task<PayoutChoices> GetChoicesAsync(CancellationToken cancellationToken);

    /// <summary>Writes the expense once; the reason when it could not.</summary>
    Task<string?> RecordAsync(PayoutExpense expense, CancellationToken cancellationToken);

    /// <summary>Voids the payout's expense if there is an active one; the reason when it could not.</summary>
    Task<string?> CancelAsync(SalaryPayoutId payoutId, string by, CancellationToken cancellationToken);

    /// <summary>Whether each payout's expense is active; a payout without an expense yet is left out.</summary>
    Task<IReadOnlyDictionary<SalaryPayoutId, bool>> FindAsync(IReadOnlyCollection<SalaryPayoutId> payoutIds,
        CancellationToken cancellationToken);
}

public sealed record PayoutExpense(SalaryPayoutId PayoutId, DateOnly PaidOn, Guid AccountId, Guid CategoryId,
    decimal Amount, string ManagerName, string Description, string By);
