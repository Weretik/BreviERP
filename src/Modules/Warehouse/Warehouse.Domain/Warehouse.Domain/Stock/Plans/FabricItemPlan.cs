using BuildingBlocks.Domain.Identifiers.Orders;
using BuildingBlocks.Domain.Entity;
using Warehouse.Domain.Stock.Movements;
using Warehouse.Domain.Stock.Plans.Facts;

namespace Warehouse.Domain.Stock.Plans;

/// <summary>Role of a fabric in a model (TZ §5.2); each layer has its own plan.</summary>
public enum FabricLayer
{
    /// <summary>«Основна».</summary>
    Upper = 1,

    /// <summary>«Підкладка».</summary>
    Lining = 2,

    /// <summary>«Утеплювач».</summary>
    Insulation = 3,

    /// <summary>«Фліс».</summary>
    Fleece = 4
}

/// <summary>A planned part of a saved item plan: fabric, colour, layer and metres for the whole quantity.</summary>
public sealed class FabricItemPlanPart
{
    private FabricItemPlanPart() { }

    private FabricItemPlanPart(string fabricCode, string color, string colorKey, FabricLayer layer, decimal meters)
    {
        FabricCode = fabricCode;
        Color = color;
        ColorKey = colorKey;
        Layer = layer;
        Meters = meters;
    }

    public static FabricItemPlanPart Create(string fabricCode, string color, string colorKey, FabricLayer layer, decimal meters) =>
        new(fabricCode, color, colorKey, layer, meters);

    public string FabricCode { get; private set; } = null!;
    public string Color { get; private set; } = null!;
    public string ColorKey { get; private set; } = null!;
    public FabricLayer Layer { get; private set; }
    public decimal Meters { get; private set; }

    public FabricPlanKey Key => new(FabricCode, ColorKey);

    /// <summary>The same norm per product for another quantity, in hundredths, half up.</summary>
    internal void Scale(int from, int to) =>
        Meters = decimal.Round(Meters * to / from, 2, MidpointRounding.AwayFromZero);
}

/// <summary>
/// The fabric plan of an order item as it was when fabric was first issued (TZ §5.2): issues compare with it, not with
/// today's norm of the model. «Оновити план» replaces it explicitly and raises the version; issues already made keep
/// the plan they were compared with.
/// </summary>
public sealed class FabricItemPlan : IAggregateRoot
{
    private readonly List<FabricItemPlanPart> _parts = [];

    private FabricItemPlan() { }

    private FabricItemPlan(ProductionOrderId orderId, ProductionItemId itemId, int quantity, IEnumerable<FabricItemPlanPart> parts,
        string actorName, DateTimeOffset now)
    {
        OrderId = orderId;
        ItemId = itemId;
        Replace(quantity, parts, actorName, now);
        Version = 1;
    }

    public static FabricItemPlan Create(ProductionOrderId orderId, ProductionItemId itemId, int quantity, IEnumerable<FabricItemPlanPart> parts,
        string actorName, DateTimeOffset now) =>
        new(orderId, itemId, quantity, parts, actorName, now);

    public FabricItemPlanId Id { get; private set; }
    public ProductionOrderId OrderId { get; private set; }

    /// <summary>One plan per item; the item is Production's, kept by value.</summary>
    public ProductionItemId ItemId { get; private set; }

    /// <summary>Number of products the plan is for.</summary>
    public int Quantity { get; private set; }

    /// <summary>From 1; an issue sends the version it was prepared with.</summary>
    public int Version { get; private set; }

    public string UpdatedByName { get; private set; } = null!;
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyList<FabricItemPlanPart> Parts => _parts;

    /// <summary>«Оновити план»: the current norm replaces the saved plan.</summary>
    public void Refresh(int quantity, IEnumerable<FabricItemPlanPart> parts, string actorName, DateTimeOffset now)
    {
        Replace(quantity, parts, actorName, now);
        Version++;
    }

    /// <summary>
    /// The item's quantity changed after the first issue (PRD-D75): the plan keeps its norm per product and follows the
    /// new quantity; the version stays, because the parts are the same. Issues already made keep their plan.
    /// </summary>
    public bool Rescale(int quantity)
    {
        if (quantity <= 0 || quantity == Quantity) return false;
        foreach (var part in _parts) part.Scale(Quantity, quantity);
        Quantity = quantity;
        return true;
    }

    /// <summary>
    /// The planned part each row of «Фактична витрата» closes (WH-D71): the part it names, else the part of the same
    /// fabric and colour, else the only part nothing closed yet, as its replacement. A row that says its role never
    /// closes a part of another one: lining is not the fact of the main fabric. Null when several parts are still
    /// open (nobody is asked which one) or none is.
    /// </summary>
    public IReadOnlyList<FabricItemPlanPart?> Match(IReadOnlyList<FabricUse> uses,
        FabricCoverage covered)
    {
        var matched = uses.Select(use => use.Named ?? _parts.FirstOrDefault(x => IsLayer(x, use) && x.ColorKey == use.ColorKey &&
            FabricAliases.Canonical(x.FabricCode) == FabricAliases.Canonical(use.FabricCode))).ToList();
        var taken = matched.Where(x => x is not null).Select(x => x!.Key).ToHashSet();
        var open = _parts.Where(x => x.Meters > covered.Of(x.Key, x.Layer, x.Meters) && !taken.Contains(x.Key))
            .DistinctBy(x => x.Key).ToList();
        return matched.Select((x, i) =>
        {
            if (x is not null) return x;
            var candidates = open.Where(p => IsLayer(p, uses[i])).ToList();
            return candidates.Count == 1 ? candidates[0] : null;
        }).ToList();
    }

    private static bool IsLayer(FabricItemPlanPart part, FabricUse use) => use.Layer is null || use.Layer == part.Layer;

    private void Replace(int quantity, IEnumerable<FabricItemPlanPart> parts, string actorName, DateTimeOffset now)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        Quantity = quantity;
        _parts.Clear();
        _parts.AddRange(parts);
        UpdatedByName = WarehouseText.Clean(actorName, FabricMovement.PersonMaxLength);
        UpdatedAt = now;
    }

    /// <summary>
    /// The plan of <paramref name="cut"/> products out of the plan for the whole quantity: P × n / N in hundredths,
    /// half up (TZ §7.2). 30 m for 10 products, 4 cut → 12 m.
    /// </summary>
    public static decimal ComparisonPlan(decimal meters, int cut, int quantity)
    {
        if (quantity <= 0 || cut <= 0) return 0m;
        var hundredths = (long)decimal.Round(meters * 100m);
        var value = (hundredths * cut * 2 + quantity) / (2L * quantity);
        return value / 100m;
    }
}
