namespace Production.Domain.Work;

/// <summary>Pieces of an item already sewn and cut: records not cancelled and not over plan. Each kind has its own limit.</summary>
public readonly record struct WorkDone(int Sewn, int Cut)
{
    /// <summary>
    /// Pieces of the item still to do. Zero, never negative: old records may hold more than the item asks for, and its
    /// quantity may be lowered later.
    /// </summary>
    public int Left(ProductionWorkKind kind, int quantity) =>
        Math.Max(0, quantity - (kind == ProductionWorkKind.Cutting ? Cut : Sewn));
}
