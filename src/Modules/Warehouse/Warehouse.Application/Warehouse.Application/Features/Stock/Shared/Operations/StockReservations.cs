using BuildingBlocks.Domain.Identifiers.Orders;
using Warehouse.Application.Abstractions;
using Warehouse.Domain.Stock;
using Warehouse.Domain.Stock.Plans;
using Warehouse.Domain.Stock.Plans.Facts;
using Warehouse.Application.Features.Stock.Shared.Plans;

namespace Warehouse.Application.Features.Stock.Shared.Operations;

/// <summary>A planned part of an item and how much of it is still held on the stock (PRD-D29).</summary>
public sealed record ItemReservation(int OrderId, int OrderNumber, int ItemId, string ModelName, WarehousePlanPart Part,
    decimal Covered, bool HoldsFabric)
{
    /// <summary>Nothing once usage is recorded (WH-D71), the item is «Завершено» or its order is not «Нове» (WH-D72).</summary>
    public decimal Reserved => HoldsFabric ? Math.Max(0m, Part.Meters - Covered) : 0m;
}

/// <summary>
/// Plans of items by colour (the saved plan after the first issue, otherwise from «Швейний цех») and what issues of
/// this stock covered of them.
/// </summary>
public sealed class StockReservations(IWarehouseDbContext db, IWarehouseProductionReader production, ItemPlans plans)
{
    /// <summary>Every planned part of the items of «Нове» orders; <paramref name="fabricCode"/> narrows to one fabric.</summary>
    public async Task<IReadOnlyList<ItemReservation>> OpenAsync(string? fabricCode, CancellationToken cancellationToken) =>
        await ForAsync(await production.OpenItemsAsync(fabricCode, cancellationToken), cancellationToken);

    /// <summary>The planned parts of one item, whatever the order's status.</summary>
    public async Task<IReadOnlyList<ItemReservation>> ItemAsync(WarehousePlanItem item,
        CancellationToken cancellationToken) =>
        await ForAsync([item], cancellationToken);

    /// <summary>What active issues closed of the plan of each given item; every id is in the answer.</summary>
    public async Task<Dictionary<int, FabricCoverage>> CoveredAsync(IReadOnlyCollection<int> itemIds,
        CancellationToken cancellationToken)
    {
        var keys = itemIds.Select(x => new ProductionItemId(x)).ToArray();
        var issues = await db.FabricIssues.AsNoTracking().Include(x => x.Lines)
            .Where(x => keys.Contains(x.ItemId) && x.ReversedAt == null)
            .ToListAsync(cancellationToken);
        var byItem = issues.ToLookup(x => x.ItemId.Value);
        return itemIds.Distinct().ToDictionary(x => x, x => new FabricCoverage(byItem[x]));
    }

    private async Task<IReadOnlyList<ItemReservation>> ForAsync(IReadOnlyList<WarehousePlanItem> items,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0) return [];
        var ids = items.Select(x => x.ItemId).ToArray();
        var covered = await CoveredAsync(ids, cancellationToken);
        var saved = await plans.SavedAsync(ids, cancellationToken);
        items = items.Select(x => ItemPlans.Apply(x, saved.GetValueOrDefault(x.ItemId))).ToList();
        return items.SelectMany(x => x.Parts.Select(part => new ItemReservation(x.OrderId, x.OrderNumber, x.ItemId,
                x.ModelName, part, covered[x.ItemId].Of(part.Key, part.Layer, part.Meters),
                x.HoldsFabric && !covered[x.ItemId].IsUsageRecorded)))
            .ToList();
    }
}
