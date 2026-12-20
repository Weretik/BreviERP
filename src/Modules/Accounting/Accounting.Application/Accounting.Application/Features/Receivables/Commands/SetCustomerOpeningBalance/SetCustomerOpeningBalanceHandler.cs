using Accounting.Application.Abstractions;
using Accounting.Application.Features.Receivables.Shared;
using Accounting.Domain.Receivables;
using BuildingBlocks.Application;

namespace Accounting.Application.Features.Receivables.Commands.SetCustomerOpeningBalance;

/// <summary>
/// A set of one value under the record version (REC-001 R-06): the same amount and comment change nothing, 0 removes
/// the record, a stale version or a racing first entry (unique client index) is 409. The client must exist in «Клієнти».
/// </summary>
public sealed class SetCustomerOpeningBalanceHandler(IAccountingDbContext db, IAccountingCustomerReader customers,
    TimeProvider clock) : ICommandHandler<SetCustomerOpeningBalanceCommand, Result<CustomerOpeningBalanceResponse>>
{
    public const string CustomerNotFound = "Клієнта не знайдено. Оновіть сторінку.";

    public async ValueTask<Result<CustomerOpeningBalanceResponse>> Handle(SetCustomerOpeningBalanceCommand command,
        CancellationToken cancellationToken)
    {
        var found = await customers.FindAsync([command.CustomerId], cancellationToken);
        if (found.Count == 0) return Result.NotFound(CustomerNotFound);

        var balance = await db.CustomerOpeningBalances.FirstOrDefaultAsync(
            x => x.CustomerPublicId == command.CustomerId, cancellationToken);
        if ((balance?.Version ?? 0) != command.Version) return Result.Conflict(AccountingMessages.Stale);

        var now = clock.GetUtcNow();
        if (command.AmountMinor == 0)
        {
            if (balance is null) return CustomerOpeningBalanceResponse.From(command.CustomerId, null);
            db.CustomerOpeningBalances.Remove(balance);
            balance = null;
        }
        else if (balance is null)
        {
            var created = CustomerOpeningBalance.Create(command.CustomerId, command.AmountMinor, command.Comment,
                command.By, now);
            if (created.IsFailure) return created.Error!.ToResult<CustomerOpeningBalanceResponse>();
            balance = created.Value;
            db.CustomerOpeningBalances.Add(balance);
        }
        else
        {
            var changed = balance.Change(command.AmountMinor, command.Comment, command.By, now);
            if (changed.IsFailure) return changed.Error!.ToResult<CustomerOpeningBalanceResponse>();
            if (!changed.Value) return CustomerOpeningBalanceResponse.From(command.CustomerId, balance);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Result.Conflict(AccountingMessages.Stale);
        }

        return CustomerOpeningBalanceResponse.From(command.CustomerId, balance);
    }
}
