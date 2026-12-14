using BuildingBlocks.Domain.Identifiers.Orders;
using Warehouse.Application.Abstractions;
using Warehouse.Domain.Stock;
using Warehouse.Domain.Stock.Plans;

namespace Warehouse.Application.Features.Stock.Shared.Plans;

/// <summary>
/// The fabric plan of an item: the saved one once fabric was issued (TZ §5.2), otherwise today's plan from the norms
/// of «Швейний цех».
/// </summary>
public sealed class ItemPlans(IWarehouseDbContext db)
{
    /// <summary>Saved plans of the given items, by item id.</summary>
    public async Task<Dictionary<int, FabricItemPlan>> SavedAsync(IReadOnlyCollection<int> itemIds,
        CancellationToken cancellationToken)
    {
        if (itemIds.Count == 0) return [];
        var keys = itemIds.Select(id => new ProductionItemId(id)).ToArray();
        return await db.FabricItemPlans.AsNoTracking()
            .Where(x => keys.Contains(x.ItemId))
            .ToDictionaryAsync(x => x.ItemId.Value, cancellationToken);
    }

    /// <summary>The saved plan, tracked for a change, or null.</summary>
    public Task<FabricItemPlan?> TrackedAsync(int itemId, CancellationToken cancellationToken) =>
        db.FabricItemPlans.SingleOrDefaultAsync(x => x.ItemId == new ProductionItemId(itemId), cancellationToken);

    /// <summary>
    /// The item with its saved plan instead of today's, when there is one. The saved plan follows the item (PRD-D75): a
    /// new quantity scales it by its own norm per product; new colours or fabric (other parts than today's norm gives)
    /// put today's plan in its place. Issues already made stay as they are.
    /// </summary>
    public static WarehousePlanItem Apply(WarehousePlanItem item, FabricItemPlan? saved)
    {
        if (saved is null) return item;
        if (ChangedParts(item, saved)) return item;
        var quantity = item.Quantity > 0 ? item.Quantity : saved.Quantity;
        return item with
        {
            Quantity = quantity,
            Parts = [.. Parts(saved).Select(x => x with
            {
                Meters = decimal.Round(x.Meters * quantity / saved.Quantity, 2, MidpointRounding.AwayFromZero)
            })]
        };
    }

    /// <summary>
    /// Brings a tracked saved plan in line with the item before an issue: today's parts after a change of colours or
    /// fabric (a new version, like «Оновити план»), otherwise the new quantity.
    /// </summary>
    public static void Follow(FabricItemPlan plan, WarehousePlanItem item, string actorName, DateTimeOffset now)
    {
        if (ChangedParts(item, plan)) plan.Refresh(Math.Max(1, item.Quantity), Parts(item), actorName, now);
        else plan.Rescale(item.Quantity);
    }

    /// <summary>Today's norm gives other fabric, colour or layer parts than the saved plan (an empty norm changes nothing).</summary>
    public static bool ChangedParts(WarehousePlanItem item, FabricItemPlan saved) =>
        item.Parts.Count > 0 && !item.Parts.Select(Shape).ToHashSet().SetEquals(saved.Parts.Select(x =>
            (FabricAliases.Canonical(x.FabricCode), x.ColorKey, x.Layer)));

    private static (string Code, string ColorKey, FabricLayer Layer) Shape(WarehousePlanPart part) =>
        (FabricAliases.Canonical(part.FabricCode), part.ColorKey, part.Layer);

    public static IReadOnlyList<WarehousePlanPart> Parts(FabricItemPlan plan) =>
        plan.Parts.Select(x => new WarehousePlanPart(x.FabricCode, x.Color, x.ColorKey, x.Meters, x.Layer)).ToList();

    /// <summary>Saves today's plan of the item, for its first issue.</summary>
    public FabricItemPlan Save(WarehousePlanItem item, string actorName, DateTimeOffset now)
    {
        var plan = FabricItemPlan.Create(new ProductionOrderId(item.OrderId), new ProductionItemId(item.ItemId), Math.Max(1, item.Quantity), Parts(item), actorName, now);
        db.FabricItemPlans.Add(plan);
        return plan;
    }

    public static IEnumerable<FabricItemPlanPart> Parts(WarehousePlanItem item) =>
        item.Parts.Select(x => FabricItemPlanPart.Create(x.FabricCode, x.Color, x.ColorKey, x.Layer, x.Meters));

    /// <summary>Why the item has no plan, or null when it has one.</summary>
    public static string? Missing(WarehousePlanItem item) =>
        item.Parts.Count > 0 ? null
        : string.IsNullOrWhiteSpace(item.FabricCode) ? "У позиції не вказана тканина: план не порахувати."
        : !item.HasNorm ? "Для моделі немає норми витрати: план не порахувати."
        : "Норма моделі не має метрів для кольорів позиції.";
}
