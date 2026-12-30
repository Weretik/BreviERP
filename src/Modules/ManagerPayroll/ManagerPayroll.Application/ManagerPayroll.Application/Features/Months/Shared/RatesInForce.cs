namespace ManagerPayroll.Application.Features.Months.Shared;

/// <summary>The rates a month is counted by (MPAY-001 R-04): the latest that start in it or earlier, else the default ones.</summary>
internal static class RatesInForce
{
    public static async Task<SalaryRates> OfAsync(IManagerPayrollDbContext db, PayrollPeriod period,
        CancellationToken cancellationToken)
    {
        // Compared in memory: there is one short row per change of rates.
        var rows = await db.Rates.AsNoTracking().Select(x => new { x.From, x.Rates }).ToListAsync(cancellationToken);
        return rows.Where(x => x.From.FirstDay <= period.FirstDay).OrderByDescending(x => x.From.FirstDay)
            .Select(x => (SalaryRates?)x.Rates).FirstOrDefault() ?? SalaryRates.Default;
    }
}
