using BuildingBlocks.Application.Outbox;

namespace ManagerPayroll.Application.Features.Payouts.Shared;

/// <summary>
/// Makes «Бухгалтерія» match the payout (MPAY-001 R-09, R-10): the payout is there — its expense is written once; it was
/// cancelled — the expense is voided. The payout is read again after the write, so a cancel that came in between is not
/// left with an active expense.
/// </summary>
public sealed class SyncPayoutExpenseOutboxHandler(IManagerPayrollDbContext db, IPayrollExpenseBook expenses)
    : IOutboxHandler
{
    public const string MessageType = "manager-payroll.payout.sync-expense";

    public string Type => MessageType;

    public async Task<string?> HandleAsync(string payload, CancellationToken cancellationToken)
    {
        var note = OutboxMessage.Read<PayoutExpenseNote>(payload);
        var id = new SalaryPayoutId(note.PayoutId);
        if (await ReadAsync(id, note, cancellationToken) is { } expense)
        {
            if (await expenses.RecordAsync(expense, cancellationToken) is { } reason) return reason;
            if (await ReadAsync(id, note, cancellationToken) is not null) return null;
        }

        return await expenses.CancelAsync(id, note.By, cancellationToken);
    }

    private async Task<PayoutExpense?> ReadAsync(SalaryPayoutId id, PayoutExpenseNote note,
        CancellationToken cancellationToken)
    {
        var payout = await db.Months.AsNoTracking()
            .SelectMany(x => x.Salaries, (month, salary) => new { month.Period, salary.Payout })
            .Where(x => x.Payout != null && x.Payout.Id == id)
            .Select(x => new { x.Period, x.Payout!.PaidOn, x.Payout.Amount, x.Payout.ManagerName })
            .SingleOrDefaultAsync(cancellationToken);
        return payout is null
            ? null
            : new PayoutExpense(id, payout.PaidOn, note.AccountId, note.CategoryId, payout.Amount, payout.ManagerName,
                $"Зарплата менеджера за {payout.Period.FirstDay:MM.yyyy}", note.By);
    }
}
