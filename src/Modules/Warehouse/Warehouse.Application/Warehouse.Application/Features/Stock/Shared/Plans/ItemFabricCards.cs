using BuildingBlocks.Domain.Identifiers.Orders;
using Warehouse.Application.Abstractions;
using Warehouse.Domain.Stock;
using Warehouse.Domain.Stock.Movements;
using Warehouse.Domain.Stock.Plans;
using Warehouse.Domain.Stock.Plans.Facts;
using Warehouse.Application.Features.Stock.Shared.Issues;
using Warehouse.Application.Features.Stock.Shared.Operations;

namespace Warehouse.Application.Features.Stock.Shared.Plans;

/// <summary>
/// Builds the «Тканина» card of an item: the plan by part (saved after the first issue) against issues, the pairs of
/// the stock and what open orders hold of them, and the issues with plan and fact.
/// </summary>
public sealed class ItemFabricCards(IWarehouseDbContext db, StockReservations reservations, ItemPlans plans)
{
    public async Task<ProductionItemFabricResponse> BuildAsync(WarehousePlanItem item, WarehouseActor actor,
        CancellationToken cancellationToken)
    {
        var saved = await plans.SavedAsync([item.ItemId], cancellationToken);
        var plan = saved.GetValueOrDefault(item.ItemId);
        var planned = ItemPlans.Apply(item, plan);
        var parts = await reservations.ItemAsync(item, cancellationToken);
        var issues = await db.FabricIssues.AsNoTracking().Include(x => x.Lines).ThenInclude(x => x.Movements)
            .ThenInclude(x => x.Stock).Where(x => x.ItemId == new ProductionItemId(item.ItemId)).OrderByDescending(x => x.Id).ToListAsync(cancellationToken);
        var codes = parts.SelectMany(x => FabricAliases.Members(x.Part.FabricCode)).Distinct().ToArray();
        var lines = codes.Length == 0
            ? []
            : await db.FabricStocks.AsNoTracking().Where(x => codes.Contains(x.FabricCode)).ToListAsync(cancellationToken);
        var held = (await reservations.OpenAsync(null, cancellationToken))
            .GroupBy(x => (Code: FabricAliases.Canonical(x.Part.FabricCode), x.Part.ColorKey))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Reserved));
        var active = issues.Where(x => !x.IsReversed).SelectMany(x => x.Lines).ToList();
        var flows = await ItemFabricFlow.ForItemAsync(db, item.ItemId, cancellationToken);
        var facts = new FabricItemFacts(
            parts.Select(x => FabricItemPlanPart.Create(x.Part.FabricCode, x.Part.Color, x.Part.ColorKey, x.Part.Layer,
                x.Part.Meters)).ToList(),
            active, flows.ToDictionary(x => (x.FabricCode, x.ColorKey), x => x.Returned));
        var cut = Math.Min(Math.Max(1, planned.Quantity),
            issues.Where(x => !x.IsReversed).Sum(x => x.IssuedQuantity ?? 0));

        var rows = parts.Select((x, i) =>
        {
            var pair = new StockPair(x.Part.FabricCode, x.Part.ColorKey, lines);
            var fact = facts.Parts[i];
            var stock = pair.Meters;
            var cutPlan = cut >= planned.Quantity ? x.Part.Meters
                : FabricItemPlan.ComparisonPlan(x.Part.Meters, cut, Math.Max(1, planned.Quantity));
            return new FabricPlanPartResponse(x.Part.FabricCode, x.Part.Color, x.Part.ColorKey, x.Part.Layer.ToString(),
                x.Part.Meters, x.Covered, fact.Issued, x.Reserved, pair.Lines.FirstOrDefault()?.Id.Value, stock,
                stock - held.GetValueOrDefault((pair.Code, pair.ColorKey)), Math.Max(0m, x.Part.Meters - x.Covered),
                fact.Returned, fact.Consumed, cutPlan, fact.Overuse);
        }).ToList();
        return new ProductionItemFabricResponse(item.OrderId, item.ItemId, item.OrderNumber, item.ClientName,
            item.ModelName, item.OrderVersion, item.IsOpen, item.FabricCode, item.FabricName, planned.Quantity,
            item.HasNorm, plan?.Version ?? 0, ItemPlans.Missing(planned), rows, active.Sum(x => x.Meters),
            issues.Select(i => Map(i, facts)).ToList(), actor.CanIssueFabric(item), cut, flows.Sum(x => x.Returned),
            flows.Select(x => new ItemPairFlowResponse(x.FabricCode, x.ColorKey, x.Color, x.Issued, x.Returned, x.Consumed))
                .ToList(),
            actor.CanMoveStock,
            facts.Outside.Select(x => new ItemOutsideFabricResponse(x.FabricCode, x.FabricName, x.Color, x.ColorKey,
                x.Layer?.ToString(), x.Replaces, x.Instead?.FabricCode, x.Instead?.ColorKey, x.Issued, x.Returned,
                x.Consumed, x.Overuse)).ToList());
    }

    private static FabricIssueResponse Map(FabricIssue x, FabricItemFacts facts) => new(x.Id.Value, x.IssuedOn, x.Note, x.CreatedByName,
        x.CreatedAt, x.IsReversed, x.ReversedAt, x.ReversedByName, x.ReverseReason, x.IssuedQuantity, Comparison(x),
        x.Lines.OrderBy(l => l.Id).Select(l => new FabricIssueLineResponse(l.Id, facts.PurposeOf(l).ToString(), l.PlanFabricCode,
            l.PlanColorKey, l.PlannedMeters, l.StockId.Value, l.FabricCode, l.FabricName, l.Color, l.Meters, l.CoveredMeters,
            l.Layer?.ToString(), l.Note, l.IsVoided, l.Movements.OrderBy(m => m.Id.Value).Select(Map).ToList())).ToList(), x.UsedProducts);

    private static FabricIssueMovementResponse Map(FabricMovement x) => new(x.Id.Value, x.StockId.Value, x.Revision,
        x.OperationDate, x.Stock.FabricCode, x.Stock.FabricName, x.Stock.Color, -x.Delta, x.Note, x.CreatedByName,
        x.CreatedAt, x.IsVoided, x.CanRevise);

    /// <summary>
    /// Plan and fact by planned part: the plan once, the metres of every line of the part summed. «Фактична витрата»
    /// compares only the planned fabric and colour itself, and only when it was written off (WH-D78).
    /// </summary>
    public static IReadOnlyList<FabricIssueComparisonResponse> Comparison(FabricIssue issue)
    {
        if ((issue.IssuedQuantity ?? issue.UsedProducts) is not { } cut) return [];
        return issue.Lines.Where(x => x.Plan is not null && (issue.UsedProducts is null ||
                x.Purpose == FabricIssuePurpose.Planned && !x.IsEmpty)).GroupBy(x => x.Plan!).Select(g =>
        {
            var plan = g.First().PlannedMeters ?? 0m;
            var actual = g.Sum(x => x.Meters);
            var color = g.FirstOrDefault(x => x.Purpose == FabricIssuePurpose.Planned)?.Color ?? g.Key.ColorKey;
            return new FabricIssueComparisonResponse(g.Key.FabricCode, g.Key.ColorKey, color, plan, actual,
                actual - plan, decimal.Round(actual / cut, 3));
        }).ToList();
    }
}
