namespace ManagerPayroll.Application.Features.Rates.Queries.GetPayrollRates;

public sealed class GetPayrollRatesHandler(IManagerPayrollDbContext db)
    : IQueryHandler<GetPayrollRatesQuery, Result<IReadOnlyList<ManagerPayrollRatesDto>>>
{
    public async ValueTask<Result<IReadOnlyList<ManagerPayrollRatesDto>>> Handle(GetPayrollRatesQuery query,
        CancellationToken cancellationToken)
    {
        var rows = await db.Rates.AsNoTracking().OrderByDescending(x => x.From)
            .Select(x => new { x.From, x.Rates }).ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<ManagerPayrollRatesDto>>(rows.Select(x => new ManagerPayrollRatesDto(
            x.From.ToString(), x.Rates.CommissionPercent, x.Rates.FixedAmount)).ToArray());
    }
}
