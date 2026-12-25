namespace Warehouse.Domain.Stock.Plans.Facts;

/// <summary>
/// What the active issue lines of one item closed of its plan. A line without a planned part (records of the old «Цех»,
/// rows before WH-D71) belongs to the part of its own fabric, colour and layer and closes it whole.
/// </summary>
public sealed class FabricCoverage
{
    private readonly IReadOnlyList<FabricIssueLine> _lines;

    /// <param name="issues">The issues of the item that are not reversed.</param>
    public FabricCoverage(IEnumerable<FabricIssue> issues)
    {
        var active = issues.ToList();
        _lines = active.SelectMany(x => x.Lines).ToList();
        IsUsageRecorded = active.Any(x => x.IssuedQuantity is null && x.Lines.Any(l => !l.IsEmpty));
    }

    /// <summary>
    /// «Фактична витрата» was recorded, with any fabric and any metres: nothing of the item is booked any more (WH-D71).
    /// An issue by cutting says how many products were cut and frees only their share.
    /// </summary>
    public bool IsUsageRecorded { get; }

    /// <summary>Metres of the part the issues closed; what is left may still be moved from the plan to the usage.</summary>
    public decimal Of(FabricPlanKey part, FabricLayer layer, decimal meters) =>
        _lines.Any(x => x.Plan is null && !x.IsEmpty && x.IsFor(part, layer))
            ? meters
            : _lines.Where(x => x.Plan == part).Sum(x => x.CoveredMeters);
}
