using BuildingBlocks.Domain.Identifiers.Orders;
using Production.Application.Abstractions;
using Production.Domain.Orders;
using Production.Domain.Work;

namespace Production.Application.Features.Work.Shared.Figures;

/// <summary>Reads «понад завдання» of many items with one query, for the list of orders.</summary>
internal static class WorkOverPlanReader
{
    public static async Task<Dictionary<ProductionItemId, WorkOverPlan>> ReadAsync(IProductionDbContext db,
        IReadOnlyCollection<ProductionItem> items, CancellationToken cancellationToken)
    {
        var ids = items.Select(x => x.Id).ToList();
        var rows = (await db.Work.AsNoTracking().Where(x => ids.Contains(x.ItemId) && x.VoidedAt == null)
                .OrderBy(x => x.Id)
                .Select(x => new { x.ItemId, x.Kind, x.Quantity, x.OverPlan, x.Reason })
                .ToListAsync(cancellationToken))
            .ToLookup(x => x.ItemId, x => new WorkPieces(x.Kind, x.Quantity, x.OverPlan, x.Reason));
        return items.ToDictionary(x => x.Id, x => WorkOverPlan.Of(x.Quantity, [.. rows[x.Id]]));
    }
}
