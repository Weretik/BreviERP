using Accounting.Application.Features.Accounts.Queries.GetFinanceAccounts;
using Accounting.Application.Features.Categories.Queries.GetFinanceCategories;
using Accounting.Application.Features.Payments.Queries.GetFinanceExpensesByRequests;
using Accounting.Application.Features.Transactions.Commands.CreateFinanceTransaction;
using Accounting.Application.Features.Transactions.Commands.VoidFinanceTransaction;
using Accounting.Application.Features.Transactions.Shared;
using Accounting.Contracts.Expenses;
using Accounting.Domain.Categories;
using Accounting.Domain.Ledger;
using Ardalis.Result;
using Mediator;
using IResult = Ardalis.Result.IResult;

namespace Accounting.Infrastructure.Contracts.Expenses;

/// <summary>
/// The contract over the module's own use cases, so an expense of another module gets the same checks, «Журнал змін»
/// entry and idempotency as one typed in «Бухгалтерія».
/// </summary>
public sealed class FinanceExpenseBook(ISender sender) : IFinanceExpenseBook
{
    private const string Currency = "UAH";

    public async Task<FinanceExpenseChoices> GetChoicesAsync(CancellationToken cancellationToken)
    {
        var accounts = await sender.Send(new GetFinanceAccountsQuery(false), cancellationToken);
        var categories = await sender.Send(new GetFinanceCategoriesQuery(LedgerScope.Current), cancellationToken);
        if (!accounts.IsSuccess || !categories.IsSuccess)
            throw new InvalidOperationException("Accounts and categories of the books could not be read.");
        var names = categories.Value.ToDictionary(x => x.Id, x => x.Name);
        return new FinanceExpenseChoices(LedgerCalendar.CutoverDate,
            accounts.Value.Where(x => x.Active && x.Currency == Currency)
                .Select(x => new FinanceExpenseAccount(x.Id, x.Name, x.OpeningDate)).ToArray(),
            categories.Value.Where(x => x is { Active: true, Direction: CategoryDirection.Expense })
                .Select(x => new FinanceExpenseCategory(x.Id, x.Name,
                    x.ParentId is { } parent ? names.GetValueOrDefault(parent) : null)).ToArray());
    }

    public async Task<string?> RecordAsync(FinanceExpenseRequest expense, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(expense);
        var fields = new FinanceTransactionFields(expense.Date, CategoryDirection.Expense, expense.AccountId,
            expense.AmountMinor, expense.CategoryId, null, expense.PayeeName, expense.Description, null);
        return Reason(await sender.Send(
            new CreateFinanceTransactionCommand(LedgerScope.Current, fields, expense.By, expense.RequestId),
            cancellationToken));
    }

    public async Task<string?> CancelAsync(Guid requestId, string by, CancellationToken cancellationToken)
    {
        var saved = (await ReadAsync([requestId], cancellationToken)).SingleOrDefault();
        return saved is { IsActive: true }
            ? Reason(await sender.Send(new VoidFinanceTransactionCommand(saved.Id, saved.Version, by), cancellationToken))
            : null;
    }

    public async Task<IReadOnlyList<FinanceExpense>> FindAsync(IReadOnlyCollection<Guid> requestIds,
        CancellationToken cancellationToken) =>
        (await ReadAsync(requestIds, cancellationToken))
        .Select(x => new FinanceExpense(x.RequestId, x.Id, x.IsActive)).ToArray();

    private async Task<IReadOnlyList<RequestedFinanceExpense>> ReadAsync(IReadOnlyCollection<Guid> requestIds,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetFinanceExpensesByRequestsQuery(requestIds), cancellationToken);
        return result.IsSuccess ? result.Value : throw new InvalidOperationException("Expenses could not be read.");
    }

    private static string? Reason(IResult result)
    {
        if (result.Status is ResultStatus.Ok or ResultStatus.Created) return null;
        var reasons = result.Errors.Concat(result.ValidationErrors.Select(x => x.ErrorMessage)).ToArray();
        return reasons.Length > 0 ? string.Join(' ', reasons) : $"Бухгалтерія не прийняла витрату ({result.Status}).";
    }
}
