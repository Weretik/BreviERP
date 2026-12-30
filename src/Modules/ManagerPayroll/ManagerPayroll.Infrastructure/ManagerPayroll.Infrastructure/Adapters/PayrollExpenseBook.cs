using Accounting.Contracts.Expenses;
using ManagerPayroll.Application.Abstractions.Sources;
using ManagerPayroll.Domain.Months.Payouts;

namespace ManagerPayroll.Infrastructure.Adapters;

/// <summary>Expenses through <c>Accounting.Contracts</c>; the payout id is the request id of its expense.</summary>
internal sealed class PayrollExpenseBook(IFinanceExpenseBook book) : IPayrollExpenseBook
{
    public async Task<PayoutChoices> GetChoicesAsync(CancellationToken cancellationToken)
    {
        var choices = await book.GetChoicesAsync(cancellationToken);
        return new PayoutChoices(choices.EarliestDate,
            choices.Accounts.Select(x => new PayoutAccountDto(x.Id, x.Name, x.OpeningDate)).ToArray(),
            choices.Categories.Select(x => new PayoutCategoryDto(x.Id, x.Name, x.ParentName)).ToArray());
    }

    public Task<string?> RecordAsync(PayoutExpense expense, CancellationToken cancellationToken) =>
        book.RecordAsync(new FinanceExpenseRequest(expense.PayoutId.Value, expense.PaidOn, expense.AccountId,
            expense.CategoryId, decimal.ToInt64(expense.Amount * 100m), expense.ManagerName, expense.Description,
            expense.By), cancellationToken);

    public Task<string?> CancelAsync(SalaryPayoutId payoutId, string by, CancellationToken cancellationToken) =>
        book.CancelAsync(payoutId.Value, by, cancellationToken);

    public async Task<IReadOnlyDictionary<SalaryPayoutId, bool>> FindAsync(IReadOnlyCollection<SalaryPayoutId> payoutIds,
        CancellationToken cancellationToken)
    {
        if (payoutIds.Count == 0) return new Dictionary<SalaryPayoutId, bool>();
        var found = await book.FindAsync(payoutIds.Select(x => x.Value).ToArray(), cancellationToken);
        return found.ToDictionary(x => new SalaryPayoutId(x.RequestId), x => x.IsActive);
    }
}
