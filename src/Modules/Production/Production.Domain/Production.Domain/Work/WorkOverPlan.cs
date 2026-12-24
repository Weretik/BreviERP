namespace Production.Domain.Work;

/// <summary>A record not cancelled, as far as «понад завдання» needs it.</summary>
public readonly record struct WorkPieces(ProductionWorkKind Kind, int Quantity, bool OverPlan, string? Reason);

/// <summary>
/// Pieces of an item sewn and cut beyond its quantity (PRD-D82): the work marked «понад кількість» and, for old records
/// or a quantity lowered later, what the plan itself holds above the quantity. Such an excess has no reason.
/// </summary>
public sealed record WorkOverPlan(int Sewn, int Cut, IReadOnlyList<string> Reasons)
{
    public static WorkOverPlan None { get; } = new(0, 0, []);

    public static WorkOverPlan Of(int itemQuantity, IReadOnlyCollection<WorkPieces> live) => new(
        Pieces(itemQuantity, live, ProductionWorkKind.Sewing),
        Pieces(itemQuantity, live, ProductionWorkKind.Cutting),
        [.. live.Where(x => x.OverPlan).Select(x => x.Reason).OfType<string>().Distinct()]);

    private static int Pieces(int itemQuantity, IReadOnlyCollection<WorkPieces> live, ProductionWorkKind kind)
    {
        var own = live.Where(x => x.Kind == kind).ToList();
        return own.Where(x => x.OverPlan).Sum(x => x.Quantity) +
               Math.Max(0, own.Where(x => !x.OverPlan).Sum(x => x.Quantity) - itemQuantity);
    }
}
