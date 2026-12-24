namespace Warehouse.Domain.Stock.Plans;

/// <summary>
/// What the active issue lines of one item closed of its plan. A line without a planned part (records of the old «Цех»,
/// rows before WH-D71) belongs to the part of its own fabric, colour and layer and closes it whole.
/// </summary>
public sealed class FabricCoverage(IReadOnlyList<FabricIssueLine> lines)
{
    /// <summary>Metres of the part that are no longer booked.</summary>
    public decimal Of(FabricPlanKey part, FabricLayer layer, decimal meters) =>
        lines.Any(x => x.Plan is null && !x.IsEmpty && x.IsFor(part, layer))
            ? meters
            : lines.Where(x => x.Plan == part).Sum(x => x.CoveredMeters);

    /// <summary>The lines whose metres are the fact of the part.</summary>
    public IEnumerable<FabricIssueLine> LinesOf(FabricPlanKey part, FabricLayer layer) =>
        lines.Where(x => x.IsFor(part, layer));
}
