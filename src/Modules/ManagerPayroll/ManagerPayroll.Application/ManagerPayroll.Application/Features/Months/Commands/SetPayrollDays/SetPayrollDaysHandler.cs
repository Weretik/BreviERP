using BuildingBlocks.Application.Idempotency;

namespace ManagerPayroll.Application.Features.Months.Commands.SetPayrollDays;

/// <summary>Replaces the days; the same days again change nothing. A racing change of the month answers 409.</summary>
public sealed class SetPayrollDaysHandler(IPayrollMonthRepository months, IPayrollStaffReader staff,
    IManagerPayrollDbContext db, TimeProvider time) : ICommandHandler<SetPayrollDaysCommand, Result>
{
    public async ValueTask<Result> Handle(SetPayrollDaysCommand command, CancellationToken cancellationToken)
    {
        var period = PayrollPeriod.Create(command.Month);
        if (period.IsFailure) return period.Error!.ToResult();
        var days = command.Managers.ToDictionary(x => new UserId(x.UserId), x => x.WorkedDays);
        var known = (await staff.ListAsync(days.Keys, cancellationToken)).Select(x => x.Id).ToHashSet();
        if (days.Keys.Any(x => !known.Contains(x))) return Result.NotFound("Менеджера не знайдено.");

        var now = time.GetUtcNow();
        var month = await months.FindAsync(period.Value, cancellationToken);
        if (month is null) months.Add(month = PayrollMonth.Create(period.Value, now));
        var changed = month.SetDays(command.WorkDays, days, now);
        if (changed.IsFailure) return changed.Error!.ToResult();
        if (!changed.Value) return Result.Success();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return PayrollMonthErrors.Stale.ToResult();
        }

        return Result.Success();
    }
}
