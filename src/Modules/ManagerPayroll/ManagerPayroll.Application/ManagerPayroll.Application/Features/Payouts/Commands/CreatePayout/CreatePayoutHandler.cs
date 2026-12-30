using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Application.Outbox;
using ManagerPayroll.Application.Features.Months.Shared;
using ManagerPayroll.Application.Features.Payouts.Shared;

namespace ManagerPayroll.Application.Features.Payouts.Commands.CreatePayout;

/// <summary>
/// Saves the payout and the outbox message of its expense together, then tries the expense at once. A repeat of the request
/// changes nothing; a copy that loses the race finds the winner (idempotency rules 2).
/// </summary>
public sealed class CreatePayoutHandler(IPayrollMonthRepository months, IManagerPayrollDbContext db,
    IPayrollDealReader dealReader, IPayrollStaffReader staff, IPayrollExpenseBook expenses, IOutboxDispatcher outbox,
    TimeProvider time) : ICommandHandler<CreatePayoutCommand, Result>
{
    public async ValueTask<Result> Handle(CreatePayoutCommand command, CancellationToken cancellationToken)
    {
        var request = RequestKeys.Of(command.RequestId, command with { RequestId = Guid.Empty })!.Value;
        if (await RepeatAsync(request, cancellationToken) is { } repeat) return repeat;
        var period = PayrollPeriod.Create(command.Month);
        if (period.IsFailure) return period.Error!.ToResult();
        var userId = new UserId(command.UserId);
        var manager = (await staff.ListAsync([userId], cancellationToken)).SingleOrDefault(x => x.Id == userId);
        if (manager is null) return Result.NotFound("Менеджера не знайдено.");
        if (Refuse(command, await expenses.GetChoicesAsync(cancellationToken)) is { } refused) return refused.ToResult();

        var now = time.GetUtcNow();
        var rates = await RatesInForce.OfAsync(db, period.Value, cancellationToken);
        var deals = await MonthDeals.ReadAsync(db, dealReader, period.Value, cancellationToken);
        var month = await months.FindAsync(period.Value, cancellationToken);
        if (month is null) months.Add(month = PayrollMonth.Create(period.Value, now));
        var paid = month.Pay(new PayoutOrder(userId, manager.Name, rates, deals.Unpaid(userId), command.ExpectedAmount,
            command.PaidOn, PayrollClock.Today(now), command.By, request), now);
        if (paid.IsFailure) return paid.Error!.ToResult();

        var message = OutboxMessage.Create(SyncPayoutExpenseOutboxHandler.MessageType,
            new PayoutExpenseNote(paid.Value.Id.Value, command.AccountId, command.CategoryId, command.By), now);
        db.OutboxMessages.Add(message);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return await RepeatAsync(request, cancellationToken) ?? PayrollMonthErrors.Stale.ToResult();
        }

        await outbox.DispatchAsync([message.Id], CancellationToken.None);
        return Result.Success();
    }

    /// <summary>What «Бухгалтерія» would refuse later is refused before the salary is marked as paid.</summary>
    private static Error? Refuse(CreatePayoutCommand command, PayoutChoices choices)
    {
        if (choices.Categories.All(x => x.Id != command.CategoryId)) return PayoutErrors.Category;
        if (choices.Accounts.FirstOrDefault(x => x.Id == command.AccountId) is not { } account) return PayoutErrors.Account;
        if (command.PaidOn < choices.EarliestDate) return PayoutErrors.BeforeBooks(choices.EarliestDate);
        return command.PaidOn < account.OpeningDate ? PayoutErrors.BeforeAccount(account.Name, account.OpeningDate) : null;
    }

    private async Task<Result?> RepeatAsync(BuildingBlocks.Domain.RequestKey request, CancellationToken cancellationToken)
    {
        var saved = await db.Months.AsNoTracking().SelectMany(x => x.Salaries)
            .Where(x => x.Payout != null && x.Payout.RequestId == request.Id)
            .Select(x => x.Payout!.RequestHash).SingleOrDefaultAsync(cancellationToken);
        if (saved is null) return null;
        return request.Matches(saved) ? Result.Success() : Result.Conflict(RequestKeys.ConflictMessage);
    }
}
