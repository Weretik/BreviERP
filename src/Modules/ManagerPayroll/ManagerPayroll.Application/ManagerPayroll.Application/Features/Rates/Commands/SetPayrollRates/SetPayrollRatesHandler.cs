using BuildingBlocks.Application.Idempotency;

namespace ManagerPayroll.Application.Features.Rates.Commands.SetPayrollRates;

/// <summary>Adds the rates of a month or changes them; paid salaries keep theirs. The same rates again change nothing.</summary>
public sealed class SetPayrollRatesHandler(IManagerPayrollDbContext db, TimeProvider time)
    : ICommandHandler<SetPayrollRatesCommand, Result>
{
    public async ValueTask<Result> Handle(SetPayrollRatesCommand command, CancellationToken cancellationToken)
    {
        var from = PayrollPeriod.Create(command.FromMonth);
        if (from.IsFailure) return from.Error!.ToResult();
        var rates = SalaryRates.Create(command.CommissionPercent, command.FixedAmount);
        if (rates.IsFailure) return rates.Error!.ToResult();

        var now = time.GetUtcNow();
        var all = await db.Rates.ToListAsync(cancellationToken);
        if (all.SingleOrDefault(x => x.From == from.Value) is { } saved)
        {
            if (!saved.Change(rates.Value, now)) return Result.Success();
        }
        else
        {
            var before = all.Where(x => x.From.FirstDay < from.Value.FirstDay).MaxBy(x => x.From.FirstDay)?.Rates
                         ?? SalaryRates.Default;
            if (before == rates.Value) return Result.Success();
            db.Rates.Add(PayrollRate.Create(from.Value, rates.Value, before, now));
        }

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
