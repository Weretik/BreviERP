namespace Warehouse.Domain.Stock.Plans.Facts;

/// <summary>What an item used of a planned part: only its own fabric and colour.</summary>
/// <param name="Overuse">Used beyond the part's whole plan.</param>
public sealed record FabricPartFact(decimal Issued, decimal Returned, decimal Overuse)
{
    public decimal Consumed => Issued - Returned;
}

/// <summary>What an item used of a fabric and colour its plan does not have.</summary>
/// <param name="Layer">The role of the fabric; a line without one belongs to the main layer of the plan.</param>
/// <param name="Replaces">«Заміна»: the plan has parts of this role. Otherwise the plan knows nothing of the role.</param>
/// <param name="Instead">The part it replaced; null when it could be any of several.</param>
/// <param name="Overuse">Used beyond what was left of the replaced plan.</param>
public sealed record FabricOutsideFact(string FabricCode, string FabricName, string Color, string ColorKey,
    FabricLayer? Layer, bool Replaces, FabricPlanKey? Instead, decimal Issued, decimal Returned, decimal Overuse)
{
    public decimal Consumed => Issued - Returned;
}

/// <summary>
/// The fact of an item by the fabric, colour and role really used (WH-D74). The parts and the replacements add up to the
/// whole fact and the whole overuse, and what one colour saved never hides what another one overspent.
/// </summary>
public sealed class FabricItemFacts
{
    private readonly IReadOnlyList<FabricItemPlanPart> _plan;

    /// <param name="lines">The lines of the issues that are not reversed.</param>
    /// <param name="returned">Metres returned, by canonical fabric code and colour key.</param>
    public FabricItemFacts(IReadOnlyList<FabricItemPlanPart> plan, IReadOnlyList<FabricIssueLine> lines,
        IReadOnlyDictionary<(string Code, string ColorKey), decimal> returned)
    {
        _plan = plan;
        var used = lines.Where(x => !x.IsEmpty).Select(x => (Line: x, Part: OwnPart(x))).ToList();
        var back = returned.ToDictionary();
        var left = new decimal[plan.Count];
        Parts = plan.Select((part, i) =>
        {
            var issued = used.Where(x => x.Part == i).Sum(x => x.Line.Meters);
            var came = Take(back, Pair(part.FabricCode, part.ColorKey), issued);
            left[i] = Math.Max(0m, part.Meters - issued + came);
            return new FabricPartFact(issued, came, Math.Max(0m, issued - came - part.Meters));
        }).ToList();
        Outside = used.Where(x => x.Part < 0).Select(x => x.Line)
            .GroupBy(x => (Pair: Pair(x.FabricCode, StockColor.Key(x.Color)), Layer: LayerOf(x)))
            .Select(g => (Group: g.Key, First: g.First(), Issued: g.Sum(x => x.Meters), Instead: Replaced(g.Key.Layer, g)))
            .OrderBy(x => x.Instead is null).ToList()
            .Select(x =>
            {
                var came = Take(back, x.Group.Pair, x.Issued);
                var over = Close(left, x.Group.Layer, x.Instead, x.Issued - came);
                var replaces = plan.Any(part => part.Layer == x.Group.Layer);
                return new FabricOutsideFact(x.Group.Pair.Code, x.First.FabricName, x.First.Color, x.Group.Pair.ColorKey,
                    x.Group.Layer, replaces, x.Instead, x.Issued, came, replaces ? over : 0m);
            }).ToList();
    }

    /// <summary>In the order of the plan.</summary>
    public IReadOnlyList<FabricPartFact> Parts { get; }

    public IReadOnlyList<FabricOutsideFact> Outside { get; }

    /// <summary>What the line is for, by the fabric really taken; old lines without a part included.</summary>
    public FabricIssuePurpose PurposeOf(FabricIssueLine line) =>
        OwnPart(line) >= 0 ? FabricIssuePurpose.Planned
        : line.Plan is not null || _plan.Any(x => x.Layer == LayerOf(line)) ? FabricIssuePurpose.Replacement
        : FabricIssuePurpose.Additional;

    /// <summary>Closes what is left of the replaced plan; the metres it had no room for.</summary>
    private decimal Close(decimal[] left, FabricLayer? layer, FabricPlanKey? instead, decimal meters)
    {
        for (var i = 0; i < left.Length; i++)
        {
            var part = _plan[i];
            if (part.Layer != layer || (instead is not null && part.Key != instead)) continue;
            var closed = Math.Min(left[i], meters);
            left[i] -= closed;
            meters -= closed;
        }

        return meters;
    }

    private int OwnPart(FabricIssueLine line)
    {
        var pair = Pair(line.FabricCode, StockColor.Key(line.Color));
        for (var i = 0; i < _plan.Count; i++)
        {
            var part = _plan[i];
            if (Pair(part.FabricCode, part.ColorKey) == pair && (line.Layer is null || line.Layer == part.Layer)) return i;
        }

        return -1;
    }

    private FabricLayer? LayerOf(FabricIssueLine line) => line.Layer
        ?? _plan.FirstOrDefault(x => x.Key == line.Plan)?.Layer
        ?? (_plan.Count == 0 ? null : _plan.Min(x => x.Layer));

    /// <summary>The part the lines name, else the only part of their role.</summary>
    private FabricPlanKey? Replaced(FabricLayer? layer, IEnumerable<FabricIssueLine> lines)
    {
        var parts = _plan.Where(x => x.Layer == layer).Select(x => x.Key).ToList();
        var named = lines.Select(x => x.Plan).Distinct().ToList();
        if (named is [{ } one] && parts.Contains(one)) return one;
        return parts.Count == 1 ? parts[0] : null;
    }

    private static (string Code, string ColorKey) Pair(string fabricCode, string colorKey) =>
        (FabricAliases.Canonical(fabricCode), colorKey);

    /// <summary>Returns do not know the role: the planned part takes them first, never more than it was issued.</summary>
    private static decimal Take(Dictionary<(string Code, string ColorKey), decimal> back,
        (string Code, string ColorKey) pair, decimal issued)
    {
        var came = Math.Min(back.GetValueOrDefault(pair), issued);
        if (came > 0) back[pair] -= came;
        return came;
    }
}
