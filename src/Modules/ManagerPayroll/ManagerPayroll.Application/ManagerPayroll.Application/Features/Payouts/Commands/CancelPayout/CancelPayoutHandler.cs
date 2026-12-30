using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Application.Outbox;
using ManagerPayroll.Application.Features.Payouts.Shared;

namespace ManagerPayroll.Application.Features.Payouts.Commands.CancelPayout;

/// <summary>
/// Removes the payout and queues the voiding of its expense in one save, then tries it at once. An unknown or already
/// cancelled payout is a success, so a repeat is harmless.
/// </summary>
public sealed class CancelPayoutHandler(IPayrollMonthRepository months, IManagerPayrollDbContext db,
    IOutboxDispatcher outbox, TimeProvider time) : ICommandHandler<CancelPayoutCommand, Result>
{
    public async ValueTask<Result> Handle(CancelPayoutCommand command, CancellationToken cancellationToken)
    {
        var id = new SalaryPayoutId(command.PayoutId);
        var month = await months.FindByPayoutAsync(id, cancellationToken);
        if (month is null) return Result.Success();
        var now = time.GetUtcNow();
        var cancelled = month.CancelPayout(id, now);
        if (cancelled.IsFailure) return cancelled.Error!.ToResult();

        var message = OutboxMessage.Create(SyncPayoutExpenseOutboxHandler.MessageType,
            new PayoutExpenseNote(command.PayoutId, Guid.Empty, Guid.Empty, command.By), now);
        db.OutboxMessages.Add(message);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return PayrollMonthErrors.Stale.ToResult();
        }

        await outbox.DispatchAsync([message.Id], CancellationToken.None);
        return Result.Success();
    }
}
