using BuildingBlocks.Application.Outbox;
using BuildingBlocks.Domain.Identifiers.People;
using ManagerPayroll.Application.Abstractions.Sources;
using ManagerPayroll.Application.Features.Payouts.Shared;
using ManagerPayroll.Domain.Calculation;
using ManagerPayroll.Domain.Months.Payouts;
using Microsoft.EntityFrameworkCore;

namespace UnitTests.ManagerPayroll.Application;

internal sealed class FakePayrollDeals : IPayrollDealReader
{
    public List<PayrollDeal> All { get; } = [];

    public Task<IReadOnlyList<PayrollDeal>> ReadAsync(PayrollPeriod period, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PayrollDeal>>(All.Where(x => PayrollPeriod.Of(x.OpenedOn) == period).ToArray());
}

internal sealed class FakePayrollStaff : IPayrollStaffReader
{
    public List<PayrollManager> Active { get; } = [];
    public List<PayrollManager> Blocked { get; } = [];

    public Task<IReadOnlyList<PayrollManager>> ListAsync(IReadOnlyCollection<UserId> alsoIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PayrollManager>>(Active.Concat(Blocked.Where(x => alsoIds.Contains(x.Id))).ToArray());
}

/// <summary>«Бухгалтерія» that writes each expense once by its payout, and can be told to fail.</summary>
internal sealed class FakeExpenseBook : IPayrollExpenseBook
{
    public static readonly PayoutAccountDto Cash = new(Guid.NewGuid(), "Каса", new DateOnly(2026, 11, 1));
    public static readonly PayoutCategoryDto Salary = new(Guid.NewGuid(), "Зарплата", null);

    public List<PayoutExpense> Written { get; } = [];
    public HashSet<SalaryPayoutId> Voided { get; } = [];
    public string? Failure { get; set; }
    public Func<Task>? AfterRecord { get; set; }

    public Task<PayoutChoices> GetChoicesAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new PayoutChoices(new DateOnly(2026, 10, 1), [Cash], [Salary]));

    public async Task<string?> RecordAsync(PayoutExpense expense, CancellationToken cancellationToken)
    {
        if (Failure is not null) return Failure;
        if (Written.All(x => x.PayoutId != expense.PayoutId)) Written.Add(expense);
        if (AfterRecord is { } next) await next();
        return null;
    }

    public Task<string?> CancelAsync(SalaryPayoutId payoutId, string by, CancellationToken cancellationToken)
    {
        if (Failure is null && Written.Any(x => x.PayoutId == payoutId)) Voided.Add(payoutId);
        return Task.FromResult(Failure);
    }

    public Task<IReadOnlyDictionary<SalaryPayoutId, bool>> FindAsync(IReadOnlyCollection<SalaryPayoutId> payoutIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<SalaryPayoutId, bool>>(Written.Where(x => payoutIds.Contains(x.PayoutId))
            .ToDictionary(x => x.PayoutId, x => !Voided.Contains(x.PayoutId)));
}

/// <summary>Runs the module's outbox messages right away, as the dispatcher does after a save.</summary>
internal sealed class InlinePayrollOutbox(PayrollTestHarness payroll) : IOutboxDispatcher
{
    public async Task DispatchAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        await using var db = payroll.NewContext();
        foreach (var message in await db.OutboxMessages.Where(x => ids.Contains(x.Id) && x.ProcessedAt == null).ToListAsync(cancellationToken))
        {
            var error = await new SyncPayoutExpenseOutboxHandler(db, payroll.Expenses).HandleAsync(message.Payload, cancellationToken);
            if (error is null) message.Succeed(PayrollTestHarness.Now);
            else message.Fail(error, PayrollTestHarness.Now);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<OutboxRun> DispatchDueAsync(CancellationToken cancellationToken)
    {
        await using var db = payroll.NewContext();
        var ids = await db.OutboxMessages.Where(x => x.ProcessedAt == null).Select(x => x.Id).ToListAsync(cancellationToken);
        await DispatchAsync(ids, cancellationToken);
        return new OutboxRun(ids.Count, 0);
    }
}
