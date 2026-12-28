namespace Warehouse.Domain.Stock.Plans.Facts;

/// <summary>
/// What the active issue lines of one item closed of its plan. A row of «Фактична витрата» closes the metres it spent
/// (WH-D77); an issue by cutting closes the share of the products it cut, whatever metres they took. A line by cutting
/// without a planned part (records of the old «Цех») belongs to the part of its own fabric, colour and layer and closes
/// it whole.
/// </summary>
public sealed class FabricCoverage
{
    private readonly IReadOnlyList<FabricIssueLine> _cut;
    private readonly IReadOnlyList<FabricIssueLine> _used;

    /// <param name="issues">The issues of the item that are not reversed.</param>
    public FabricCoverage(IEnumerable<FabricIssue> issues)
    {
        var active = issues.ToLookup(x => x.IssuedQuantity is null);
        _cut = active[false].SelectMany(x => x.Lines).ToList();
        _used = active[true].SelectMany(x => x.Lines).Where(x => !x.IsEmpty).ToList();
    }

    /// <summary>
    /// «Фактична витрата» was recorded, with any fabric and any metres: nothing of the item is booked any more (WH-D71).
    /// An issue by cutting says how many products were cut and frees only their share.
    /// </summary>
    public bool IsUsageRecorded => _used.Count > 0;

    /// <summary>
    /// Metres of the part that are written off, at most the whole part; the rest may still be moved from the plan to the
    /// usage.
    /// </summary>
    public decimal Of(FabricPlanKey part, FabricLayer layer, decimal meters)
    {
        if (_cut.Any(x => x.Plan is null && !x.IsEmpty && x.IsFor(part, layer))) return meters;
        return Math.Min(meters, _cut.Where(x => x.Plan == part).Sum(x => x.CoveredMeters) +
                                _used.Where(x => Closes(x, part, layer)).Sum(x => x.Meters));
    }

    /// <summary>Some usage was already recorded for the part, or it is closed whole.</summary>
    public bool IsTouched(FabricPlanKey part, FabricLayer layer, decimal meters) =>
        _used.Any(x => Closes(x, part, layer)) || Of(part, layer, meters) >= meters;

    /// <summary>Lining or insulation saved as a replacement of the main fabric spent nothing of its plan (WH-D76).</summary>
    private static bool Closes(FabricIssueLine line, FabricPlanKey part, FabricLayer layer) =>
        line.IsFor(part, layer) &&
        (FabricAliases.Canonical(line.FabricCode) == FabricAliases.Canonical(part.FabricCode) ||
         (FabricRoles.Extra(line.FabricName) ?? layer) == layer);
}
