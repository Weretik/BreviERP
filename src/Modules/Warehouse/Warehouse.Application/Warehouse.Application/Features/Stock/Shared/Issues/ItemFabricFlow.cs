using BuildingBlocks.Domain.Identifiers.Orders;
using Warehouse.Application.Abstractions;
using Warehouse.Domain.Stock;
using Warehouse.Domain.Stock.Movements;

namespace Warehouse.Application.Features.Stock.Shared.Issues;

/// <summary>
/// A pair of the stock as it went to an order item (PRD-D74): issued by cutting, returned to the stock, and what the
/// item used (issued − returned).
/// </summary>
public sealed record ItemPairFlow(string FabricCode, string ColorKey, string Color, decimal Issued, decimal Returned)
{
    public decimal Consumed => Issued - Returned;
}

/// <summary>Issues and returns of an item by pair; reversed and voided movements have no effect.</summary>
public static class ItemFabricFlow
{
    public static async Task<IReadOnlyList<ItemPairFlow>> ForItemAsync(IWarehouseDbContext db, int itemId,
        CancellationToken cancellationToken)
    {
        var id = new ProductionItemId(itemId);
        var movements = await db.FabricMovements.AsNoTracking().Include(x => x.Stock)
            .Where(x => x.ItemId == id && !x.IsReversed && !x.IsVoided &&
                        (x.Kind == FabricMovementKind.Issue || x.Kind == FabricMovementKind.Return))
            .ToListAsync(cancellationToken);
        return movements
            .GroupBy(x => (Code: FabricAliases.Canonical(x.Stock.FabricCode), x.Stock.ColorKey))
            .Select(g => new ItemPairFlow(g.Key.Code, g.Key.ColorKey, g.First().Stock.Color,
                -g.Where(x => x.Kind == FabricMovementKind.Issue).Sum(x => x.Delta),
                g.Where(x => x.Kind == FabricMovementKind.Return).Sum(x => x.Delta)))
            .OrderBy(x => x.FabricCode, StringComparer.Ordinal).ThenBy(x => x.Color, StringComparer.CurrentCulture)
            .ToList();
    }
}
