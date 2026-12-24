using Production.Application.Abstractions;
using Production.Application.Features.Payroll.Shared;
using Production.Application.Features.PayrollParameters.Shared;
using Production.Domain.Payroll;
using Production.Domain.Work;

namespace Production.Application.Features.Work.Shared.Figures;

/// <summary>
/// The pay of work records exactly as «Зарплата» counts it (PRD-D81): cutting by its share of the sewing rate, and a
/// record of a closed month by the amount kept when the month was closed.
/// </summary>
public sealed class WorkPay(IProductionDbContext db, IPayrollParameterReader parameters)
{
    public async Task<Dictionary<ProductionWorkId, decimal>> AmountsAsync(IReadOnlyCollection<ProductionWork> rows,
        CancellationToken cancellationToken)
    {
        var cutting = rows.Any(x => x.Kind == ProductionWorkKind.Cutting)
            ? (await parameters.ReadAsync([PayrollParameterCodes.CuttingRate], cancellationToken))
            .FirstOrDefault(x => x.Code == PayrollParameterCodes.CuttingRate)?.Value
            : null;
        var kept = await KeptAsync(rows, cancellationToken);
        return rows.ToDictionary(x => x.Id, x => kept.TryGetValue(x.Id.Value, out var amount)
            ? amount
            : PayrollCalculation.WorkAmount(x.Kind, x.Quantity, x.Rate, cutting));
    }

    private async Task<Dictionary<int, decimal>> KeptAsync(IReadOnlyCollection<ProductionWork> rows,
        CancellationToken cancellationToken)
    {
        var months = rows.Select(x => PayrollMonths.Of(x.WorkDate)).Distinct().ToArray();
        if (months.Length == 0) return [];
        var snapshots = await db.PayrollMonths.AsNoTracking()
            .Where(x => months.Contains(x.Month) && x.ClosedAt != null && x.Snapshot != null)
            .Select(x => x.Snapshot!).ToListAsync(cancellationToken);
        return snapshots.SelectMany(x => PayrollSheets.Deserialize(x).Work ?? [])
            .ToDictionary(x => x.WorkId, x => x.Amount);
    }
}
